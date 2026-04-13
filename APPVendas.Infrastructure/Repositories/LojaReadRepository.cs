using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Contracts.Lojas;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Repositories;

public sealed class LojaReadRepository : ILojaReadRepository
{
    private readonly AppVendasDbContext _db;

    public LojaReadRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LojaDto>> ListarAsync(CancellationToken ct)
    {
        return await _db.Lojas
            .AsNoTracking()
            .OrderByDescending(l => l.LojId)
            .Select(l => new LojaDto(l.LojId, l.LojCnpj, l.LojFantasia, l.LojRazaoSocial, l.LojCelular, l.LojEndereco))
            .ToListAsync(ct);
    }

    public async Task<LojaDto?> BuscarPorIdAsync(int id, CancellationToken ct)
    {
        if (id <= 0) return null;
        return await _db.Lojas
            .AsNoTracking()
            .Where(l => l.LojId == id)
            .Select(l => new LojaDto(l.LojId, l.LojCnpj, l.LojFantasia, l.LojRazaoSocial, l.LojCelular, l.LojEndereco))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<LojaDto?> BuscarPreferidaAsync(CancellationToken ct)
    {
        return await _db.Lojas
            .AsNoTracking()
            .OrderByDescending(l => l.LojId)
            .Select(l => new LojaDto(l.LojId, l.LojCnpj, l.LojFantasia, l.LojRazaoSocial, l.LojCelular, l.LojEndereco))
            .FirstOrDefaultAsync(ct);
    }

    public Task<bool> ExisteCnpjAsync(string cnpj, int? ignorarId, CancellationToken ct)
    {
        var query = _db.Lojas.AsNoTracking().Where(l => l.LojCnpj == cnpj);
        if (ignorarId is int id) query = query.Where(l => l.LojId != id);
        return query.AnyAsync(ct);
    }
}

