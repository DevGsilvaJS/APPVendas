using APPVendas.Application.Contracts.Vendas;

namespace APPVendas.Application.Abstractions.Services;

public interface IVendaService
{
    Task<CreateVendaResponse> CriarAsync(CreateVendaRequest request, CancellationToken ct);
    Task<CreateVendaResponse> AtualizarAsync(int pedidoId, CreateVendaRequest request, CancellationToken ct);
    Task<IReadOnlyList<VendaListItemDto>> BuscarAsync(string? campo, string? q, CancellationToken ct);
    Task<VendaDetalheDto> BuscarPorIdAsync(int pedidoId, CancellationToken ct);
    Task CancelarAsync(int pedidoId, CancellationToken ct);
    Task EntregarAsync(int pedidoId, CancellationToken ct);
    Task<VendaEntregaDto> BuscarEntregaAsync(int vendaId, CancellationToken ct);
    Task<VendaEntregaDto> AtualizarEntregaAsync(int vendaId, AtualizarEntregaRequest request, CancellationToken ct);
    Task<VendaEntregaDto> RemoverEntregaAsync(int vendaId, CancellationToken ct);
}

