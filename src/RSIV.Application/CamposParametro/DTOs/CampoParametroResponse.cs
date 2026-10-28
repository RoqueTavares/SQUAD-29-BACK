namespace RSIV.Application.CamposParametro.DTOs;

public record CampoParametroResponse(
    Guid Id,
    Guid TipoRegraId,
    string Chave,
    string Rotulo,
    string TipoDado,
    bool Obrigatorio,
    string? Opcoes,
    int? Ordem,
    bool Ativo
);
