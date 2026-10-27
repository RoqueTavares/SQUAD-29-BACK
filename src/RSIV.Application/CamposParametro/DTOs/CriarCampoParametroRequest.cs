using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.CamposParametro.DTOs;

// TipoDado aceita: TEXTO, NUMERO, DATA, BOOLEANO, SELECT, MULTISELECT (CHECK no banco)
public record CriarCampoParametroRequest(
    [Required] Guid TipoRegraId,
    [Required] [MaxLength(100)] string Chave,
    [Required] [MaxLength(200)] string Rotulo,
    [Required] [MaxLength(30)] string TipoDado,
    bool Obrigatorio = false,
    string? Opcoes = null,
    int? Ordem = null,
    bool Ativo = true
);
