// Mantido por compatibilidade — a interface oficial fica em APPVendas.Application.
// Este arquivo pode ser removido futuramente.
namespace APPVendas.Infrastructure.Repositories;

internal interface ILegacyGenericRepository<TEntity> where TEntity : class
{
    Task<TEntity> AdicionarAsync(TEntity entity, CancellationToken cancellationToken = default);
    Task AtualizarAsync(TEntity entity, CancellationToken cancellationToken = default);
    Task ExcluirAsync(object id, CancellationToken cancellationToken = default);
    Task<TEntity?> BuscarPorIdAsync(object id, CancellationToken cancellationToken = default);
}

