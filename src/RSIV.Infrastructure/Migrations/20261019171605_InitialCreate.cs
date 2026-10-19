using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Canal",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Canal", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Grupo_Lojas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Grupo_Lojas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Tipo_Beneficio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tipo_Beneficio", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    senha_hash = table.Column<string>(type: "text", nullable: false),
                    perfil = table.Column<string>(type: "text", nullable: false),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Loja",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "text", nullable: false),
                    grupo_lojas_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Loja", x => x.id);
                    table.ForeignKey(
                        name: "FK_Loja_Grupo_Lojas_grupo_lojas_id",
                        column: x => x.grupo_lojas_id,
                        principalTable: "Grupo_Lojas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campanha",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "text", nullable: false),
                    data_inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    data_fim = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    grupo_lojas_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_beneficio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campanha", x => x.id);
                    table.ForeignKey(
                        name: "FK_Campanha_Grupo_Lojas_grupo_lojas_id",
                        column: x => x.grupo_lojas_id,
                        principalTable: "Grupo_Lojas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Campanha_Tipo_Beneficio_tipo_beneficio_id",
                        column: x => x.tipo_beneficio_id,
                        principalTable: "Tipo_Beneficio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campanha_Canal",
                columns: table => new
                {
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    canal_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campanha_Canal", x => new { x.campanha_id, x.canal_id });
                    table.ForeignKey(
                        name: "FK_Campanha_Canal_Campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Campanha_Canal_Canal_canal_id",
                        column: x => x.canal_id,
                        principalTable: "Canal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campanha_Loja",
                columns: table => new
                {
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    loja_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campanha_Loja", x => new { x.campanha_id, x.loja_id });
                    table.ForeignKey(
                        name: "FK_Campanha_Loja_Campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Campanha_Loja_Loja_loja_id",
                        column: x => x.loja_id,
                        principalTable: "Loja",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Campanha_grupo_lojas_id",
                table: "Campanha",
                column: "grupo_lojas_id");

            migrationBuilder.CreateIndex(
                name: "IX_Campanha_status",
                table: "Campanha",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_Campanha_tipo_beneficio_id",
                table: "Campanha",
                column: "tipo_beneficio_id");

            migrationBuilder.CreateIndex(
                name: "IX_Campanha_Canal_campanha_id",
                table: "Campanha_Canal",
                column: "campanha_id");

            migrationBuilder.CreateIndex(
                name: "IX_Campanha_Canal_canal_id",
                table: "Campanha_Canal",
                column: "canal_id");

            migrationBuilder.CreateIndex(
                name: "IX_Campanha_Loja_campanha_id",
                table: "Campanha_Loja",
                column: "campanha_id");

            migrationBuilder.CreateIndex(
                name: "IX_Campanha_Loja_loja_id",
                table: "Campanha_Loja",
                column: "loja_id");

            migrationBuilder.CreateIndex(
                name: "IX_Loja_grupo_lojas_id",
                table: "Loja",
                column: "grupo_lojas_id");

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_email",
                table: "Usuario",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Campanha_Canal");

            migrationBuilder.DropTable(
                name: "Campanha_Loja");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "Canal");

            migrationBuilder.DropTable(
                name: "Campanha");

            migrationBuilder.DropTable(
                name: "Loja");

            migrationBuilder.DropTable(
                name: "Tipo_Beneficio");

            migrationBuilder.DropTable(
                name: "Grupo_Lojas");
        }
    }
}
