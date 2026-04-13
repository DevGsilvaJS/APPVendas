namespace APPVendas.Application.Abstractions.Repositories;

public interface IGenericRepository<TEntity> where TEntity : class
{
    IQueryable<TEntity> Query();

    Task<TEntity?> BuscarPorIdAsync(object id, CancellationToken cancellationToken = default);

    Task AdicionarAsync(TEntity entity, CancellationToken cancellationToken = default);
    Task AdicionarRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);

    void Atualizar(TEntity entity);
    void Remover(TEntity entity);
}

