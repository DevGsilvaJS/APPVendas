using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCaixaMovimentacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TB_CXM_CAIXAMOVIMENTACAO",
                columns: table => new
                {
                    CXMID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CXMDATA = table.Column<DateOnly>(type: "date", nullable: false),
                    CXMTIPO = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false),
                    CXMVALOR = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PEDID = table.Column<int>(type: "integer", nullable: true),
                    MPGID = table.Column<int>(type: "integer", nullable: true),
                    CXMOBSERVACAO = table.Column<string>(type: "character varying(252)", maxLength: 252, nullable: true),
                    CXMDATACADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_CXM_CAIXAMOVIMENTACAO", x => x.CXMID);
                    table.ForeignKey(
                        name: "FK_TB_CXM_CAIXAMOVIMENTACAO_TB_MPG_MEIOPAGAMENTO_MPGID",
                        column: x => x.MPGID,
                        principalTable: "TB_MPG_MEIOPAGAMENTO",
                        principalColumn: "MPGID");
                    table.ForeignKey(
                        name: "FK_TB_CXM_CAIXAMOVIMENTACAO_TB_PED_PEDIDO_PEDID",
                        column: x => x.PEDID,
                        principalTable: "TB_PED_PEDIDO",
                        principalColumn: "PEDID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_TB_CXM_CAIXAMOVIMENTACAO_CXMDATA",
                table: "TB_CXM_CAIXAMOVIMENTACAO",
                column: "CXMDATA");

            migrationBuilder.CreateIndex(
                name: "IX_TB_CXM_CAIXAMOVIMENTACAO_MPGID",
                table: "TB_CXM_CAIXAMOVIMENTACAO",
                column: "MPGID");

            migrationBuilder.CreateIndex(
                name: "IX_TB_CXM_CAIXAMOVIMENTACAO_PEDID",
                table: "TB_CXM_CAIXAMOVIMENTACAO",
                column: "PEDID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TB_CXM_CAIXAMOVIMENTACAO");
        }
    }
}
