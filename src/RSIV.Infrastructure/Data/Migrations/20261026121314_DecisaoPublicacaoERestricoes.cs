using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class DecisaoPublicacaoERestricoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "data_decisao",
                table: "Campanha",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "data_publicacao",
                table: "Campanha",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "gestor_id",
                table: "Campanha",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "justificativa_rejeicao",
                table: "Campanha",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Restricoes_Campanha",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valor_minimo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    limite_uso_cliente = table.Column<int>(type: "integer", nullable: true),
                    data_inicio_validade = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    data_fim_validade = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_restricoes_campanha", x => x.id);
                    table.CheckConstraint("ck_restricoes_campanha_validade", "data_fim_validade IS NULL OR data_inicio_validade IS NULL OR data_fim_validade >= data_inicio_validade");
                    table.ForeignKey(
                        name: "fk_restricoes_campanha_campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_campanha_gestor_id",
                table: "Campanha",
                column: "gestor_id");

            migrationBuilder.CreateIndex(
                name: "ux_restricoes_campanha_campanha_id",
                table: "Restricoes_Campanha",
                column: "campanha_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_campanha_usuario_gestor_id",
                table: "Campanha",
                column: "gestor_id",
                principalTable: "Usuario",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_campanha_usuario_gestor_id",
                table: "Campanha");

            migrationBuilder.DropTable(
                name: "Restricoes_Campanha");

            migrationBuilder.DropIndex(
                name: "ix_campanha_gestor_id",
                table: "Campanha");

            migrationBuilder.DropColumn(
                name: "data_decisao",
                table: "Campanha");

            migrationBuilder.DropColumn(
                name: "data_publicacao",
                table: "Campanha");

            migrationBuilder.DropColumn(
                name: "gestor_id",
                table: "Campanha");

            migrationBuilder.DropColumn(
                name: "justificativa_rejeicao",
                table: "Campanha");
        }
    }
}
