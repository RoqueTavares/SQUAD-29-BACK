using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PerfisAcesso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario");

            migrationBuilder.AddColumn<Guid>(
                name: "perfil_acesso_id",
                table: "Usuario",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Perfil_Acesso",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    permissoes = table.Column<List<string>>(type: "text[]", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_perfil_acesso", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_usuario_perfil_acesso_id",
                table: "Usuario",
                column: "perfil_acesso_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario",
                sql: "perfil IN ('Administrador', 'Gestor', 'Personalizado')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_usuario_perfil_acesso",
                table: "Usuario",
                sql: "(perfil = 'Personalizado') = (perfil_acesso_id IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ux_perfil_acesso_nome",
                table: "Perfil_Acesso",
                column: "nome",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_usuario_perfil_acesso_perfil_acesso_id",
                table: "Usuario",
                column: "perfil_acesso_id",
                principalTable: "Perfil_Acesso",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_usuario_perfil_acesso_perfil_acesso_id",
                table: "Usuario");

            migrationBuilder.DropTable(
                name: "Perfil_Acesso");

            migrationBuilder.DropIndex(
                name: "ix_usuario_perfil_acesso_id",
                table: "Usuario");

            migrationBuilder.DropCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario");

            migrationBuilder.DropCheckConstraint(
                name: "ck_usuario_perfil_acesso",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "perfil_acesso_id",
                table: "Usuario");

            migrationBuilder.AddCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario",
                sql: "perfil IN ('Administrador', 'Gestor')");
        }
    }
}
