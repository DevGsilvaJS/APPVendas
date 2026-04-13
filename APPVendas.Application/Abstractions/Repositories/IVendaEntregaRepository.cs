using APPVendas.Domain.Entities;

namespace APPVendas.Application.Abstractions.Repositories;

public interface IVendaEntregaRepository
{
    Task<IReadOnlyList<PedidoItem>> ListarItensAsync(int pedidoId, CancellationToken ct);
}

