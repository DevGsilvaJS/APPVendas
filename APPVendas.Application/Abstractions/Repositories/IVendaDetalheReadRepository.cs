using APPVendas.Application.Contracts.Vendas;

namespace APPVendas.Application.Abstractions.Repositories;

public interface IVendaDetalheReadRepository
{
    Task<VendaDetalheDto?> BuscarPorIdAsync(int pedidoId, CancellationToken ct);
}

