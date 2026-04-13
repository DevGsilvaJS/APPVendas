using APPVendas.Domain.Entities;

namespace APPVendas.Application.Abstractions.Repositories;

public interface IVendaPagamentoReadRepository
{
    Task<IReadOnlyList<VendaPedido>> ListarAtivosAsync(int pedidoId, CancellationToken ct);
}

