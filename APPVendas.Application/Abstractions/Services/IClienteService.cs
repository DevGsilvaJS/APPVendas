using APPVendas.Application.Contracts.Clientes;

namespace APPVendas.Application.Abstractions.Services;

public interface IClienteService
{
    Task<IReadOnlyList<ClienteListItemDto>> BuscarAsync(string? nome, CancellationToken ct);
    Task<ClienteCreatedDto> CriarAsync(CreateClienteRequest request, CancellationToken ct);
}

