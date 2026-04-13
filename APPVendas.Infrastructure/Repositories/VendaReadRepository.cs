using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Contracts.Vendas;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Repositories;

public sealed class VendaReadRepository : IVendaReadRepository
{
    private readonly AppVendasDbContext _db;

    public VendaReadRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<VendaListItemDto>> BuscarAsync(string? campo, string? q, int take, CancellationToken ct)
    {
        take = take is > 0 and <= 500 ? take : 100;

        var query = _db.Pedidos
            .AsNoTracking()
            .Include(p => p.Pessoa)
            .Include(p => p.Itens)
            .AsQueryable();

        var term = (q ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(term) && term != "%")
        {
            var c = (campo ?? string.Empty).Trim().ToLowerInvariant();

            if (c is "data")
            {
                var date = TryParseDateOnly(term);
                if (date is not null)
                {
                    query = query.Where(p => p.PedDataCadastro == date.Value);
                }
                else
                {
                    // fallback: sem parse válido, não retorna nada
                    query = query.Where(_ => false);
                }
            }
            else if (c is "pednumero" or "os" or "ped_numero")
            {
                if (int.TryParse(new string(term.Where(char.IsDigit).ToArray()), out var os) && os > 0)
                    query = query.Where(p => p.PedNumero == os);
                else
                    query = query.Where(_ => false);
            }
            else
            {
                var t = term.ToLowerInvariant();
                query = query.Where(p => p.Pessoa.PesNome.ToLower().Contains(t));
            }
        }

        var raw = await query
            .OrderByDescending(p => p.PedId)
            .Take(take)
            .Select(p => new
            {
                p.PedId,
                p.PedNumero,
                Cliente = p.Pessoa.PesNome,
                p.PedDataCadastro,
                p.PedStatus,
                p.PedValor,
                p.PedDesconto,
                p.PedValorLiquido,
                TotalPago = p.Vendas
                    .Where(v => v.VpeStatus == "A")
                    .Sum(v => (decimal?)v.VpeValor) ?? 0m,
                TotalItens = p.Itens.Count,
                ItensEntregues = p.Itens.Count(i => i.PitEntregue),
                p.PedDtEntrega,
            })
            .ToListAsync(ct);

        return raw.Select(p =>
        {
            var totalLiquido = Round2(p.PedValorLiquido);
            var totalPago = Round2(p.TotalPago);
            var saldo = Round2(Math.Max(0m, totalLiquido - totalPago));

            var statusVenda = p.PedStatus == 9
                ? "CANCELADA"
                : (totalPago <= 0m
                    ? "PENDENTE"
                    : (saldo <= 0m ? "RECEBIDA" : "PARCIAL"));

            if (p.PedStatus == 9)
                saldo = 0m;

            var statusEntrega = p.ItensEntregues == 0
                ? "PENDENTE"
                : (p.ItensEntregues == p.TotalItens ? "ENTREGUE" : "PARCIAL");

            return new VendaListItemDto(
                p.PedId,
                p.PedNumero,
                p.Cliente,
                p.PedDataCadastro,
                Round2(p.PedValor),
                Round2(p.PedDesconto),
                totalLiquido,
                saldo,
                statusVenda,
                statusEntrega,
                p.PedDtEntrega
            );
        }).ToList();
    }

    private static DateOnly? TryParseDateOnly(string term)
    {
        // yyyy-MM-dd
        if (DateOnly.TryParseExact(term, "yyyy-MM-dd", out var iso))
            return iso;

        // dd/MM/yyyy ou dd-MM-yyyy
        if (DateOnly.TryParseExact(term, "dd/MM/yyyy", out var br))
            return br;
        if (DateOnly.TryParseExact(term, "dd-MM-yyyy", out var br2))
            return br2;

        return null;
    }

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

