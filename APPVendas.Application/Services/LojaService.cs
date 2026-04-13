using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Lojas;
using APPVendas.Domain.Entities;

namespace APPVendas.Application.Services;

public sealed class LojaService : ILojaService
{
    private readonly IGenericRepository<Loja> _lojas;
    private readonly ILojaReadRepository _readRepo;
    private readonly IUnitOfWork _uow;

    public LojaService(IGenericRepository<Loja> lojas, ILojaReadRepository readRepo, IUnitOfWork uow)
    {
        _lojas = lojas;
        _readRepo = readRepo;
        _uow = uow;
    }

    public async Task<IReadOnlyList<LojaDto>> ListarAsync(CancellationToken ct)
    {
        return await _readRepo.ListarAsync(ct);
    }

    public async Task<LojaDto?> BuscarPorIdAsync(int id, CancellationToken ct)
    {
        return await _readRepo.BuscarPorIdAsync(id, ct);
    }

    public async Task<LojaDto> CriarAsync(CreateLojaRequest request, CancellationToken ct)
    {
        var (cnpj, fantasia, razao, cel, end) = Normalize(request.Cnpj, request.Fantasia, request.RazaoSocial, request.Celular, request.Endereco);
        if (cnpj.Length != 14) throw new DomainRuleException("CNPJ deve ter 14 dígitos (apenas números).");
        if (string.IsNullOrWhiteSpace(fantasia)) throw new DomainRuleException("Fantasia é obrigatória.");
        if (string.IsNullOrWhiteSpace(razao)) throw new DomainRuleException("Razão social é obrigatória.");

        var exists = await _readRepo.ExisteCnpjAsync(cnpj, ignorarId: null, ct);
        if (exists) throw new DomainRuleException("Já existe uma loja cadastrada com este CNPJ.");

        await using var tx = await _uow.BeginTransactionAsync(ct);

        var entity = new Loja
        {
            LojCnpj = cnpj,
            LojFantasia = fantasia,
            LojRazaoSocial = razao,
            LojCelular = cel,
            LojEndereco = end,
            LojDataCadastro = DateTime.UtcNow
        };

        await _lojas.AdicionarAsync(entity, ct);
        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new LojaDto(entity.LojId, entity.LojCnpj, entity.LojFantasia, entity.LojRazaoSocial, entity.LojCelular, entity.LojEndereco);
    }

    public async Task<LojaDto> AtualizarAsync(int id, UpdateLojaRequest request, CancellationToken ct)
    {
        if (id <= 0) throw new DomainRuleException("Loja inválida.");

        var entity = await _lojas.BuscarPorIdAsync(id, ct);
        if (entity is null) throw new DomainRuleException("Loja não encontrada.");

        var (cnpj, fantasia, razao, cel, end) = Normalize(request.Cnpj, request.Fantasia, request.RazaoSocial, request.Celular, request.Endereco);
        if (cnpj.Length != 14) throw new DomainRuleException("CNPJ deve ter 14 dígitos (apenas números).");
        if (string.IsNullOrWhiteSpace(fantasia)) throw new DomainRuleException("Fantasia é obrigatória.");
        if (string.IsNullOrWhiteSpace(razao)) throw new DomainRuleException("Razão social é obrigatória.");

        var exists = await _readRepo.ExisteCnpjAsync(cnpj, ignorarId: id, ct);
        if (exists) throw new DomainRuleException("Já existe outra loja cadastrada com este CNPJ.");

        await using var tx = await _uow.BeginTransactionAsync(ct);

        entity.LojCnpj = cnpj;
        entity.LojFantasia = fantasia;
        entity.LojRazaoSocial = razao;
        entity.LojCelular = cel;
        entity.LojEndereco = end;
        _lojas.Atualizar(entity);

        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new LojaDto(entity.LojId, entity.LojCnpj, entity.LojFantasia, entity.LojRazaoSocial, entity.LojCelular, entity.LojEndereco);
    }

    public async Task RemoverAsync(int id, CancellationToken ct)
    {
        if (id <= 0) throw new DomainRuleException("Loja inválida.");

        var entity = await _lojas.BuscarPorIdAsync(id, ct);
        if (entity is null) return;

        await using var tx = await _uow.BeginTransactionAsync(ct);
        _lojas.Remover(entity);
        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<LojaDto?> BuscarLojaPreferidaAsync(CancellationToken ct)
    {
        return await _readRepo.BuscarPreferidaAsync(ct);
    }

    private static (string cnpj, string fantasia, string razao, string cel, string end) Normalize(
        string cnpj, string fantasia, string razao, string celular, string endereco)
    {
        var digits = new string((cnpj ?? string.Empty).Where(char.IsDigit).ToArray());
        return (
            digits,
            (fantasia ?? string.Empty).Trim(),
            (razao ?? string.Empty).Trim(),
            (celular ?? string.Empty).Trim(),
            (endereco ?? string.Empty).Trim()
        );
    }
}

