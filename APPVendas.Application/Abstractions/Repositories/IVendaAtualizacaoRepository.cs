using APPVendas.Domain.Entities;

namespace APPVendas.Application.Abstractions.Repositories;

/// <summary>
/// Operações de persistência para atualização de venda (evita referência a EF no serviço de aplicação).
/// </summary>
public interface IVendaAtualizacaoRepository
{
    Task<IReadOnlyList<PedidoItem>> ListarItensRastreadosDoPedidoAsync(int pedidoId, CancellationToken ct);

    Task<IReadOnlyList<VendaPedido>> ListarPagamentosAtivosRastreadosAsync(int pedidoId, CancellationToken ct);

    Task RemoverEntradasCaixaDaVendaAsync(int pedidoId, CancellationToken ct);
}
