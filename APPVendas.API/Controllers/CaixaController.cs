using APPVendas.Application.Contracts.Caixa;
using APPVendas.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.API.Controllers;

[ApiController]
[Route("api/caixa")]
public sealed class CaixaController : ControllerBase
{
    private readonly AppVendasDbContext _db;

    public CaixaController(AppVendasDbContext db)
    {
        _db = db;
    }

    [HttpGet("fechamento")]
    public async Task<ActionResult<FechamentoCaixaResponse>> BuscarFechamento([FromQuery] string? data, CancellationToken ct)
    {
        var d = ParseDateOnlyOrToday(data);

        var movs = await _db.CaixaMovimentacoes
            .AsNoTracking()
            .Where(m => m.CxmData == d && m.PedId != null)
            .Select(m => new
            {
                PedidoId = m.PedId!.Value,
                m.CxmTipo,
                m.CxmValor,
                Meio = _db.MeiosPagamento
                    .Where(mp => mp.MpgId == m.MpgId)
                    .Select(mp => mp.MpgDescricao)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        if (movs.Count == 0)
            return Ok(new FechamentoCaixaResponse(d, new List<FechamentoCaixaVendaDto>()));

        var pedidoIds = movs.Select(m => m.PedidoId).Distinct().ToList();

        var pedidos = await _db.Pedidos
            .AsNoTracking()
            .Include(p => p.Pessoa)
            .Where(p => pedidoIds.Contains(p.PedId))
            .Select(p => new
            {
                p.PedId,
                p.PedNumero,
                Cliente = p.Pessoa.PesNome,
                p.PedStatus,
            })
            .ToListAsync(ct);

        var mapPedido = pedidos.ToDictionary(p => p.PedId, p => p);

        decimal Signed(string tipo, decimal valor) => string.Equals(tipo, "S", StringComparison.OrdinalIgnoreCase) ? -valor : valor;

        static string Cat(string? meio)
        {
            var m = (meio ?? string.Empty).Trim().ToUpperInvariant();
            if (m.Contains("PIX")) return "PIX";
            if (m.Contains("DINHEIRO")) return "DINHEIRO";
            return "CARTAO";
        }

        var vendas = movs
            .GroupBy(m => m.PedidoId)
            .Select(g =>
            {
                mapPedido.TryGetValue(g.Key, out var p);

                var dinheiro = g.Where(x => Cat(x.Meio) == "DINHEIRO").Sum(x => Signed(x.CxmTipo, x.CxmValor));
                var pix = g.Where(x => Cat(x.Meio) == "PIX").Sum(x => Signed(x.CxmTipo, x.CxmValor));
                var cartao = g.Where(x => Cat(x.Meio) == "CARTAO").Sum(x => Signed(x.CxmTipo, x.CxmValor));

                dinheiro = Round2(dinheiro);
                pix = Round2(pix);
                cartao = Round2(cartao);

                var total = Round2(dinheiro + pix + cartao);

                return new FechamentoCaixaVendaDto(
                    g.Key,
                    p?.PedNumero ?? 0,
                    p?.Cliente ?? "-",
                    dinheiro,
                    cartao,
                    pix,
                    total,
                    p?.PedStatus == 9
                );
            })
            .OrderBy(v => v.Os)
            .ToList();

        return Ok(new FechamentoCaixaResponse(d, vendas));
    }

    private static DateOnly ParseDateOnlyOrToday(string? value)
    {
        var s = (value ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(s) && DateOnly.TryParseExact(s, "yyyy-MM-dd", out var d))
            return d;
        return DateOnly.FromDateTime(DateTime.Today);
    }

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

