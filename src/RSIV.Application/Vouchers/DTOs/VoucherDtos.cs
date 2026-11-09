using RSIV.Application.Vendas.DTOs;

namespace RSIV.Application.Vouchers.DTOs;

public record ValidarVoucherRequest(
    Guid ClienteId,
    Guid LojaId,
    Guid CanalId,
    string? CodigoVoucher,
    string? Codigo,
    decimal? ValorTotal,
    List<ItemTransacaoRequest>? Itens);

public record BeneficioVoucherResponse(
    string TipoBeneficio,
    string? UnidadeValor,
    decimal? ValorBeneficio,
    decimal Desconto,
    decimal ValorFinal);

public record ValidarVoucherResponse(
    bool Aprovado,
    string Codigo,
    decimal ValorTotal,
    decimal Desconto,
    decimal ValorFinal,
    IReadOnlyList<MotivoVoucherResponse> Motivos,
    BeneficioVoucherResponse? Beneficio);

public record VoucherResumoResponse(
    Guid Id,
    string Codigo,
    string Status,
    Guid CampanhaId,
    string CampanhaNome,
    DateTime DataGeracao,
    DateTime? DataValidade,
    DateTime? DataUtilizacao);

public record CampanhaOrigemResponse(
    Guid Id,
    string Nome,
    string? Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    string TipoBeneficio,
    string? UnidadeValor,
    decimal? ValorBeneficio);

public record RestricoesVoucherResponse(
    decimal? ValorMinimo,
    int? LimiteUsoCliente,
    DateTime? DataInicioValidade,
    DateTime? DataFimValidade,
    List<Guid> CanalIds);

public record VoucherDetalheResponse(
    Guid Id,
    string Codigo,
    string Status,
    Guid ClienteId,
    DateTime DataGeracao,
    DateTime? DataValidade,
    DateTime? DataUtilizacao,
    CampanhaOrigemResponse Campanha,
    RestricoesVoucherResponse? Restricoes);

// Uma mudança de status do voucher (geração, resgate, expiração, cancelamento), da mais antiga para a mais recente.
public record VoucherHistoricoResponse(
    Guid Id,
    string? StatusAnterior,
    string StatusNovo,
    DateTime DataAlteracao,
    Guid? UsuarioId,
    string? UsuarioNome,
    string? Observacao);

public record VoucherCampanhaResponse(
    Guid Id,
    string Codigo,
    string Status,
    Guid ClienteId,
    Guid CampanhaId,
    string CampanhaNome,
    DateTime DataGeracao,
    DateTime? DataValidade,
    DateTime? DataUtilizacao);
