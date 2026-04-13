using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPessoaCelularDataNascimento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PESCELULAR",
                table: "TB_PES_PESSOA",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PESDTNASC",
                table: "TB_PES_PESSOA",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PESDTNASC",
                table: "TB_PES_PESSOA");

            migrationBuilder.DropColumn(
                name: "PESCELULAR",
                table: "TB_PES_PESSOA");
        }
    }
}
