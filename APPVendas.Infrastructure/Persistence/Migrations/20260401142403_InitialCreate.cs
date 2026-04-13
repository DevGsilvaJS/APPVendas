using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TB_MPG_MEIOPAGAMENTO",
                columns: table => new
                {
                    MPGID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MPGDESCRICAO = table.Column<string>(type: "text", nullable: false),
                    MPGSTATUS = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_MPG_MEIOPAGAMENTO", x => x.MPGID);
                });

            migrationBuilder.CreateTable(
                name: "TB_PES_PESSOA",
                columns: table => new
                {
                    PESID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PESNOME = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_PES_PESSOA", x => x.PESID);
                });

            migrationBuilder.CreateTable(
                name: "TB_FPG_FORMAPAGAMENTO",
                columns: table => new
                {
                    FPGID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MPGID = table.Column<int>(type: "integer", nullable: false),
                    FPGDESCRICAO = table.Column<string>(type: "text", nullable: false),
                    FPGNUMEROPARCELA = table.Column<int>(type: "integer", nullable: false),
                    FPGSTATUS = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_FPG_FORMAPAGAMENTO", x => x.FPGID);
                    table.ForeignKey(
                        name: "FK_TB_FPG_FORMAPAGAMENTO_TB_MPG_MEIOPAGAMENTO_MPGID",
                        column: x => x.MPGID,
                        principalTable: "TB_MPG_MEIOPAGAMENTO",
                        principalColumn: "MPGID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TB_CLI_CLIENTE",
                columns: table => new
                {
                    CLIID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PESID = table.Column<int>(type: "integer", nullable: false),
                    CLIDATACADASTRO = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_CLI_CLIENTE", x => x.CLIID);
                    table.ForeignKey(
                        name: "FK_TB_CLI_CLIENTE_TB_PES_PESSOA_PESID",
                        column: x => x.PESID,
                        principalTable: "TB_PES_PESSOA",
                        principalColumn: "PESID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TB_PED_PEDIDO",
                columns: table => new
                {
                    PEDID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PESID = table.Column<int>(type: "integer", nullable: false),
                    PEDNUMERO = table.Column<int>(type: "integer", nullable: false),
                    PEDSTATUS = table.Column<int>(type: "integer", nullable: false),
                    PEDDATACADASTRO = table.Column<DateOnly>(type: "date", nullable: false),
                    PEDVALOR = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PEDDESCONTO = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PEDVALORLIQUIDO = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PEDOBSERVACAO = table.Column<string>(type: "character varying(252)", maxLength: 252, nullable: true),
                    PEDDTENTREGA = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_PED_PEDIDO", x => x.PEDID);
                    table.ForeignKey(
                        name: "FK_TB_PED_PEDIDO_TB_PES_PESSOA_PESID",
                        column: x => x.PESID,
                        principalTable: "TB_PES_PESSOA",
                        principalColumn: "PESID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TB_TEL_TELEFONE",
                columns: table => new
                {
                    TELID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PESID = table.Column<int>(type: "integer", nullable: false),
                    TELDDD = table.Column<int>(type: "integer", nullable: false),
                    TELNUMERO = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_TEL_TELEFONE", x => x.TELID);
                    table.ForeignKey(
                        name: "FK_TB_TEL_TELEFONE_TB_PES_PESSOA_PESID",
                        column: x => x.PESID,
                        principalTable: "TB_PES_PESSOA",
                        principalColumn: "PESID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TB_PIT_PEDIDOITEM",
                columns: table => new
                {
                    PITID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PEDID = table.Column<int>(type: "integer", nullable: false),
                    PITDESCRICAO = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PITQTD = table.Column<int>(type: "integer", nullable: false),
                    PITVALORUNITARIO = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PITVALORTOTAL = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_PIT_PEDIDOITEM", x => x.PITID);
                    table.ForeignKey(
                        name: "FK_TB_PIT_PEDIDOITEM_TB_PED_PEDIDO_PEDID",
                        column: x => x.PEDID,
                        principalTable: "TB_PED_PEDIDO",
                        principalColumn: "PEDID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TB_REC_RECEITA",
                columns: table => new
                {
                    RECID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PESID = table.Column<int>(type: "integer", nullable: false),
                    PEDID = table.Column<int>(type: "integer", nullable: true),
                    RECDATA = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_REC_RECEITA", x => x.RECID);
                    table.ForeignKey(
                        name: "FK_TB_REC_RECEITA_TB_PED_PEDIDO_PEDID",
                        column: x => x.PEDID,
                        principalTable: "TB_PED_PEDIDO",
                        principalColumn: "PEDID");
                    table.ForeignKey(
                        name: "FK_TB_REC_RECEITA_TB_PES_PESSOA_PESID",
                        column: x => x.PESID,
                        principalTable: "TB_PES_PESSOA",
                        principalColumn: "PESID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TB_VPE_VENDAPEDIDO",
                columns: table => new
                {
                    VPEID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PEDID = table.Column<int>(type: "integer", nullable: false),
                    FPGID = table.Column<int>(type: "integer", nullable: true),
                    VPESTATUS = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_VPE_VENDAPEDIDO", x => x.VPEID);
                    table.ForeignKey(
                        name: "FK_TB_VPE_VENDAPEDIDO_TB_FPG_FORMAPAGAMENTO_FPGID",
                        column: x => x.FPGID,
                        principalTable: "TB_FPG_FORMAPAGAMENTO",
                        principalColumn: "FPGID");
                    table.ForeignKey(
                        name: "FK_TB_VPE_VENDAPEDIDO_TB_PED_PEDIDO_PEDID",
                        column: x => x.PEDID,
                        principalTable: "TB_PED_PEDIDO",
                        principalColumn: "PEDID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TB_DIO_DIOPTRIA",
                columns: table => new
                {
                    DIOID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RECID = table.Column<int>(type: "integer", nullable: false),
                    RECOLHO = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    RECESF = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    RECCIL = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    RECEIXO = table.Column<int>(type: "integer", nullable: false),
                    RECALTURA = table.Column<int>(type: "integer", nullable: true),
                    RECDNP = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_DIO_DIOPTRIA", x => x.DIOID);
                    table.ForeignKey(
                        name: "FK_TB_DIO_DIOPTRIA_TB_REC_RECEITA_RECID",
                        column: x => x.RECID,
                        principalTable: "TB_REC_RECEITA",
                        principalColumn: "RECID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TB_CLI_CLIENTE_PESID",
                table: "TB_CLI_CLIENTE",
                column: "PESID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_DIO_DIOPTRIA_RECID",
                table: "TB_DIO_DIOPTRIA",
                column: "RECID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_FPG_FORMAPAGAMENTO_MPGID",
                table: "TB_FPG_FORMAPAGAMENTO",
                column: "MPGID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_PED_PEDIDO_PESID",
                table: "TB_PED_PEDIDO",
                column: "PESID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_PIT_PEDIDOITEM_PEDID",
                table: "TB_PIT_PEDIDOITEM",
                column: "PEDID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_REC_RECEITA_PEDID",
                table: "TB_REC_RECEITA",
                column: "PEDID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_REC_RECEITA_PESID",
                table: "TB_REC_RECEITA",
                column: "PESID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_TEL_TELEFONE_PESID",
                table: "TB_TEL_TELEFONE",
                column: "PESID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_VPE_VENDAPEDIDO_FPGID",
                table: "TB_VPE_VENDAPEDIDO",
                column: "FPGID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_VPE_VENDAPEDIDO_PEDID",
                table: "TB_VPE_VENDAPEDIDO",
                column: "PEDID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TB_CLI_CLIENTE");

            migrationBuilder.DropTable(
                name: "TB_DIO_DIOPTRIA");

            migrationBuilder.DropTable(
                name: "TB_PIT_PEDIDOITEM");

            migrationBuilder.DropTable(
                name: "TB_TEL_TELEFONE");

            migrationBuilder.DropTable(
                name: "TB_VPE_VENDAPEDIDO");

            migrationBuilder.DropTable(
                name: "TB_REC_RECEITA");

            migrationBuilder.DropTable(
                name: "TB_FPG_FORMAPAGAMENTO");

            migrationBuilder.DropTable(
                name: "TB_PED_PEDIDO");

            migrationBuilder.DropTable(
                name: "TB_MPG_MEIOPAGAMENTO");

            migrationBuilder.DropTable(
                name: "TB_PES_PESSOA");
        }
    }
}
