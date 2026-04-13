using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniquePessoaNome : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Deduplica pessoas por nome antes de aplicar índice único.
            // Estratégia: para cada PESNOME duplicado, mantém menor PESID e remapeia FKs.
            migrationBuilder.Sql(@"
WITH canon AS (
    SELECT ""PESNOME"", MIN(""PESID"") AS keep_id
    FROM ""TB_PES_PESSOA""
    GROUP BY ""PESNOME""
),
dupes AS (
    SELECT p.""PESID"" AS dup_id, c.keep_id, p.""PESNOME""
    FROM ""TB_PES_PESSOA"" p
    JOIN canon c ON c.""PESNOME"" = p.""PESNOME""
    WHERE p.""PESID"" <> c.keep_id
)
UPDATE ""TB_CLI_CLIENTE"" c
SET ""PESID"" = d.keep_id
FROM dupes d
WHERE c.""PESID"" = d.dup_id;

WITH canon AS (
    SELECT ""PESNOME"", MIN(""PESID"") AS keep_id
    FROM ""TB_PES_PESSOA""
    GROUP BY ""PESNOME""
),
dupes AS (
    SELECT p.""PESID"" AS dup_id, c.keep_id
    FROM ""TB_PES_PESSOA"" p
    JOIN canon c ON c.""PESNOME"" = p.""PESNOME""
    WHERE p.""PESID"" <> c.keep_id
)
UPDATE ""TB_TEL_TELEFONE"" t
SET ""PESID"" = d.keep_id
FROM dupes d
WHERE t.""PESID"" = d.dup_id;

WITH canon AS (
    SELECT ""PESNOME"", MIN(""PESID"") AS keep_id
    FROM ""TB_PES_PESSOA""
    GROUP BY ""PESNOME""
),
dupes AS (
    SELECT p.""PESID"" AS dup_id, c.keep_id
    FROM ""TB_PES_PESSOA"" p
    JOIN canon c ON c.""PESNOME"" = p.""PESNOME""
    WHERE p.""PESID"" <> c.keep_id
)
UPDATE ""TB_PED_PEDIDO"" p
SET ""PESID"" = d.keep_id
FROM dupes d
WHERE p.""PESID"" = d.dup_id;

WITH canon AS (
    SELECT ""PESNOME"", MIN(""PESID"") AS keep_id
    FROM ""TB_PES_PESSOA""
    GROUP BY ""PESNOME""
),
dupes AS (
    SELECT p.""PESID"" AS dup_id, c.keep_id
    FROM ""TB_PES_PESSOA"" p
    JOIN canon c ON c.""PESNOME"" = p.""PESNOME""
    WHERE p.""PESID"" <> c.keep_id
)
UPDATE ""TB_REC_RECEITA"" r
SET ""PESID"" = d.keep_id
FROM dupes d
WHERE r.""PESID"" = d.dup_id;

WITH canon AS (
    SELECT ""PESNOME"", MIN(""PESID"") AS keep_id
    FROM ""TB_PES_PESSOA""
    GROUP BY ""PESNOME""
),
dupes AS (
    SELECT p.""PESID"" AS dup_id, c.keep_id
    FROM ""TB_PES_PESSOA"" p
    JOIN canon c ON c.""PESNOME"" = p.""PESNOME""
    WHERE p.""PESID"" <> c.keep_id
)
DELETE FROM ""TB_PES_PESSOA"" p
USING dupes d
WHERE p.""PESID"" = d.dup_id;
");

            migrationBuilder.CreateIndex(
                name: "IX_TB_PES_PESSOA_PESNOME",
                table: "TB_PES_PESSOA",
                column: "PESNOME",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TB_PES_PESSOA_PESNOME",
                table: "TB_PES_PESSOA");
        }
    }
}
