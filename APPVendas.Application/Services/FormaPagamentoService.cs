using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Pagamentos;
using APPVendas.Domain.Entities;

namespace APPVendas.Application.Services;

public sealed class FormaPagamentoService : IFormaPagamentoService
{
    private readonly IPagamentoReadRepository _readRepo;
    private readonly IGenericRepository<FormaPagamento> _formas;
    private readonly IUnitOfWork _uow;

    public FormaPagamentoService(
        IPagamentoReadRepository readRepo,
        IGenericRepository<FormaPagamento> formas,
        IUnitOfWork uow)
    {
        _readRepo = readRepo;
        _formas = formas;
        _uow = uow;
    }

    public Task<IReadOnlyList<MeioPagamentoDto>> ListarMeiosComFormasAsync(bool somenteAtivos, CancellationToken ct)
        => _readRepo.ListarMeiosComFormasAsync(somenteAtivos, ct);

    public async Task<IReadOnlyList<FormaPagamentoDto>> CriarAsync(CreateFormaPagamentoRequest request, CancellationToken ct)
    {
        var meioId = request.MeioPagamentoId;
        if (meioId <= 0)
            throw new DomainRuleException("Meio de pagamento é obrigatório.");

        var desc = (request.Descricao ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(desc))
            throw new DomainRuleException("Descrição é obrigatória.");

        var qtdParcelas = request.NumeroParcela;
        if (qtdParcelas <= 0) qtdParcelas = 1;
        if (qtdParcelas > 60) qtdParcelas = 60;

        var status = request.Status;
        if (status != 0 && status != 1) status = 1;

        if (!await _readRepo.ExisteMeioAsync(meioId, ct))
            throw new DomainRuleException("Meio de pagamento não encontrado.");

        // Se vier "12", cria 12 registros (1x..12x).
        var parcelas = Enumerable.Range(1, qtdParcelas).ToArray();
        foreach (var p in parcelas)
        {
            var existente = await _readRepo.BuscarFormaPorChaveAsync(meioId, desc, p, ct);
            if (existente is not null)
                throw new DomainRuleException($"Forma de pagamento já cadastrada ({p}x).");
        }

        await using var tx = await _uow.BeginTransactionAsync(ct);

        var entities = parcelas.Select(p => new FormaPagamento
        {
            MpgId = meioId,
            FpgDescricao = desc,
            FpgNumeroParcela = p,
            FpgStatus = status,
        }).ToList();

        await _formas.AdicionarRangeAsync(entities, ct);
        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return entities
            .OrderBy(e => e.FpgNumeroParcela)
            .Select(e => new FormaPagamentoDto(e.FpgId, e.MpgId, e.FpgDescricao, e.FpgNumeroParcela, e.FpgStatus))
            .ToList();
    }

    public async Task<FormaPagamentoDto> AtualizarAsync(int id, UpdateFormaPagamentoRequest request, CancellationToken ct)
    {
        if (id <= 0) throw new DomainRuleException("Forma de pagamento inválida.");

        var entity = await _formas.BuscarPorIdAsync(id, ct);
        if (entity is null) throw new DomainRuleException("Forma de pagamento não encontrada.");

        var desc = (request.Descricao ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(desc))
            throw new DomainRuleException("Descrição é obrigatória.");

        var parcela = request.NumeroParcela;
        if (parcela <= 0) parcela = 1;

        var status = request.Status;
        if (status != 0 && status != 1) status = 1;

        var existente = await _readRepo.BuscarFormaPorChaveAsync(entity.MpgId, desc, parcela, ct);
        if (existente is not null && existente.Id != id)
            throw new DomainRuleException("Forma de pagamento já cadastrada.");

        await using var tx = await _uow.BeginTransactionAsync(ct);

        entity.FpgDescricao = desc;
        entity.FpgNumeroParcela = parcela;
        entity.FpgStatus = status;

        _formas.Atualizar(entity);
        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new FormaPagamentoDto(entity.FpgId, entity.MpgId, entity.FpgDescricao, entity.FpgNumeroParcela, entity.FpgStatus);
    }
}

