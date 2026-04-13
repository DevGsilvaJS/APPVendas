using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniquePagamentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TB_FPG_FORMAPAGAMENTO_MPGID",
                table: "TB_FPG_FORMAPAGAMENTO");

            migrationBuilder.CreateIndex(
                name: "IX_TB_MPG_MEIOPAGAMENTO_MPGDESCRICAO",
                table: "TB_MPG_MEIOPAGAMENTO",
                column: "MPGDESCRICAO",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TB_FPG_FORMAPAGAMENTO_MPGID_FPGDESCRICAO_FPGNUMEROPARCELA",
                table: "TB_FPG_FORMAPAGAMENTO",
                columns: new[] { "MPGID", "FPGDESCRICAO", "FPGNUMEROPARCELA" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TB_MPG_MEIOPAGAMENTO_MPGDESCRICAO",
                table: "TB_MPG_MEIOPAGAMENTO");

            migrationBuilder.DropIndex(
                name: "IX_TB_FPG_FORMAPAGAMENTO_MPGID_FPGDESCRICAO_FPGNUMEROPARCELA",
                table: "TB_FPG_FORMAPAGAMENTO");

            migrationBuilder.CreateIndex(
                name: "IX_TB_FPG_FORMAPAGAMENTO_MPGID",
                table: "TB_FPG_FORMAPAGAMENTO",
                column: "MPGID");
        }
    }
}
