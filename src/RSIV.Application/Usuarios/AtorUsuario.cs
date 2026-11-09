namespace RSIV.Application.Usuarios;

// Quem está executando a operação: usado para impedir elevação de privilégio.
public record AtorUsuario(Guid Id, bool EhAdministrador, IReadOnlySet<string> Permissoes)
{
    public bool PodeConceder(IEnumerable<string> permissoes) =>
        EhAdministrador || permissoes.All(Permissoes.Contains);
}
