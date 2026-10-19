namespace RSIV.Domain.Campanhas;

public class CampoParametro
{
    public Guid Id { get; set; }
    public Guid TipoRegraId { get; set; }
    public string Chave { get; set; } = null!;
    public string Rotulo { get; set; } = null!;
    public string TipoDado { get; set; } = null!;
    public bool Obrigatorio { get; set; }
    public string? Opcoes { get; set; }
    public int? Ordem { get; set; }
    public bool Ativo { get; set; } = true;

    public TipoRegra TipoRegra { get; set; } = null!;
}
