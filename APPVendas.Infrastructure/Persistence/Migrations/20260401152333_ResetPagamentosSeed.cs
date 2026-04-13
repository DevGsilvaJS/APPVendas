using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APPVendas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ResetPagamentosSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Limpa e recria os meios/formas de pagamento para o padrão:
            // - DINHEIRO 1x
            // - PIX 1x
            // - CARTÃO DE CRÉDITO 1x..12x
            //
            // Observação: existe FK de TB_VPE_VENDAPEDIDO -> TB_FPG_FORMAPAGAMENTO (FPGID).
            // Para não quebrar integridade, zeramos o FPGID antes de apagar as formas.
            migrationBuilder.Sql(@"
UPDATE ""TB_VPE_VENDAPEDIDO""
SET ""FPGID"" = NULL
WHERE ""FPGID"" IS NOT NULL;

DELETE FROM ""TB_FPG_FORMAPAGAMENTO"";
DELETE FROM ""TB_MPG_MEIOPAGAMENTO"";

INSERT INTO ""TB_MPG_MEIOPAGAMENTO"" (""MPGDESCRICAO"", ""MPGSTATUS"")
VALUES
  ('DINHEIRO', 1),
  ('PIX', 1),
  ('CARTÃO DE CRÉDITO', 1);

-- DINHEIRO 1x
INSERT INTO ""TB_FPG_FORMAPAGAMENTO"" (""MPGID"", ""FPGDESCRICAO"", ""FPGNUMEROPARCELA"", ""FPGSTATUS"")
SELECT m.""MPGID"", 'DINHEIRO', 1, 1
FROM ""TB_MPG_MEIOPAGAMENTO"" m
WHERE m.""MPGDESCRICAO"" = 'DINHEIRO';

-- PIX 1x
INSERT INTO ""TB_FPG_FORMAPAGAMENTO"" (""MPGID"", ""FPGDESCRICAO"", ""FPGNUMEROPARCELA"", ""FPGSTATUS"")
SELECT m.""MPGID"", 'PIX', 1, 1
FROM ""TB_MPG_MEIOPAGAMENTO"" m
WHERE m.""MPGDESCRICAO"" = 'PIX';

-- CARTÃO DE CRÉDITO 1x..12x
INSERT INTO ""TB_FPG_FORMAPAGAMENTO"" (""MPGID"", ""FPGDESCRICAO"", ""FPGNUMEROPARCELA"", ""FPGSTATUS"")
SELECT m.""MPGID"", 'CARTÃO DE CRÉDITO', gs, 1
FROM ""TB_MPG_MEIOPAGAMENTO"" m
CROSS JOIN generate_series(1, 12) AS gs
WHERE m.""MPGDESCRICAO"" = 'CARTÃO DE CRÉDITO';
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Não desfaz o seed automaticamente (evita recriar dados removidos).
        }
    }
}
