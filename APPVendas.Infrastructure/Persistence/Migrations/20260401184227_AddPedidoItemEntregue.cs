using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPedidoItemEntregue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PITENTREGUE",
                table: "TB_PIT_PEDIDOITEM",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PITENTREGUE",
                table: "TB_PIT_PEDIDOITEM");
        }
    }
}
