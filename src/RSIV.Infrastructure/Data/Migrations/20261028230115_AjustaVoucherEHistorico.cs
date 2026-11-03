using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AjustaVoucherEHistorico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "data_alteracao",
                table: "Voucher_Historico",
                newName: "data_evento");

            migrationBuilder.RenameColumn(
                name: "data_validade",
                table: "Voucher",
                newName: "data_fim_validade");

            migrationBuilder.AddColumn<string>(
                name: "origem",
                table: "Voucher_Historico",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Sistema");

            migrationBuilder.AddCheckConstraint(
                name: "ck_voucher_historico_status_anterior",
                table: "Voucher_Historico",
                sql: "status_anterior IS NULL OR status_anterior IN ('Disponivel', 'Utilizado', 'Expirado', 'Cancelado')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_voucher_historico_status_novo",
                table: "Voucher_Historico",
                sql: "status_novo IN ('Disponivel', 'Utilizado', 'Expirado', 'Cancelado')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_voucher_status",
                table: "Voucher",
                sql: "status IN ('Disponivel', 'Utilizado', 'Expirado', 'Cancelado')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_voucher_historico_status_anterior",
                table: "Voucher_Historico");

            migrationBuilder.DropCheckConstraint(
                name: "ck_voucher_historico_status_novo",
                table: "Voucher_Historico");

            migrationBuilder.DropCheckConstraint(
                name: "ck_voucher_status",
                table: "Voucher");

            migrationBuilder.DropColumn(
                name: "origem",
                table: "Voucher_Historico");

            migrationBuilder.RenameColumn(
                name: "data_evento",
                table: "Voucher_Historico",
                newName: "data_alteracao");

            migrationBuilder.RenameColumn(
                name: "data_fim_validade",
                table: "Voucher",
                newName: "data_validade");
        }
    }
}
