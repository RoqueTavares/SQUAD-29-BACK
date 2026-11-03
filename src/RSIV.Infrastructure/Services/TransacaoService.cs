using Microsoft.EntityFrameworkCore;
using RSIV.Application.Vendas;
using RSIV.Application.Vendas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B26 + B29 — registro da compra com aplicação opcional de voucher.
public class TransacaoService(
    AppDbContext db,
    IVoucherValidador validador,
    IVoucherResgateService resgate) : ITransacaoService
{
    private const int TamanhoMaximoMotivo = 500;

    public async Task<TransacaoResponse> RegistrarAsync(
        RegistrarTransacaoRequest request, Guid? usuarioId, CancellationToken ct = default)
    {
        ValidarRequisicao(request);

        if (!await db.Clientes.AnyAsync(c => c.Id == request.ClienteId, ct))
            throw new NaoEncontradoException("CLIENTE_NAO_ENCONTRADO", "Cliente não encontrado.");
        if (!await db.Lojas.AnyAsync(l => l.Id == request.LojaId, ct))
            throw new NaoEncontradoException("LOJA_NAO_ENCONTRADA", "Loja não encontrada.");
        var canal = await db.Canais.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CanalId, ct)
            ?? throw new NaoEncontradoException("CANAL_NAO_ENCONTRADO", "Canal não encontrado.");

        var agora = DateTime.UtcNow;
        var transacaoId = Guid.NewGuid();
        var itens = request.Itens
            .Select(i => new TransacaoItem
            {
                Id = Guid.NewGuid(),
                TransacaoId = transacaoId,
                ProdutoId = i.ProdutoId,
                CategoriaId = i.CategoriaId,
                Descricao = i.Descricao,
                Quantidade = i.Quantidade,
                ValorUnitario = i.ValorUnitario,
                ValorTotal = decimal.Round(i.Quantidade * i.ValorUnitario, 2, MidpointRounding.AwayFromZero)
            })
            .ToList();
        var valorTotal = itens.Sum(i => i.ValorTotal);

        var transacao = new TransacaoCompra
        {
            Id = transacaoId,
            ClienteId = request.ClienteId,
            LojaId = request.LojaId,
            CanalId = request.CanalId,
            ValorTotal = valorTotal,
            Status = StatusTransacao.Concluida,
            VendaId = transacaoId,
            ResultadoVoucher = ResultadosVoucher.SemVoucher,
            DataCompra = agora,
            CreatedAt = agora,
            UpdatedAt = agora,
            Itens = itens
        };

        // Resgate do voucher e gravação da compra são uma unidade: se algo falhar depois do
        // resgate, a transação do banco desfaz o consumo do voucher.
        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        VoucherAplicadoResponse? voucherResposta = null;
        var desconto = 0m;

        if (!string.IsNullOrWhiteSpace(request.CodigoVoucher))
        {
            var codigo = request.CodigoVoucher.Trim();
            var contexto = new ContextoTransacao(
                request.ClienteId,
                transacaoId,
                valorTotal,
                itens.Select(i => new ItemTransacao(i.ProdutoId, i.CategoriaId, i.Quantidade, i.ValorUnitario)).ToList());

            var validacao = await validador.ValidarAsync(codigo, request.ClienteId, request.LojaId, canal, contexto, agora, ct);
            transacao.CodigoVoucherInformado = codigo;

            if (validacao.Aprovado)
            {
                var voucher = validacao.Voucher!;
                // Se outra requisição resgatar o mesmo voucher entre a validação e aqui,
                // ResgatarAsync lança ConflitoException (409) e nada é gravado.
                await resgate.ResgatarAsync(voucher.Id, transacaoId, usuarioId, ct);

                desconto = CalculadoraDesconto.Calcular(
                    voucher.Campanha.TipoBeneficio.UnidadeValor,
                    voucher.Campanha.ValorBeneficio,
                    valorTotal);
                transacao.VoucherId = voucher.Id;
                transacao.ResultadoVoucher = ResultadosVoucher.Aprovado;
                transacao.ValorDesconto = desconto;
                voucherResposta = new VoucherAplicadoResponse(codigo, true, []);
            }
            else
            {
                var motivos = validacao.Motivos.Select(m => new MotivoVoucherResponse(m.Codigo, m.Mensagem)).ToList();
                transacao.ResultadoVoucher = ResultadosVoucher.Rejeitado;
                transacao.MotivoRejeicaoVoucher = Truncar(string.Join(" ", validacao.Motivos.Select(m => $"[{m.Codigo}] {m.Mensagem}")));
                voucherResposta = new VoucherAplicadoResponse(codigo, false, motivos);
            }
        }

        // B30: o job de geração de vouchers é gravado junto com a compra; quem o processa é o
        // worker, fora do caminho da resposta. Assim a compra não espera o motor de regras.
        db.TransacoesCompra.Add(transacao);
        db.JobsGeracaoVoucher.Add(new JobGeracaoVoucher
        {
            Id = Guid.NewGuid(),
            TransacaoId = transacaoId,
            Status = StatusJobGeracao.Pendente,
            Tentativas = 0,
            ProximaTentativaEm = agora,
            CriadoEm = agora
        });
        await db.SaveChangesAsync(ct);
        if (tx is not null)
            await tx.CommitAsync(ct);

        return new TransacaoResponse(
            transacao.Id,
            transacao.ClienteId,
            transacao.LojaId,
            transacao.CanalId,
            transacao.DataCompra,
            transacao.Status,
            valorTotal,
            desconto,
            valorTotal - desconto,
            voucherResposta,
            itens.Select(i => new ItemTransacaoResponse(
                i.ProdutoId, i.CategoriaId, i.Descricao, i.Quantidade, i.ValorUnitario, i.ValorTotal)).ToList());
    }

    private static void ValidarRequisicao(RegistrarTransacaoRequest request)
    {
        var erros = new List<ErroDetalhe>();

        if (request.ClienteId == Guid.Empty)
            erros.Add(new ErroDetalhe("clienteId", "CLIENTE_OBRIGATORIO", "O cliente é obrigatório."));
        if (request.LojaId == Guid.Empty)
            erros.Add(new ErroDetalhe("lojaId", "LOJA_OBRIGATORIA", "A loja é obrigatória."));
        if (request.CanalId == Guid.Empty)
            erros.Add(new ErroDetalhe("canalId", "CANAL_OBRIGATORIO", "O canal é obrigatório."));

        if (request.Itens is null || request.Itens.Count == 0)
        {
            erros.Add(new ErroDetalhe("itens", "ITENS_OBRIGATORIOS", "Informe ao menos um item."));
        }
        else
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

    private static string Truncar(string texto) =>
        texto.Length <= TamanhoMaximoMotivo ? texto : texto[..TamanhoMaximoMotivo];
}
