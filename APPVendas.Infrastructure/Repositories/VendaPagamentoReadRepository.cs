using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Domain.Entities;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Repositories;

public sealed class VendaPagamentoReadRepository : IVendaPagamentoReadRepository
{
    private readonly AppVendasDbContext _db;

    public VendaPagamentoReadRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<VendaPedido>> ListarAtivosAsync(int pedidoId, CancellationToken ct)
    {
        if (pedidoId <= 0) return Array.Empty<VendaPedido>();

        return await _db.VendasPedido
            .AsNoTracking()
            .Where(v => v.PedId == pedidoId && v.VpeStatus == "A")
            .ToListAsync(ct);
    }
}

