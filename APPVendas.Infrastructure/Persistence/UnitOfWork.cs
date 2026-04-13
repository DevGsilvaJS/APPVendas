using APPVendas.Application.Abstractions.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace APPVendas.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppVendasDbContext _db;

    public UnitOfWork(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IAppTransaction> BeginTransactionAsync(CancellationToken ct)
    {
        var tx = await _db.Database.BeginTransactionAsync(ct);
        return new TxWrapper(tx);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    private sealed class TxWrapper : IAppTransaction
    {
        private readonly IDbContextTransaction _tx;
        private bool _committed;

        public TxWrapper(IDbContextTransaction tx)
        {
            _tx = tx;
        }

        public async Task CommitAsync(CancellationToken ct)
        {
            await _tx.CommitAsync(ct);
            _committed = true;
        }

        public async ValueTask DisposeAsync()
        {
            if (!_committed)
            {
                await _tx.RollbackAsync();
            }
            await _tx.DisposeAsync();
        }
    }
}

