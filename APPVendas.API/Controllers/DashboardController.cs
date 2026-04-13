using APPVendas.Application.Contracts.Dashboard;
using APPVendas.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.API.Controllers;

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly AppVendasDbContext _db;

    public DashboardController(AppVendasDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Resumo no período: totais de caixa (movimentações) e indicadores de vendas (pedidos no intervalo).
    /// Query: dataInicio, dataFim (yyyy-MM-dd). Padrão: dia atual. Se início &gt; fim, inverte.
    /// </summary>
    [HttpGet("resumo")]
    public async Task<ActionResult<DashboardResumoDto>> Resumo(
        [FromQuery] string? dataInicio,
        [FromQuery] string? dataFim,
        CancellationToken ct)
    {
        var (ini, fim) = ParsePeriodo(dataInicio, dataFim);

        // --- Caixa (mesma regra do fechamento: E entra, S sai) ---
        var movs = await _db.CaixaMovimentacoes
            .AsNoTracking()
            .Where(m => m.CxmData >= ini && m.CxmData <= fim && m.PedId != null && m.MpgId != null)
            .Select(m => new
            {
                m.CxmTipo,
                m.CxmValor,
                Meio = _db.MeiosPagamento
                    .Where(mp => mp.MpgId == m.MpgId)
                    .Select(mp => mp.MpgDescricao)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        decimal Signed(string tipo, decimal valor) =>
            string.Equals(tipo, "S", StringComparison.OrdinalIgnoreCase) ? -valor : valor;

        static string Cat(string? meio)
        {
            var m = (meio ?? string.Empty).Trim().ToUpperInvariant();
            if (m.Contains("PIX")) return "PIX";
            if (m.Contains("DINHEIRO")) return "DINHEIRO";
            return "CARTAO";
        }

        decimal td = 0, tc = 0, tp = 0;
        foreach (var x in movs)
        {
            var v = Signed(x.CxmTipo, x.CxmValor);
            switch (Cat(x.Meio))
            {
                case "DINHEIRO": td += v; break;
                case "PIX": tp += v; break;
                default: tc += v; break;
            }
        }

        td = Round2(td);
        tc = Round2(tc);
        tp = Round2(tp);
        var totalCaixa = Round2(td + tc + tp);

        // --- Vendas no período (não canceladas) ---
        var pedidos = await _db.Pedidos
            .AsNoTracking()
            .Where(p => p.PedDataCadastro >= ini && p.PedDataCadastro <= fim && p.PedStatus != 9)
            .Select(p => new
            {
                p.PedValorLiquido,
                p.PedDesconto,
                TotalPago = p.Vendas.Where(v => v.VpeStatus == "A").Sum(v => (decimal?)v.VpeValor) ?? 0m,
            })
            .ToListAsync(ct);

        var qtd = pedidos.Count;
        var faturamento = Round2(pedidos.Sum(p => p.PedValorLiquido));
        var desconto = Round2(pedidos.Sum(p => p.PedDesconto));

        decimal saldoAcumulado = 0;
        foreach (var p in pedidos)
        {
            var liq = Round2(p.PedValorLiquido);
            var pago = Round2(p.TotalPago);
            saldoAcumulado += Math.Max(0m, Round2(liq - pago));
        }

        var saldoReceber = Round2(saldoAcumulado);
        var ticket = qtd > 0 ? Round2(faturamento / qtd) : 0m;

        return Ok(new DashboardResumoDto(
            ini,
            fim,
            td,
            tc,
            tp,
            totalCaixa,
            qtd,
            faturamento,
            desconto,
            saldoReceber,
            ticket
        ));
    }

    private static (DateOnly Inicio, DateOnly Fim) ParsePeriodo(string? dataInicio, string? dataFim)
    {
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var ini = TryParseIso(dataInicio) ?? hoje;
        var f = TryParseIso(dataFim) ?? hoje;
        if (ini > f)
            (ini, f) = (f, ini);
        return (ini, f);
    }

    private static DateOnly? TryParseIso(string? value)
    {
        var s = (value ?? string.Empty).Trim();
        return !string.IsNullOrWhiteSpace(s) && DateOnly.TryParseExact(s, "yyyy-MM-dd", out var d) ? d : null;
    }

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
