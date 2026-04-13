using APPVendas.Application.Contracts.Vendas;

namespace APPVendas.Application.Abstractions.Repositories;

public interface IVendaReadRepository
{
    Task<IReadOnlyList<VendaListItemDto>> BuscarAsync(string? campo, string? q, int take, CancellationToken ct);
}

