namespace RSIV.Application.Solicitacoes.DTOs;

public record AdministradorResponse(Guid Id, string Nome, string Email);

public record PeriodoResponse(DateTime DataInicio, DateTime DataFim);

public record BeneficioResponse(Guid Id, string Nome);

public record RegraResponse(Guid Id, string Tipo, string? Descricao, decimal? Valor, int? Quantidade);

public record RestricoesResponse(
    decimal? ValorMinimo,
    int? LimiteUsoCliente,
    DateTime? DataInicioValidade,
    DateTime? DataFimValidade);

public record LimitesResponse(decimal? ValorMinimo, int? LimiteUsoCliente);

public record SolicitacaoListaItemResponse(
    Guid Id,
    Guid CampanhaId,
    string Status,
    string Nome,
    string? Descricao,
    DateTime DataSolicitacao,
    AdministradorResponse Administrador);

public record SolicitacaoDetalheResponse(
    Guid Id,
    string Status,
    string Nome,
    string? Descricao,
    PeriodoResponse Periodo,
    BeneficioResponse Beneficio,
    IReadOnlyList<RegraResponse> Regras,
    RestricoesResponse? Restricoes,
    LimitesResponse? Limites,
    AdministradorResponse Administrador);
