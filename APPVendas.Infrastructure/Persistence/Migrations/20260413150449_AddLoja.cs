using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TB_LOJ_LOJA",
                columns: table => new
                {
                    LOJID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LOJCNPJ = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    LOJFANTASIA = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    LOJRAZAOSOCIAL = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    LOJCELULAR = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LOJENDERECO = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    LOJDATACADASTRO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TB_LOJ_LOJA", x => x.LOJID);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TB_LOJ_LOJA");
        }
    }
}
