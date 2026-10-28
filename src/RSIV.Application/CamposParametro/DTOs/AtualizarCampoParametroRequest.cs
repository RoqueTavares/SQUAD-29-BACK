using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.CamposParametro.DTOs;

// TipoDado aceita: TEXTO, NUMERO, DATA, BOOLEANO, SELECT, MULTISELECT (CHECK no banco)
public record AtualizarCampoParametroRequest(
    [MaxLength(200)] string? Rotulo,
    [MaxLength(30)] string? TipoDado,
    bool? Obrigatorio,
    string? Opcoes,
    int? Ordem,
    bool? Ativo
);
