using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Contracts.Pagamentos;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Repositories;

public sealed class PagamentoReadRepository : IPagamentoReadRepository
{
    private readonly AppVendasDbContext _db;

    public PagamentoReadRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MeioPagamentoDto>> ListarMeiosComFormasAsync(bool somenteAtivos, CancellationToken ct)
    {
        var query = _db.MeiosPagamento
            .AsNoTracking()
            .Include(m => m.FormasPagamento)
            .AsQueryable();

        if (somenteAtivos)
        {
            query = query.Where(m => m.MpgStatus == 1);
        }

        var list = await query
            .OrderBy(m => m.MpgDescricao)
            .Select(m => new MeioPagamentoDto(
                m.MpgId,
                m.MpgDescricao,
                m.MpgStatus,
                m.FormasPagamento
                    .Where(f => !somenteAtivos || f.FpgStatus == 1)
                    .OrderBy(f => f.FpgDescricao)
                    .ThenBy(f => f.FpgNumeroParcela)
                    .Select(f => new FormaPagamentoDto(f.FpgId, f.MpgId, f.FpgDescricao, f.FpgNumeroParcela, f.FpgStatus))
                    .ToList()
            ))
            .ToListAsync(ct);

        return list;
    }

    public Task<bool> ExisteMeioAsync(int meioPagamentoId, CancellationToken ct)
    {
        return _db.MeiosPagamento.AsNoTracking().AnyAsync(m => m.MpgId == meioPagamentoId, ct);
    }

    public async Task<FormaPagamentoDto?> BuscarFormaPorChaveAsync(int meioPagamentoId, string descricao, int numeroParcela, CancellationToken ct)
    {
        var desc = (descricao ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(desc)) return null;
        var descLower = desc.ToLower();

        return await _db.FormasPagamento
            .AsNoTracking()
            .Where(f => f.MpgId == meioPagamentoId && f.FpgNumeroParcela == numeroParcela && f.FpgDescricao.ToLower() == descLower)
            .Select(f => new FormaPagamentoDto(f.FpgId, f.MpgId, f.FpgDescricao, f.FpgNumeroParcela, f.FpgStatus))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<FormaPagamentoDto>> ListarFormasPorIdsAsync(IReadOnlyCollection<int> formaPagamentoIds, CancellationToken ct)
    {
        if (formaPagamentoIds is null || formaPagamentoIds.Count == 0)
            return Array.Empty<FormaPagamentoDto>();

        return await _db.FormasPagamento
            .AsNoTracking()
            .Where(f => formaPagamentoIds.Contains(f.FpgId))
            .Select(f => new FormaPagamentoDto(f.FpgId, f.MpgId, f.FpgDescricao, f.FpgNumeroParcela, f.FpgStatus))
            .ToListAsync(ct);
    }
}

