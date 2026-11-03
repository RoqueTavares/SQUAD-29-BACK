using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjustaTransacaoCompraEItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "status",
                table: "Transacao_Compra",
                newName: "resultado_voucher");

            migrationBuilder.AlterColumn<Guid>(
                name: "produto_id",
                table: "Transacao_Item",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "categoria_id",
                table: "Transacao_Item",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "venda_id",
                table: "Transacao_Compra",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE \"Transacao_Compra\" SET venda_id = id WHERE venda_id IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "venda_id",
                table: "Transacao_Compra",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_transacao_compra_venda_id",
                table: "Transacao_Compra",
                column: "venda_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_transacao_compra_venda_id",
                table: "Transacao_Compra");

            migrationBuilder.DropColumn(
                name: "categoria_id",
                table: "Transacao_Item");

            migrationBuilder.DropColumn(
                name: "venda_id",
                table: "Transacao_Compra");

            migrationBuilder.RenameColumn(
                name: "resultado_voucher",
                table: "Transacao_Compra",
                newName: "status");

            migrationBuilder.AlterColumn<Guid>(
                name: "produto_id",
                table: "Transacao_Item",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }
    }
}
