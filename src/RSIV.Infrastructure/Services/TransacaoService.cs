using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using RSIV.Application.Vendas;
using RSIV.Application.Vendas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B26 + B29 — registro idempotente da compra com aplicação opcional de voucher.
public class TransacaoService(
    AppDbContext db,
    IVoucherValidador validador,
    IVoucherResgateService resgate) : ITransacaoService
{
    private const int TamanhoMaximoMotivo = 500;
    private const int MaximoItens = 500;
    private const int MaximoQuantidade = 1_000_000;
    private const decimal MaximoValor = 999_999_999_999m;
    private const string IndiceVendaUnica = "ux_transacao_compra_venda_id";

    public async Task<ResultadoRegistroTransacao> RegistrarAsync(
        RegistrarTransacaoRequest request, Guid? usuarioId, CancellationToken ct = default)
    {
        var valorTotal = ValidarRequisicao(request);

        var existente = await BuscarPorVendaIdAsync(request.VendaId, ct);
        if (existente is not null)
            return new ResultadoRegistroTransacao(existente, false);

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

        var transacao = new TransacaoCompra
        {
            Id = transacaoId,
            VendaId = request.VendaId,
            ClienteId = request.ClienteId,
            LojaId = request.LojaId,
            CanalId = request.CanalId,
            ValorTotal = valorTotal,
            Status = StatusTransacao.Concluida,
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

        try
        {
            if (!string.IsNullOrWhiteSpace(request.CodigoVoucher))
            {
                var codigo = request.CodigoVoucher.Trim();
                var contexto = new ContextoTransacao(
                    request.ClienteId,
                    request.VendaId,
                    valorTotal,
                    itens.Select(i => new ItemTransacao(i.ProdutoId, i.CategoriaId, i.Quantidade, i.ValorUnitario)).ToList());

                var validacao = await validador.ValidarAsync(codigo, request.ClienteId, request.LojaId, canal, contexto, agora, ct);
                transacao.CodigoVoucherInformado = codigo;

                // A validação lê o uso do cliente antes desta transação: sem uma nova checagem sob lock,
                // compras simultâneas do mesmo cliente passariam todas pelo limite.
                var aprovado = validacao.Aprovado
                    && !await LimiteDeUsoEsgotadoAsync(request.ClienteId, validacao.Voucher!.Campanha, ct);

                if (aprovado)
                {
                    var voucher = validacao.Voucher!;
                    // Se outra requisição resgatar o mesmo voucher entre a validação e aqui,
                    // ResgatarAsync lança ConflitoException (409) e nada é gravado.
                    await resgate.ResgatarAsync(voucher.Id, transacaoId, usuarioId, ct);

                    var desconto = CalculadoraDesconto.Calcular(
                        voucher.Campanha.TipoBeneficio.UnidadeValor,
                        voucher.Campanha.ValorBeneficio,
                        valorTotal,
                        voucher.Campanha.ValorMaximoDesconto);
                    transacao.VoucherId = voucher.Id;
                    transacao.ResultadoVoucher = ResultadosVoucher.Aprovado;
                    transacao.ValorDesconto = desconto;
                    voucherResposta = new VoucherAplicadoResponse(codigo, true, []);
                }
                else
                {
                    var motivosRejeicao = validacao.Aprovado
                        ? [new MotivoRejeicao("LIMITE_USO_EXCEDIDO", "O limite de uso por cliente já foi atingido.")]
                        : validacao.Motivos;
                    var motivos = motivosRejeicao.Select(m => new MotivoVoucherResponse(m.Codigo, m.Mensagem)).ToList();
                    transacao.ResultadoVoucher = ResultadosVoucher.Rejeitado;
                    transacao.MotivoRejeicaoVoucher = Truncar(string.Join(" ", motivosRejeicao.Select(m => $"[{m.Codigo}] {m.Mensagem}")));
                    voucherResposta = new VoucherAplicadoResponse(codigo, false, motivos);
                }
            }

            // B30: o job de geração de vouchers é gravado junto com a compra; o worker o processa fora do caminho da resposta.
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
        }
        catch (ConflitoException)
        {
            // Duas compras simultâneas com o mesmo venda_id e voucher: a perdedora do
            // resgate devolve a transação que a vencedora gravou, em vez de 409.
            var concorrente = await TentarDevolverExistenteAsync(request.VendaId, tx, ct);
            if (concorrente is null)
                throw;

            return concorrente;
        }
        catch (DbUpdateException ex) when (VendaDuplicada(ex))
        {
            // Corrida entre duas requisições com o mesmo venda_id: o índice único decide.
            // A transação perdedora é desfeita (inclusive o resgate de voucher) e devolve a
            // transação que a outra requisição gravou.
            var concorrente = await TentarDevolverExistenteAsync(request.VendaId, tx, ct);
            if (concorrente is null)
                throw;

            return concorrente;
        }

        return new ResultadoRegistroTransacao(ToResponse(transacao, voucherResposta), true);
    }

    public async Task<TransacaoResponse> ObterPorIdAsync(Guid id, CancellationToken ct = default)
    {
        var transacao = await db.TransacoesCompra
            .AsNoTracking()
            .Include(t => t.Itens)
            .FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NaoEncontradoException("TRANSACAO_NAO_ENCONTRADA", "Transação não encontrada.");

        return ToResponse(transacao);
    }

    private async Task<ResultadoRegistroTransacao?> TentarDevolverExistenteAsync(
        Guid vendaId, IDbContextTransaction? tx, CancellationToken ct)
    {
        if (tx is not null)
            await tx.RollbackAsync(ct);
        db.ChangeTracker.Clear();

        var existente = await BuscarPorVendaIdAsync(vendaId, ct);
        return existente is null ? null : new ResultadoRegistroTransacao(existente, false);
    }

    private async Task<TransacaoResponse?> BuscarPorVendaIdAsync(Guid vendaId, CancellationToken ct)
    {
        var transacao = await db.TransacoesCompra
            .AsNoTracking()
            .Include(t => t.Itens)
            .FirstOrDefaultAsync(t => t.VendaId == vendaId, ct);

        return transacao is null ? null : ToResponse(transacao);
    }

    private static decimal ValidarRequisicao(RegistrarTransacaoRequest request)
    {
        var erros = new List<ErroDetalhe>();

        if (request.ClienteId == Guid.Empty)
            erros.Add(new ErroDetalhe("clienteId", "CLIENTE_OBRIGATORIO", "O cliente é obrigatório."));
        if (request.VendaId == Guid.Empty)
            erros.Add(new ErroDetalhe("vendaId", "VENDA_ID_OBRIGATORIO", "O identificador da venda é obrigatório."));
        if (request.LojaId == Guid.Empty)
            erros.Add(new ErroDetalhe("lojaId", "LOJA_OBRIGATORIA", "A loja é obrigatória."));
        if (request.CanalId == Guid.Empty)
            erros.Add(new ErroDetalhe("canalId", "CANAL_OBRIGATORIO", "O canal é obrigatório."));
        if (request.CodigoVoucher?.Trim().Length > 50)
            erros.Add(new ErroDetalhe("codigoVoucher", "CODIGO_VOUCHER_INVALIDO", "O código do voucher deve ter no máximo 50 caracteres."));

        var totalItens = 0m;
        if (request.Itens is null || request.Itens.Count == 0)
        {
            erros.Add(new ErroDetalhe("itens", "ITENS_OBRIGATORIOS", "Informe ao menos um item."));
        }
        else if (request.Itens.Count > MaximoItens)
        {
            erros.Add(new ErroDetalhe("itens", "ITENS_EXCEDIDOS", $"Uma compra aceita no máximo {MaximoItens} itens."));
        }
        else
        {
            for (var i = 0; i < request.Itens.Count; i++)
            {
                var item = request.Itens[i];
                if (item is null)
                {
                    erros.Add(new ErroDetalhe($"itens[{i}]", "ITEM_OBRIGATORIO", "O item é obrigatório."));
                    continue;
                }

                if (item.Quantidade > MaximoQuantidade || item.ValorUnitario > MaximoValor)
                {
                    erros.Add(new ErroDetalhe($"itens[{i}]", "ITEM_FORA_DO_LIMITE", "Quantidade ou valor unitário acima do limite permitido."));
                    continue;
                }

                totalItens += decimal.Round(item.Quantidade * item.ValorUnitario, 2, MidpointRounding.AwayFromZero);

                if (item.ProdutoId == Guid.Empty)
                    erros.Add(new ErroDetalhe($"itens[{i}].produtoId", "PRODUTO_OBRIGATORIO", "O produto é obrigatório."));
                if (item.Quantidade <= 0)
                    erros.Add(new ErroDetalhe($"itens[{i}].quantidade", "QUANTIDADE_INVALIDA", "A quantidade deve ser maior que zero."));
                if (item.ValorUnitario < 0)
                    erros.Add(new ErroDetalhe($"itens[{i}].valorUnitario", "VALOR_INVALIDO", "O valor unitário não pode ser negativo."));
                if (item.Descricao is { Length: > 500 })
                    erros.Add(new ErroDetalhe($"itens[{i}].descricao", "DESCRICAO_INVALIDA", "A descrição deve ter no máximo 500 caracteres."));
            }
        }

        if (request.ValorTotal is null)
            erros.Add(new ErroDetalhe("valorTotal", "VALOR_TOTAL_OBRIGATORIO", "O valor total é obrigatório."));
        else if (request.ValorTotal < 0)
            erros.Add(new ErroDetalhe("valorTotal", "VALOR_TOTAL_INVALIDO", "O valor total não pode ser negativo."));
        else if (request.Itens is { Count: > 0 }
                 && decimal.Round(request.ValorTotal.Value, 2, MidpointRounding.AwayFromZero) != totalItens)
            erros.Add(new ErroDetalhe("valorTotal", "VALOR_TOTAL_DIVERGENTE", "O valor total deve corresponder à soma dos itens."));

        if (erros.Count > 0)
            throw new ValidacaoException(erros);

        return totalItens;
    }

    private static TransacaoResponse ToResponse(
        TransacaoCompra transacao, VoucherAplicadoResponse? voucher = null)
    {
        voucher ??= transacao.CodigoVoucherInformado is null
            ? null
            : new VoucherAplicadoResponse(
                transacao.CodigoVoucherInformado,
                transacao.ResultadoVoucher == ResultadosVoucher.Aprovado,
                []);

        return new TransacaoResponse(
            transacao.Id,
            transacao.VendaId,
            transacao.ClienteId,
            transacao.LojaId,
            transacao.CanalId,
            transacao.DataCompra,
            transacao.Status,
            transacao.ValorTotal,
            transacao.ValorDesconto,
            transacao.ValorTotal - transacao.ValorDesconto,
            transacao.ResultadoVoucher,
            transacao.MotivoRejeicaoVoucher,
            voucher,
            transacao.Itens.Select(i => new ItemTransacaoResponse(
                i.ProdutoId, i.CategoriaId, i.Descricao, i.Quantidade, i.ValorUnitario, i.ValorTotal)).ToList());
    }

    private static bool VendaDuplicada(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
        && pg.ConstraintName == IndiceVendaUnica;

    // Serializa as compras do mesmo cliente na mesma campanha até o COMMIT (lock consultivo transacional do PostgreSQL)
    // e recalcula os usos. Em provedores não relacionais (testes) vale só a contagem sequencial.
    private async Task<bool> LimiteDeUsoEsgotadoAsync(Guid clienteId, Campanha campanha, CancellationToken ct)
    {
        var limite = campanha.Restricao?.LimiteUsoCliente;
        if (limite is null)
            return false;

        if (db.Database.IsRelational())
            await db.Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock(hashtext({clienteId.ToString()}), hashtext({campanha.Id.ToString()}))", ct);

        var usos = await db.Vouchers.CountAsync(v =>
            v.ClienteId == clienteId && v.CampanhaId == campanha.Id && v.DataUtilizacao != null, ct);
        return usos >= limite;
    }

    private static string Truncar(string texto) =>
        texto.Length <= TamanhoMaximoMotivo ? texto : texto[..TamanhoMaximoMotivo];
}
