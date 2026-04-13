using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Domain.Entities;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace APPVendas.Infrastructure.Repositories;

public sealed class VendaAtualizacaoRepository : IVendaAtualizacaoRepository
{
    private readonly AppVendasDbContext _db;

    public VendaAtualizacaoRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PedidoItem>> ListarItensRastreadosDoPedidoAsync(int pedidoId, CancellationToken ct)
    {
        return await _db.PedidoItens
            .Where(i => i.PedId == pedidoId)
            .OrderBy(i => i.PitId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<VendaPedido>> ListarPagamentosAtivosRastreadosAsync(int pedidoId, CancellationToken ct)
    {
        if (pedidoId <= 0) return Array.Empty<VendaPedido>();

        return await _db.VendasPedido
            .Where(v => v.PedId == pedidoId && v.VpeStatus == "A")
            .ToListAsync(ct);
    }

    public async Task RemoverEntradasCaixaDaVendaAsync(int pedidoId, CancellationToken ct)
    {
        var rows = await _db.CaixaMovimentacoes
            .Where(c => c.PedId == pedidoId && c.CxmTipo == "E")
            .ToListAsync(ct);

        if (rows.Count > 0)
            _db.CaixaMovimentacoes.RemoveRange(rows);
    }
}
