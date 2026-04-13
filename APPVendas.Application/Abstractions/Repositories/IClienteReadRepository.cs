using APPVendas.Application.Contracts.Clientes;

namespace APPVendas.Application.Abstractions.Repositories;

public interface IClienteReadRepository
{
    Task<IReadOnlyList<ClienteListItemDto>> BuscarAsync(string? nome, int take, CancellationToken ct);

    Task<ClienteCreatedDto?> BuscarPorNomeExatoAsync(string nome, CancellationToken ct);
}

