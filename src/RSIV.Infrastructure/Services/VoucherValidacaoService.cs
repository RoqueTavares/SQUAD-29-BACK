using Microsoft.EntityFrameworkCore;
using RSIV.Application.Vendas;
using RSIV.Application.Vendas.DTOs;
using RSIV.Application.Vouchers;
using RSIV.Application.Vouchers.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B27 — consulta se o voucher pode ser usado, sem reservar nem alterar nada.
// A decisão fica concentrada no VoucherValidador (restrições + MotorDeRegras).
public class VoucherValidacaoService(
    AppDbContext db,
    IVoucherValidador validador) : IVoucherValidacaoService
{
    public async Task<ValidarVoucherResponse> ValidarAsync(
        ValidarVoucherRequest request, CancellationToken ct = default)
    {
        var codigo = CodigoNormalizado(request);
        ValidarRequisicao(request, codigo);

        if (!await db.Clientes.AnyAsync(c => c.Id == request.ClienteId, ct))
            throw new NaoEncontradoException("CLIENTE_NAO_ENCONTRADO", "Cliente não encontrado.");
        if (!await db.Lojas.AnyAsync(l => l.Id == request.LojaId, ct))
            throw new NaoEncontradoException("LOJA_NAO_ENCONTRADA", "Loja não encontrada.");

        var canal = await db.Canais
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CanalId, ct)
            ?? throw new NaoEncontradoException("CANAL_NAO_ENCONTRADO", "Canal não encontrado.");

        var itens = (request.Itens ?? [])
            .Select(i => new ItemTransacao(i.ProdutoId, i.CategoriaId, i.Quantidade, i.ValorUnitario))
            .ToList();
        var valorTotal = request.ValorTotal ?? CalcularTotal(itens);
        var contexto = new ContextoTransacao(request.ClienteId, Guid.Empty, valorTotal, itens);

        var resultado = await validador.ValidarAsync(
            codigo, request.ClienteId, request.LojaId, canal, contexto, DateTime.UtcNow, ct);

        var desconto = resultado.Aprovado && resultado.Voucher is { } voucher
            ? CalculadoraDesconto.Calcular(
                voucher.Campanha.TipoBeneficio.UnidadeValor,
                voucher.Campanha.ValorBeneficio,
                valorTotal,
                voucher.Campanha.ValorMaximoDesconto)
            : 0m;
        var valorFinal = valorTotal - desconto;

        return new ValidarVoucherResponse(
            resultado.Aprovado,
            codigo,
            valorTotal,
            desconto,
            valorFinal,
            resultado.Motivos.Select(m => new MotivoVoucherResponse(m.Codigo, m.Mensagem)).ToList(),
            resultado.Voucher is { } voucherEncontrado
                ? new BeneficioVoucherResponse(
                    voucherEncontrado.Campanha.TipoBeneficio.Nome,
                    voucherEncontrado.Campanha.TipoBeneficio.UnidadeValor,
                    voucherEncontrado.Campanha.ValorBeneficio,
                    desconto,
                    valorFinal)
                : null);
    }

    private static string CodigoNormalizado(ValidarVoucherRequest request) =>
        !string.IsNullOrWhiteSpace(request.CodigoVoucher)
            ? request.CodigoVoucher.Trim()
            : request.Codigo?.Trim() ?? string.Empty;

    private static decimal CalcularTotal(IEnumerable<ItemTransacao> itens) =>
        itens.Sum(i => decimal.Round(i.Quantidade * i.ValorUnitario, 2, MidpointRounding.AwayFromZero));

    private static void ValidarRequisicao(ValidarVoucherRequest request, string codigo)
    {
        var erros = new List<ErroDetalhe>();

        if (codigo.Length == 0)
            erros.Add(new ErroDetalhe("codigoVoucher", "CODIGO_VOUCHER_OBRIGATORIO", "O código do voucher é obrigatório."));
        else if (codigo.Length > 50)
            erros.Add(new ErroDetalhe("codigoVoucher", "CODIGO_VOUCHER_INVALIDO", "O código do voucher deve ter no máximo 50 caracteres."));

        if (request.ClienteId == Guid.Empty)
            erros.Add(new ErroDetalhe("clienteId", "CLIENTE_OBRIGATORIO", "O cliente é obrigatório."));
        if (request.LojaId == Guid.Empty)
            erros.Add(new ErroDetalhe("lojaId", "LOJA_OBRIGATORIA", "A loja é obrigatória."));
        if (request.CanalId == Guid.Empty)
            erros.Add(new ErroDetalhe("canalId", "CANAL_OBRIGATORIO", "O canal é obrigatório."));
        if (request.ValorTotal is < 0m)
            erros.Add(new ErroDetalhe("valorTotal", "VALOR_TOTAL_INVALIDO", "O valor total não pode ser negativo."));

        if (request.Itens is not null)
        {
            for (var i = 0; i < request.Itens.Count; i++)
            {
                var item = request.Itens[i];
                if (item.ProdutoId == Guid.Empty)
                    erros.Add(new ErroDetalhe($"itens[{i}].produtoId", "PRODUTO_OBRIGATORIO", "O produto é obrigatório."));
                if (item.Quantidade <= 0)
                    erros.Add(new ErroDetalhe($"itens[{i}].quantidade", "QUANTIDADE_INVALIDA", "A quantidade deve ser maior que zero."));
                if (item.ValorUnitario < 0)
                    erros.Add(new ErroDetalhe($"itens[{i}].valorUnitario", "VALOR_INVALIDO", "O valor unitário não pode ser negativo."));
            }
        }

        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }
}
