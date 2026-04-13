using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Contracts.Clientes;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Repositories;

public sealed class ClienteReadRepository : IClienteReadRepository
{
    private readonly AppVendasDbContext _db;

    public ClienteReadRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ClienteListItemDto>> BuscarAsync(string? nome, int take, CancellationToken ct)
    {
        var query = _db.Clientes
            .AsNoTracking()
            .Include(c => c.Pessoa)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(nome) && nome.Trim() != "%")
        {
            var n = nome.Trim().ToLower();
            query = query.Where(c => c.Pessoa.PesNome.ToLower().Contains(n));
        }

        return await query
            .OrderBy(c => c.Pessoa.PesNome)
            .Take(take)
            .Select(c => new ClienteListItemDto(c.CliId, c.Pessoa.PesNome, c.Pessoa.PesCelular, c.Pessoa.PesDataNascimento))
            .ToListAsync(ct);
    }

    public async Task<ClienteCreatedDto?> BuscarPorNomeExatoAsync(string nome, CancellationToken ct)
    {
        var n = (nome ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(n)) return null;

        return await _db.Clientes
            .AsNoTracking()
            .Include(c => c.Pessoa)
            .Where(c => c.Pessoa.PesNome == n)
            .Select(c => new ClienteCreatedDto(c.CliId, c.Pessoa.PesNome, c.Pessoa.PesCelular, c.Pessoa.PesDataNascimento))
            .FirstOrDefaultAsync(ct);
    }
}

