using APPVendas.Application.Contracts.Lojas;

namespace APPVendas.Application.Abstractions.Repositories;

public interface ILojaReadRepository
{
    Task<IReadOnlyList<LojaDto>> ListarAsync(CancellationToken ct);
    Task<LojaDto?> BuscarPorIdAsync(int id, CancellationToken ct);
    Task<LojaDto?> BuscarPreferidaAsync(CancellationToken ct);
    Task<bool> ExisteCnpjAsync(string cnpj, int? ignorarId, CancellationToken ct);
}

