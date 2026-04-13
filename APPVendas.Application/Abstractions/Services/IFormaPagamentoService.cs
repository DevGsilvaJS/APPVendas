using APPVendas.Application.Contracts.Pagamentos;

namespace APPVendas.Application.Abstractions.Services;

public interface IFormaPagamentoService
{
    Task<IReadOnlyList<MeioPagamentoDto>> ListarMeiosComFormasAsync(bool somenteAtivos, CancellationToken ct);
    Task<IReadOnlyList<FormaPagamentoDto>> CriarAsync(CreateFormaPagamentoRequest request, CancellationToken ct);
    Task<FormaPagamentoDto> AtualizarAsync(int id, UpdateFormaPagamentoRequest request, CancellationToken ct);
}

