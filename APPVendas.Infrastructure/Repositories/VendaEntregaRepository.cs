using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Domain.Entities;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Repositories;

public sealed class VendaEntregaRepository : IVendaEntregaRepository
{
    private readonly AppVendasDbContext _db;

    public VendaEntregaRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PedidoItem>> ListarItensAsync(int pedidoId, CancellationToken ct)
    {
        return await _db.PedidoItens
            .AsNoTracking()
            .Where(i => i.PedId == pedidoId)
            .OrderBy(i => i.PitId)
            .ToListAsync(ct);
    }
}

