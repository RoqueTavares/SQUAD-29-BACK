namespace RSIV.Domain.Comum;

public class Usuario : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string SenhaHash { get; set; } = null!;
    public string Perfil { get; set; } = null!;
    public bool Ativo { get; set; } = true;
    public Guid? GrupoId { get; set; }
    public Guid? PerfilAcessoId { get; set; }
    public Guid? ClienteId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public GrupoLojas? Grupo { get; set; }
    public PerfilAcesso? PerfilAcesso { get; set; }
    public Cliente? Cliente { get; set; }

    public IReadOnlyList<string> PermissoesEfetivas() =>
        RSIV.Domain.Seguranca.Permissoes.Efetivas(Perfil, PerfilAcesso?.Permissoes);
}
