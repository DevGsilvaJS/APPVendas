using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using APPVendas.Application.Abstractions.Repositories;

namespace APPVendas.Infrastructure.Repositories;

public class GenericRepository<TEntity> : IGenericRepository<TEntity>
    where TEntity : class
{
    private readonly AppVendasDbContext _context;
    private readonly DbSet<TEntity> _dbSet;

    public GenericRepository(AppVendasDbContext context)
    {
        _context = context;
        _dbSet = _context.Set<TEntity>();
    }

    public IQueryable<TEntity> Query()
    {
        return _dbSet.AsQueryable();
    }

    public Task AdicionarAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        return _dbSet.AddAsync(entity, cancellationToken).AsTask();
    }

    public Task AdicionarRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        _dbSet.AddRange(entities);
        return Task.CompletedTask;
    }

    public async Task<TEntity?> BuscarPorIdAsync(object id, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FindAsync([id], cancellationToken);
    }

    public void Atualizar(TEntity entity)
    {
        _dbSet.Update(entity);
    }

    public void Remover(TEntity entity)
    {
        _dbSet.Remove(entity);
    }
}

