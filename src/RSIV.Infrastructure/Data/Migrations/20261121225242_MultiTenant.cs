using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultiTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_voucher_codigo",
                table: "Voucher");

            migrationBuilder.DropIndex(
                name: "ux_transacao_compra_venda_id",
                table: "Transacao_Compra");

            migrationBuilder.DropIndex(
                name: "ux_perfil_acesso_nome",
                table: "Perfil_Acesso");

            migrationBuilder.DropIndex(
                name: "ux_loja_cnpj",
                table: "Loja");

            migrationBuilder.DropIndex(
                name: "ux_cliente_cpf",
                table: "Cliente");

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Voucher_Historico",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Voucher",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Usuario",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Transacao_Item",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Transacao_Compra",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Solicitacao_Publicacao",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Restricoes_Campanha",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Refresh_Token",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Perfil_Acesso",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Loja",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Log_Operacao",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Job_Geracao_Voucher",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Grupo_Lojas",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Cliente",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Chave_Api",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Canal",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Campanha_Regra",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Campanha_Loja",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Campanha_Canal",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "Campanha",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-00000000a001"));

            migrationBuilder.CreateTable(
                name: "Tenant",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenant", x => x.id);
                });

            // Multi-tenancy: os dados existentes passam a pertencer ao tenant padrão. O id é fixo
            // (Tenant.PadraoId) e é o default temporário das colunas tenant_id adicionadas acima.
            migrationBuilder.InsertData(
                table: "Tenant",
                columns: new[] { "id", "nome", "slug", "ativo", "created_at" },
                values: new object[] { new Guid("00000000-0000-0000-0000-00000000a001"), "Padrão", "padrao", true, new DateTime(2026, 11, 21, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.CreateIndex(
                name: "ix_voucher_historico_tenant_id",
                table: "Voucher_Historico",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_voucher_tenant_id",
                table: "Voucher",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_voucher_codigo",
                table: "Voucher",
                columns: new[] { "tenant_id", "codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuario_tenant_id",
                table: "Usuario",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_item_tenant_id",
                table: "Transacao_Item",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_compra_tenant_id",
                table: "Transacao_Compra",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_transacao_compra_venda_id",
                table: "Transacao_Compra",
                columns: new[] { "tenant_id", "venda_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_solicitacao_publicacao_tenant_id",
                table: "Solicitacao_Publicacao",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_restricoes_campanha_tenant_id",
                table: "Restricoes_Campanha",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_token_tenant_id",
                table: "Refresh_Token",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_perfil_acesso_tenant_id",
                table: "Perfil_Acesso",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_perfil_acesso_nome",
                table: "Perfil_Acesso",
                columns: new[] { "tenant_id", "nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_loja_tenant_id",
                table: "Loja",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_loja_cnpj",
                table: "Loja",
                columns: new[] { "tenant_id", "cnpj" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_log_operacao_tenant_id",
                table: "Log_Operacao",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_geracao_voucher_tenant_id",
                table: "Job_Geracao_Voucher",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_grupo_lojas_tenant_id",
                table: "Grupo_Lojas",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_cliente_tenant_id",
                table: "Cliente",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_cliente_cpf",
                table: "Cliente",
                columns: new[] { "tenant_id", "cpf" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_chave_api_tenant_id",
                table: "Chave_Api",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_canal_tenant_id",
                table: "Canal",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_regra_tenant_id",
                table: "Campanha_Regra",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_loja_tenant_id",
                table: "Campanha_Loja",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_canal_tenant_id",
                table: "Campanha_Canal",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_tenant_id",
                table: "Campanha",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_tenant_slug",
                table: "Tenant",
                column: "slug",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_campanha_tenant_tenant_id",
                table: "Campanha",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_campanha_canal_tenant_tenant_id",
                table: "Campanha_Canal",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_campanha_loja_tenant_tenant_id",
                table: "Campanha_Loja",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_campanha_regra_tenant_tenant_id",
                table: "Campanha_Regra",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_canal_tenant_tenant_id",
                table: "Canal",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_chave_api_tenant_tenant_id",
                table: "Chave_Api",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cliente_tenant_tenant_id",
                table: "Cliente",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_grupo_lojas_tenant_tenant_id",
                table: "Grupo_Lojas",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_job_geracao_voucher_tenant_tenant_id",
                table: "Job_Geracao_Voucher",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_log_operacao_tenant_tenant_id",
                table: "Log_Operacao",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_loja_tenant_tenant_id",
                table: "Loja",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_perfil_acesso_tenant_tenant_id",
                table: "Perfil_Acesso",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_refresh_token_tenant_tenant_id",
                table: "Refresh_Token",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_restricoes_campanha_tenant_tenant_id",
                table: "Restricoes_Campanha",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_solicitacao_publicacao_tenant_tenant_id",
                table: "Solicitacao_Publicacao",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_transacao_compra_tenant_tenant_id",
                table: "Transacao_Compra",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_transacao_item_tenant_tenant_id",
                table: "Transacao_Item",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_usuario_tenant_tenant_id",
                table: "Usuario",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_voucher_tenant_tenant_id",
                table: "Voucher",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_voucher_historico_tenant_tenant_id",
                table: "Voucher_Historico",
                column: "tenant_id",
                principalTable: "Tenant",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // O default existia só para o backfill: novas linhas precisam informar o tenant explicitamente.
            migrationBuilder.Sql("ALTER TABLE \"Voucher_Historico\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Voucher\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Usuario\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Transacao_Item\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Transacao_Compra\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Solicitacao_Publicacao\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Restricoes_Campanha\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Refresh_Token\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Perfil_Acesso\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Loja\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Log_Operacao\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Job_Geracao_Voucher\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Grupo_Lojas\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Cliente\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Chave_Api\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Canal\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Campanha_Regra\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Campanha_Loja\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Campanha_Canal\" ALTER COLUMN tenant_id DROP DEFAULT;");
            migrationBuilder.Sql("ALTER TABLE \"Campanha\" ALTER COLUMN tenant_id DROP DEFAULT;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_campanha_tenant_tenant_id",
                table: "Campanha");

            migrationBuilder.DropForeignKey(
                name: "fk_campanha_canal_tenant_tenant_id",
                table: "Campanha_Canal");

            migrationBuilder.DropForeignKey(
                name: "fk_campanha_loja_tenant_tenant_id",
                table: "Campanha_Loja");

            migrationBuilder.DropForeignKey(
                name: "fk_campanha_regra_tenant_tenant_id",
                table: "Campanha_Regra");

            migrationBuilder.DropForeignKey(
                name: "fk_canal_tenant_tenant_id",
                table: "Canal");

            migrationBuilder.DropForeignKey(
                name: "fk_chave_api_tenant_tenant_id",
                table: "Chave_Api");

            migrationBuilder.DropForeignKey(
                name: "fk_cliente_tenant_tenant_id",
                table: "Cliente");

            migrationBuilder.DropForeignKey(
                name: "fk_grupo_lojas_tenant_tenant_id",
                table: "Grupo_Lojas");

            migrationBuilder.DropForeignKey(
                name: "fk_job_geracao_voucher_tenant_tenant_id",
                table: "Job_Geracao_Voucher");

            migrationBuilder.DropForeignKey(
                name: "fk_log_operacao_tenant_tenant_id",
                table: "Log_Operacao");

            migrationBuilder.DropForeignKey(
                name: "fk_loja_tenant_tenant_id",
                table: "Loja");

            migrationBuilder.DropForeignKey(
                name: "fk_perfil_acesso_tenant_tenant_id",
                table: "Perfil_Acesso");

            migrationBuilder.DropForeignKey(
                name: "fk_refresh_token_tenant_tenant_id",
                table: "Refresh_Token");

            migrationBuilder.DropForeignKey(
                name: "fk_restricoes_campanha_tenant_tenant_id",
                table: "Restricoes_Campanha");

            migrationBuilder.DropForeignKey(
                name: "fk_solicitacao_publicacao_tenant_tenant_id",
                table: "Solicitacao_Publicacao");

            migrationBuilder.DropForeignKey(
                name: "fk_transacao_compra_tenant_tenant_id",
                table: "Transacao_Compra");

            migrationBuilder.DropForeignKey(
                name: "fk_transacao_item_tenant_tenant_id",
                table: "Transacao_Item");

            migrationBuilder.DropForeignKey(
                name: "fk_usuario_tenant_tenant_id",
                table: "Usuario");

            migrationBuilder.DropForeignKey(
                name: "fk_voucher_tenant_tenant_id",
                table: "Voucher");

            migrationBuilder.DropForeignKey(
                name: "fk_voucher_historico_tenant_tenant_id",
                table: "Voucher_Historico");

            migrationBuilder.DropTable(
                name: "Tenant");

            migrationBuilder.DropIndex(
                name: "ix_voucher_historico_tenant_id",
                table: "Voucher_Historico");

            migrationBuilder.DropIndex(
                name: "ix_voucher_tenant_id",
                table: "Voucher");

            migrationBuilder.DropIndex(
                name: "ux_voucher_codigo",
                table: "Voucher");

            migrationBuilder.DropIndex(
                name: "ix_usuario_tenant_id",
                table: "Usuario");

            migrationBuilder.DropIndex(
                name: "ix_transacao_item_tenant_id",
                table: "Transacao_Item");

            migrationBuilder.DropIndex(
                name: "ix_transacao_compra_tenant_id",
                table: "Transacao_Compra");

            migrationBuilder.DropIndex(
                name: "ux_transacao_compra_venda_id",
                table: "Transacao_Compra");

            migrationBuilder.DropIndex(
                name: "ix_solicitacao_publicacao_tenant_id",
                table: "Solicitacao_Publicacao");

            migrationBuilder.DropIndex(
                name: "ix_restricoes_campanha_tenant_id",
                table: "Restricoes_Campanha");

            migrationBuilder.DropIndex(
                name: "ix_refresh_token_tenant_id",
                table: "Refresh_Token");

            migrationBuilder.DropIndex(
                name: "ix_perfil_acesso_tenant_id",
                table: "Perfil_Acesso");

            migrationBuilder.DropIndex(
                name: "ux_perfil_acesso_nome",
                table: "Perfil_Acesso");

            migrationBuilder.DropIndex(
                name: "ix_loja_tenant_id",
                table: "Loja");

            migrationBuilder.DropIndex(
                name: "ux_loja_cnpj",
                table: "Loja");

            migrationBuilder.DropIndex(
                name: "ix_log_operacao_tenant_id",
                table: "Log_Operacao");

            migrationBuilder.DropIndex(
                name: "ix_job_geracao_voucher_tenant_id",
                table: "Job_Geracao_Voucher");

            migrationBuilder.DropIndex(
                name: "ix_grupo_lojas_tenant_id",
                table: "Grupo_Lojas");

            migrationBuilder.DropIndex(
                name: "ix_cliente_tenant_id",
                table: "Cliente");

            migrationBuilder.DropIndex(
                name: "ux_cliente_cpf",
                table: "Cliente");

            migrationBuilder.DropIndex(
                name: "ix_chave_api_tenant_id",
                table: "Chave_Api");

            migrationBuilder.DropIndex(
                name: "ix_canal_tenant_id",
                table: "Canal");

            migrationBuilder.DropIndex(
                name: "ix_campanha_regra_tenant_id",
                table: "Campanha_Regra");

            migrationBuilder.DropIndex(
                name: "ix_campanha_loja_tenant_id",
                table: "Campanha_Loja");

            migrationBuilder.DropIndex(
                name: "ix_campanha_canal_tenant_id",
                table: "Campanha_Canal");

            migrationBuilder.DropIndex(
                name: "ix_campanha_tenant_id",
                table: "Campanha");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Voucher_Historico");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Voucher");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Transacao_Item");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Transacao_Compra");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Solicitacao_Publicacao");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Restricoes_Campanha");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Refresh_Token");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Perfil_Acesso");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Log_Operacao");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Job_Geracao_Voucher");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Grupo_Lojas");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Cliente");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Chave_Api");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Canal");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Campanha_Regra");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Campanha_Loja");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Campanha_Canal");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "Campanha");

            migrationBuilder.CreateIndex(
                name: "ux_voucher_codigo",
                table: "Voucher",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_transacao_compra_venda_id",
                table: "Transacao_Compra",
                column: "venda_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_perfil_acesso_nome",
                table: "Perfil_Acesso",
                column: "nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_loja_cnpj",
                table: "Loja",
                column: "cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_cliente_cpf",
                table: "Cliente",
                column: "cpf",
                unique: true);
        }
    }
}
