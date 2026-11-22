using RSIV.Domain.Comum;

namespace RSIV.Domain.Campanhas;

public class Campanha : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string? Descricao { get; set; }
    public Guid GrupoId { get; set; }
    public DateTime DataInicio { get; set; }
    public DateTime DataFim { get; set; }
    public Guid TipoBeneficioId { get; set; }
    // Quanto a campanha concede: porcentagem (PERCENTUAL) ou valor em moeda (MONETARIO), conforme Tipo_Beneficio.unidade_valor.
    public decimal? ValorBeneficio { get; set; }
    // Teto do desconto em moeda: evita que um percentual (ex.: 20%) gere um desconto exagerado em compras de valor alto. Nulo = sem teto.
    public decimal? ValorMaximoDesconto { get; set; }
    public string Status { get; set; } = null!;
    public Guid? GestorId { get; set; }
    public DateTime? DataDecisao { get; set; }
    public string? JustificativaRejeicao { get; set; }
    public DateTime? DataPublicacao { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public GrupoLojas Grupo { get; set; } = null!;
    public TipoBeneficio TipoBeneficio { get; set; } = null!;
    public Usuario? Gestor { get; set; }
    public RestricaoCampanha? Restricao { get; set; }
    public ICollection<CampanhaLoja> Lojas { get; set; } = new List<CampanhaLoja>();
    public ICollection<CampanhaCanal> Canais { get; set; } = new List<CampanhaCanal>();
    public ICollection<CampanhaRegra> Regras { get; set; } = new List<CampanhaRegra>();
    public ICollection<SolicitacaoPublicacao> Solicitacoes { get; set; } = new List<SolicitacaoPublicacao>();
    public ICollection<Voucher> Vouchers { get; set; } = new List<Voucher>();
}
