namespace RSIV.Domain.Comum;

public static class OperacaoLog
{
    // Campanhas
    public const string CampanhaCriada = "CAMPANHA_CRIADA";
    public const string CampanhaExcluida = "CAMPANHA_EXCLUIDA";
    public const string CampanhaEditada = "CAMPANHA_EDITADA";
    public const string CampanhaPublicada = "CAMPANHA_PUBLICADA";
    public const string CampanhaAprovada = "CAMPANHA_APROVADA";
    public const string CampanhaRejeitada = "CAMPANHA_REJEITADA";
    public const string CampanhaAtivada = "CAMPANHA_ATIVADA";
    public const string CampanhaInativada = "CAMPANHA_INATIVADA";
    public const string CampanhaReenviada = "CAMPANHA_REENVIADA";

    // Grupos de lojas
    public const string GrupoLojasCriado = "GRUPO_LOJAS_CRIADO";
    public const string GrupoLojasAtualizado = "GRUPO_LOJAS_ATUALIZADO";
    public const string GrupoLojasExcluido = "GRUPO_LOJAS_EXCLUIDO";

    // Vouchers
    public const string VoucherGerado = "VOUCHER_GERADO";
    public const string VoucherUtilizado = "VOUCHER_UTILIZADO";
    public const string VoucherExpirado = "VOUCHER_EXPIRADO";
    public const string VoucherCancelado = "VOUCHER_CANCELADO";

    // Usuários e perfis de acesso
    public const string UsuarioCriado = "USUARIO_CRIADO";
    public const string UsuarioAtualizado = "USUARIO_ATUALIZADO";
    public const string UsuarioDesativado = "USUARIO_DESATIVADO";
    public const string UsuarioExcluido = "USUARIO_EXCLUIDO";
    public const string UsuarioSenhaRedefinida = "USUARIO_SENHA_REDEFINIDA";
    public const string PerfilAcessoCriado = "PERFIL_ACESSO_CRIADO";
    public const string PerfilAcessoAtualizado = "PERFIL_ACESSO_ATUALIZADO";
    public const string PerfilAcessoExcluido = "PERFIL_ACESSO_EXCLUIDO";
}
