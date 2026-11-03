using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FilaJobsGeracaoVoucher : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Job_Geracao_Voucher",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    transacao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tentativas = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    versao = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    proxima_tentativa_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ultimo_erro = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    concluido_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_job_geracao_voucher", x => x.id);
                    table.ForeignKey(
                        name: "fk_job_geracao_voucher_transacao_transacao_id",
                        column: x => x.transacao_id,
                        principalTable: "Transacao_Compra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_job_geracao_voucher_status_proxima_tentativa",
                table: "Job_Geracao_Voucher",
                columns: new[] { "status", "proxima_tentativa_em" });

            migrationBuilder.CreateIndex(
                name: "ix_job_geracao_voucher_transacao_id",
                table: "Job_Geracao_Voucher",
                column: "transacao_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Job_Geracao_Voucher");
        }
    }
}
