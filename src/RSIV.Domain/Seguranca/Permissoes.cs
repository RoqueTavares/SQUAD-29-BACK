using RSIV.Domain.Enums;

namespace RSIV.Domain.Seguranca;

public record PermissaoInfo(string Codigo, string Grupo, string Descricao);

// Catálogo fixo de permissões (recurso.ação). Perfis personalizados escolhem um subconjunto deste catálogo.
public static class Permissoes
{
    public const string TipoClaim = "permissao";
    public const string ClienteIdClaim = "cliente_id";
    public const string TenantIdClaim = "tenant_id";

    public const string CampanhasVer = "campanhas.ver";
    public const string CampanhasCriar = "campanhas.criar";
    public const string CampanhasEditar = "campanhas.editar";
    public const string CampanhasExcluir = "campanhas.excluir";
    public const string CampanhasEnviarAprovacao = "campanhas.enviar_aprovacao";
    public const string CampanhasAprovar = "campanhas.aprovar";
    public const string VouchersVer = "vouchers.ver";
    public const string VouchersValidar = "vouchers.validar";
    public const string VouchersCancelar = "vouchers.cancelar";
    public const string VendasRegistrar = "vendas.registrar";
    public const string ClientesGerenciar = "clientes.gerenciar";
    public const string LojasGerenciar = "lojas.gerenciar";
    public const string CanaisGerenciar = "canais.gerenciar";
    public const string TiposGerenciar = "tipos.gerenciar";
    public const string LogsVer = "logs.ver";
    public const string UsuariosGerenciar = "usuarios.gerenciar";
    public const string MeusVouchersVer = "meus_vouchers.ver";

    public static readonly IReadOnlyList<PermissaoInfo> Catalogo =
    [
        new(CampanhasVer, "Campanhas", "Visualizar campanhas, regras e restrições"),
        new(CampanhasCriar, "Campanhas", "Criar campanhas"),
        new(CampanhasEditar, "Campanhas", "Editar campanhas, regras e restrições"),
        new(CampanhasExcluir, "Campanhas", "Excluir campanhas"),
        new(CampanhasEnviarAprovacao, "Campanhas", "Enviar campanhas para aprovação"),
        new(CampanhasAprovar, "Campanhas", "Aprovar ou rejeitar solicitações de publicação"),
        new(VouchersVer, "Vouchers", "Consultar vouchers"),
        new(VouchersValidar, "Vouchers", "Validar vouchers"),
        new(VouchersCancelar, "Vouchers", "Cancelar vouchers"),
        new(VendasRegistrar, "Vendas", "Registrar compras"),
        new(ClientesGerenciar, "Clientes", "Cadastrar e consultar clientes"),
        new(LojasGerenciar, "Cadastros", "Gerenciar grupos de lojas e lojas"),
        new(CanaisGerenciar, "Cadastros", "Gerenciar canais"),
        new(TiposGerenciar, "Cadastros", "Gerenciar tipos de benefício, tipos de regra e campos"),
        new(LogsVer, "Auditoria", "Consultar o log de operações"),
        new(UsuariosGerenciar, "Configurações", "Gerenciar usuários e perfis de acesso"),
        new(MeusVouchersVer, "Portal do cliente", "Consultar os próprios vouchers (perfil Cliente)")
    ];

    // Todos os códigos válidos em [RequerPermissao], inclusive os exclusivos do perfil Cliente.
    public static readonly IReadOnlySet<string> Conhecidas =
        Catalogo.Select(p => p.Codigo).ToHashSet(StringComparer.Ordinal);

    // Permissões administrativas: o que o Administrador tem e o que perfis personalizados podem conter.
    // meus_vouchers.ver fica de fora de propósito: pertence só ao perfil de sistema Cliente.
    public static readonly IReadOnlySet<string> Todas =
        Catalogo.Where(p => p.Codigo != MeusVouchersVer).Select(p => p.Codigo).ToHashSet(StringComparer.Ordinal);

    // vendas.registrar fica de fora de propósito: registrar compras (que geram vouchers) é fluxo do sistema
    // de vendas (papel Aplicacao, via chave de API). Um Gestor humano poderia gerar vouchers para compras fictícias.
    public static readonly IReadOnlySet<string> PadraoGestor = new HashSet<string>(StringComparer.Ordinal)
    {
        CampanhasVer, CampanhasCriar, CampanhasEditar, CampanhasEnviarAprovacao, CampanhasAprovar,
        VouchersVer, VouchersValidar, VouchersCancelar, ClientesGerenciar
    };

    public static readonly IReadOnlySet<string> PadraoAplicacao = new HashSet<string>(StringComparer.Ordinal)
    {
        VendasRegistrar, VouchersValidar
    };

    // Perfil de sistema do portal do cliente: acesso exclusivo aos próprios vouchers.
    public static readonly IReadOnlySet<string> PadraoCliente = new HashSet<string>(StringComparer.Ordinal)
    {
        MeusVouchersVer
    };

    public static IReadOnlySet<string> PorPapel(string? papel) => papel switch
    {
        nameof(PerfilUsuario.Administrador) => Todas,
        nameof(PerfilUsuario.Gestor) => PadraoGestor,
        nameof(PerfilUsuario.Cliente) => PadraoCliente,
        Perfis.Aplicacao => PadraoAplicacao,
        _ => new HashSet<string>()
    };

    public static IReadOnlyList<string> Efetivas(string papel, IEnumerable<string>? permissoesPerfilAcesso) =>
        papel == nameof(PerfilUsuario.Personalizado)
            ? (permissoesPerfilAcesso ?? []).Where(Todas.Contains).Distinct().Order().ToList()
            : PorPapel(papel).Order().ToList();
}
