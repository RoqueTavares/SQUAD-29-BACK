using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RSIV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Canal",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_canal", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Chave_Api",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chave_api", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Cliente",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    cpf = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cliente", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Grupo_Lojas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_grupo_lojas", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Tipo_Beneficio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descricao = table.Column<string>(type: "text", nullable: true),
                    unidade_valor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ativo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tipo_beneficio", x => x.id);
                    table.CheckConstraint("ck_tipo_beneficio_unidade_valor", "unidade_valor IN ('PERCENTUAL', 'MONETARIO', 'PONTOS', 'UNIDADE')");
                });

            migrationBuilder.CreateTable(
                name: "Tipo_Regra",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descricao = table.Column<string>(type: "text", nullable: true),
                    ativo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tipo_regra", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Loja",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cnpj = table.Column<string>(type: "character varying(18)", maxLength: 18, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_loja", x => x.id);
                    table.ForeignKey(
                        name: "fk_loja_grupo_lojas_grupo_id",
                        column: x => x.grupo_id,
                        principalTable: "Grupo_Lojas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    senha_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    perfil = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ativo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario", x => x.id);
                    table.CheckConstraint("ck_usuario_perfil", "perfil IN ('Administrador', 'Gestor')");
                    table.ForeignKey(
                        name: "fk_usuario_grupo_lojas_grupo_id",
                        column: x => x.grupo_id,
                        principalTable: "Grupo_Lojas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campo_Parametro",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tipo_regra_id = table.Column<Guid>(type: "uuid", nullable: false),
                    chave = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    rotulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tipo_dado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    obrigatorio = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    opcoes = table.Column<string>(type: "jsonb", nullable: true),
                    ordem = table.Column<int>(type: "integer", nullable: true),
                    ativo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_campo_parametro", x => x.id);
                    table.CheckConstraint("ck_campo_parametro_tipo_dado", "tipo_dado IN ('TEXTO', 'NUMERO', 'DATA', 'BOOLEANO', 'SELECT', 'MULTISELECT')");
                    table.ForeignKey(
                        name: "fk_campo_parametro_tipo_regra_tipo_regra_id",
                        column: x => x.tipo_regra_id,
                        principalTable: "Tipo_Regra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campanha",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    descricao = table.Column<string>(type: "text", nullable: true),
                    grupo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    data_inicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    data_fim = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    tipo_beneficio_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valor_beneficio = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    gestor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    data_decisao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    justificativa_rejeicao = table.Column<string>(type: "text", nullable: true),
                    data_publicacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_campanha", x => x.id);
                    table.CheckConstraint("ck_campanha_periodo", "data_fim >= data_inicio");
                    table.ForeignKey(
                        name: "fk_campanha_grupo_lojas_grupo_id",
                        column: x => x.grupo_id,
                        principalTable: "Grupo_Lojas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_campanha_tipo_beneficio_tipo_beneficio_id",
                        column: x => x.tipo_beneficio_id,
                        principalTable: "Tipo_Beneficio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_campanha_usuario_gestor_id",
                        column: x => x.gestor_id,
                        principalTable: "Usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Log_Operacao",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    operacao = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    entidade = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entidade_id = table.Column<Guid>(type: "uuid", nullable: true),
                    data_operacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    detalhes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_log_operacao", x => x.id);
                    table.ForeignKey(
                        name: "fk_log_operacao_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "Usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Refresh_Token",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    expira_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revogado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_token", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_token_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "Usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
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
                    table.PrimaryKey("pk_campanha_canal", x => new { x.campanha_id, x.canal_id });
                    table.ForeignKey(
                        name: "fk_campanha_canal_campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_campanha_canal_canal_canal_id",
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
                    table.PrimaryKey("pk_campanha_loja", x => new { x.campanha_id, x.loja_id });
                    table.ForeignKey(
                        name: "fk_campanha_loja_campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_campanha_loja_loja_loja_id",
                        column: x => x.loja_id,
                        principalTable: "Loja",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campanha_Regra",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_regra_id = table.Column<Guid>(type: "uuid", nullable: false),
                    descricao = table.Column<string>(type: "text", nullable: true),
                    valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    quantidade = table.Column<int>(type: "integer", nullable: true),
                    configuracao = table.Column<string>(type: "jsonb", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_campanha_regra", x => x.id);
                    table.ForeignKey(
                        name: "fk_campanha_regra_campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_campanha_regra_tipo_regra_tipo_regra_id",
                        column: x => x.tipo_regra_id,
                        principalTable: "Tipo_Regra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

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

            migrationBuilder.CreateTable(
                name: "Solicitacao_Publicacao",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    solicitante_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analista_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    data_solicitacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_analise = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    observacao = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_solicitacao_publicacao", x => x.id);
                    table.ForeignKey(
                        name: "fk_solicitacao_publicacao_campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitacao_publicacao_usuario_analista_id",
                        column: x => x.analista_id,
                        principalTable: "Usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_solicitacao_publicacao_usuario_solicitante_id",
                        column: x => x.solicitante_id,
                        principalTable: "Usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Transacao_Compra",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    venda_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    loja_id = table.Column<Guid>(type: "uuid", nullable: false),
                    canal_id = table.Column<Guid>(type: "uuid", nullable: false),
                    voucher_id = table.Column<Guid>(type: "uuid", nullable: true),
                    valor_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    valor_desconto = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    codigo_voucher_informado = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    motivo_rejeicao_voucher = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    resultado_voucher = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    data_compra = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_transacao_compra", x => x.id);
                    table.ForeignKey(
                        name: "fk_transacao_compra_canal_canal_id",
                        column: x => x.canal_id,
                        principalTable: "Canal",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transacao_compra_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "Cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_transacao_compra_loja_loja_id",
                        column: x => x.loja_id,
                        principalTable: "Loja",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Transacao_Item",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    transacao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    categoria_id = table.Column<Guid>(type: "uuid", nullable: true),
                    descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    quantidade = table.Column<int>(type: "integer", nullable: false),
                    valor_unitario = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    valor_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_transacao_item", x => x.id);
                    table.ForeignKey(
                        name: "fk_transacao_item_transacao_compra_transacao_id",
                        column: x => x.transacao_id,
                        principalTable: "Transacao_Compra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Voucher",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    codigo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transacao_origem_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    data_geracao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    data_validade = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    data_utilizacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_voucher", x => x.id);
                    table.CheckConstraint("ck_voucher_status", "status IN ('Disponível', 'Utilizado', 'Expirado', 'Cancelado')");
                    table.ForeignKey(
                        name: "fk_voucher_campanha_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "Campanha",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_voucher_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "Cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_voucher_transacao_compra_transacao_origem_id",
                        column: x => x.transacao_origem_id,
                        principalTable: "Transacao_Compra",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Voucher_Historico",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    voucher_id = table.Column<Guid>(type: "uuid", nullable: false),
                    usuario_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status_anterior = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    status_novo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    data_alteracao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    observacao = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_voucher_historico", x => x.id);
                    table.CheckConstraint("ck_voucher_historico_status_anterior", "status_anterior IS NULL OR status_anterior IN ('Disponível', 'Utilizado', 'Expirado', 'Cancelado')");
                    table.CheckConstraint("ck_voucher_historico_status_novo", "status_novo IN ('Disponível', 'Utilizado', 'Expirado', 'Cancelado')");
                    table.ForeignKey(
                        name: "fk_voucher_historico_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "Usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_voucher_historico_voucher_voucher_id",
                        column: x => x.voucher_id,
                        principalTable: "Voucher",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_campanha_gestor_id",
                table: "Campanha",
                column: "gestor_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_grupo_id",
                table: "Campanha",
                column: "grupo_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_tipo_beneficio_id",
                table: "Campanha",
                column: "tipo_beneficio_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_canal_canal_id",
                table: "Campanha_Canal",
                column: "canal_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_loja_loja_id",
                table: "Campanha_Loja",
                column: "loja_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_regra_campanha_id",
                table: "Campanha_Regra",
                column: "campanha_id");

            migrationBuilder.CreateIndex(
                name: "ix_campanha_regra_tipo_regra_id",
                table: "Campanha_Regra",
                column: "tipo_regra_id");

            migrationBuilder.CreateIndex(
                name: "ux_campo_parametro_tipo_regra_id_chave",
                table: "Campo_Parametro",
                columns: new[] { "tipo_regra_id", "chave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_chave_api_hash",
                table: "Chave_Api",
                column: "hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_cliente_cpf",
                table: "Cliente",
                column: "cpf",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_log_operacao_usuario_id",
                table: "Log_Operacao",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_loja_grupo_id",
                table: "Loja",
                column: "grupo_id");

            migrationBuilder.CreateIndex(
                name: "ux_loja_cnpj",
                table: "Loja",
                column: "cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Refresh_Token_usuario_id",
                table: "Refresh_Token",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_refresh_token_token_hash",
                table: "Refresh_Token",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_restricoes_campanha_campanha_id",
                table: "Restricoes_Campanha",
                column: "campanha_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_solicitacao_publicacao_analista_id",
                table: "Solicitacao_Publicacao",
                column: "analista_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitacao_publicacao_campanha_id",
                table: "Solicitacao_Publicacao",
                column: "campanha_id");

            migrationBuilder.CreateIndex(
                name: "ix_solicitacao_publicacao_solicitante_id",
                table: "Solicitacao_Publicacao",
                column: "solicitante_id");

            migrationBuilder.CreateIndex(
                name: "ux_tipo_beneficio_codigo",
                table: "Tipo_Beneficio",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_tipo_regra_codigo",
                table: "Tipo_Regra",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_transacao_compra_canal_id",
                table: "Transacao_Compra",
                column: "canal_id");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_compra_cliente_id",
                table: "Transacao_Compra",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_compra_loja_id",
                table: "Transacao_Compra",
                column: "loja_id");

            migrationBuilder.CreateIndex(
                name: "ix_transacao_compra_voucher_id",
                table: "Transacao_Compra",
                column: "voucher_id");

            migrationBuilder.CreateIndex(
                name: "ux_transacao_compra_venda_id",
                table: "Transacao_Compra",
                column: "venda_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_transacao_item_transacao_id",
                table: "Transacao_Item",
                column: "transacao_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_grupo_id",
                table: "Usuario",
                column: "grupo_id");

            migrationBuilder.CreateIndex(
                name: "ux_usuario_email",
                table: "Usuario",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_voucher_campanha_id",
                table: "Voucher",
                column: "campanha_id");

            migrationBuilder.CreateIndex(
                name: "ix_voucher_cliente_id",
                table: "Voucher",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "ux_voucher_codigo",
                table: "Voucher",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_voucher_transacao_origem_id_campanha_id",
                table: "Voucher",
                columns: new[] { "transacao_origem_id", "campanha_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_voucher_historico_usuario_id",
                table: "Voucher_Historico",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_voucher_historico_voucher_id",
                table: "Voucher_Historico",
                column: "voucher_id");

            migrationBuilder.AddForeignKey(
                name: "fk_transacao_compra_voucher_voucher_id",
                table: "Transacao_Compra",
                column: "voucher_id",
                principalTable: "Voucher",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_campanha_grupo_lojas_grupo_id",
                table: "Campanha");

            migrationBuilder.DropForeignKey(
                name: "fk_loja_grupo_lojas_grupo_id",
                table: "Loja");

            migrationBuilder.DropForeignKey(
                name: "fk_usuario_grupo_lojas_grupo_id",
                table: "Usuario");

            migrationBuilder.DropForeignKey(
                name: "fk_campanha_tipo_beneficio_tipo_beneficio_id",
                table: "Campanha");

            migrationBuilder.DropForeignKey(
                name: "fk_campanha_usuario_gestor_id",
                table: "Campanha");

            migrationBuilder.DropForeignKey(
                name: "fk_voucher_campanha_campanha_id",
                table: "Voucher");

            migrationBuilder.DropForeignKey(
                name: "fk_transacao_compra_canal_canal_id",
                table: "Transacao_Compra");

            migrationBuilder.DropForeignKey(
                name: "fk_transacao_compra_loja_loja_id",
                table: "Transacao_Compra");

            migrationBuilder.DropForeignKey(
                name: "fk_transacao_compra_cliente_cliente_id",
                table: "Transacao_Compra");

            migrationBuilder.DropForeignKey(
                name: "fk_voucher_cliente_cliente_id",
                table: "Voucher");

            migrationBuilder.DropForeignKey(
                name: "fk_transacao_compra_voucher_voucher_id",
                table: "Transacao_Compra");

            migrationBuilder.DropTable(
                name: "Campanha_Canal");

            migrationBuilder.DropTable(
                name: "Campanha_Loja");

            migrationBuilder.DropTable(
                name: "Campanha_Regra");

            migrationBuilder.DropTable(
                name: "Campo_Parametro");

            migrationBuilder.DropTable(
                name: "Chave_Api");

            migrationBuilder.DropTable(
                name: "Log_Operacao");

            migrationBuilder.DropTable(
                name: "Refresh_Token");

            migrationBuilder.DropTable(
                name: "Restricoes_Campanha");

            migrationBuilder.DropTable(
                name: "Solicitacao_Publicacao");

            migrationBuilder.DropTable(
                name: "Transacao_Item");

            migrationBuilder.DropTable(
                name: "Voucher_Historico");

            migrationBuilder.DropTable(
                name: "Tipo_Regra");

            migrationBuilder.DropTable(
                name: "Grupo_Lojas");

            migrationBuilder.DropTable(
                name: "Tipo_Beneficio");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "Campanha");

            migrationBuilder.DropTable(
                name: "Canal");

            migrationBuilder.DropTable(
                name: "Loja");

            migrationBuilder.DropTable(
                name: "Cliente");

            migrationBuilder.DropTable(
                name: "Voucher");

            migrationBuilder.DropTable(
                name: "Transacao_Compra");
        }
    }
}
