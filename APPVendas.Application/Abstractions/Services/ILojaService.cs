using APPVendas.Application.Contracts.Lojas;

namespace APPVendas.Application.Abstractions.Services;

public interface ILojaService
{
    Task<IReadOnlyList<LojaDto>> ListarAsync(CancellationToken ct);
    Task<LojaDto?> BuscarPorIdAsync(int id, CancellationToken ct);
    Task<LojaDto> CriarAsync(CreateLojaRequest request, CancellationToken ct);
    Task<LojaDto> AtualizarAsync(int id, UpdateLojaRequest request, CancellationToken ct);
    Task RemoverAsync(int id, CancellationToken ct);

    /// <summary>Usada para impressão: retorna a loja mais recente cadastrada.</summary>
    Task<LojaDto?> BuscarLojaPreferidaAsync(CancellationToken ct);
}

