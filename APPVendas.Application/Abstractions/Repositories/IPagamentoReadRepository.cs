using APPVendas.Application.Contracts.Pagamentos;

namespace APPVendas.Application.Abstractions.Repositories;

public interface IPagamentoReadRepository
{
    Task<IReadOnlyList<MeioPagamentoDto>> ListarMeiosComFormasAsync(bool somenteAtivos, CancellationToken ct);
    Task<bool> ExisteMeioAsync(int meioPagamentoId, CancellationToken ct);
    Task<FormaPagamentoDto?> BuscarFormaPorChaveAsync(int meioPagamentoId, string descricao, int numeroParcela, CancellationToken ct);
    Task<IReadOnlyList<FormaPagamentoDto>> ListarFormasPorIdsAsync(IReadOnlyCollection<int> formaPagamentoIds, CancellationToken ct);
}

