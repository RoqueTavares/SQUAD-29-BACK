using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class VendasVouchersResgateGeracao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "valor_beneficio",
                table: "Campanha",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "transacao_origem_id",
                table: "Voucher",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "codigo_voucher_informado",
                table: "Transacao_Compra",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motivo_rejeicao_voucher",
                table: "Transacao_Compra",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "valor_desconto",
                table: "Transacao_Compra",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "categoria_id",
                table: "Transacao_Item",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_voucher_transacao_origem_id_campanha_id",
                table: "Voucher",
                columns: new[] { "transacao_origem_id", "campanha_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_voucher_transacao_compra_transacao_origem_id",
                table: "Voucher",
                column: "transacao_origem_id",
                principalTable: "Transacao_Compra",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_voucher_transacao_compra_transacao_origem_id",
                table: "Voucher");

            migrationBuilder.DropIndex(
                name: "ux_voucher_transacao_origem_id_campanha_id",
                table: "Voucher");

            migrationBuilder.DropColumn(name: "categoria_id", table: "Transacao_Item");
            migrationBuilder.DropColumn(name: "valor_desconto", table: "Transacao_Compra");
            migrationBuilder.DropColumn(name: "motivo_rejeicao_voucher", table: "Transacao_Compra");
            migrationBuilder.DropColumn(name: "codigo_voucher_informado", table: "Transacao_Compra");
            migrationBuilder.DropColumn(name: "transacao_origem_id", table: "Voucher");
            migrationBuilder.DropColumn(name: "valor_beneficio", table: "Campanha");
        }
    }
}
