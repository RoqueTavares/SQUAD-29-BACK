namespace RSIV.Application.Vouchers.DTOs;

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
