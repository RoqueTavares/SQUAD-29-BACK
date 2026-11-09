using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PortalCliente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario");

            migrationBuilder.AddColumn<Guid>(
                name: "cliente_id",
                table: "Usuario",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_usuario_cliente_id",
                table: "Usuario",
                column: "cliente_id",
                unique: true,
                filter: "cliente_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_usuario_cliente",
                table: "Usuario",
                sql: "(perfil = 'Cliente') = (cliente_id IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario",
                sql: "perfil IN ('Administrador', 'Gestor', 'Personalizado', 'Cliente')");

            migrationBuilder.AddForeignKey(
                name: "fk_usuario_cliente_cliente_id",
                table: "Usuario",
                column: "cliente_id",
                principalTable: "Cliente",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_usuario_cliente_cliente_id",
                table: "Usuario");

            migrationBuilder.DropIndex(
                name: "ux_usuario_cliente_id",
                table: "Usuario");

            migrationBuilder.DropCheckConstraint(
                name: "ck_usuario_cliente",
                table: "Usuario");

            migrationBuilder.DropCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "cliente_id",
                table: "Usuario");

            migrationBuilder.AddCheckConstraint(
                name: "ck_usuario_perfil",
                table: "Usuario",
                sql: "perfil IN ('Administrador', 'Gestor', 'Personalizado')");
        }
    }
}
