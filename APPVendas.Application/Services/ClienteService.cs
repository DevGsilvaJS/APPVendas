using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Clientes;
using APPVendas.Domain.Entities;

namespace APPVendas.Application.Services;

public sealed class ClienteService : IClienteService
{
    private readonly IClienteReadRepository _readRepo;
    private readonly IGenericRepository<Pessoa> _pessoas;
    private readonly IGenericRepository<Cliente> _clientes;
    private readonly IUnitOfWork _uow;

    public ClienteService(
        IClienteReadRepository readRepo,
        IGenericRepository<Pessoa> pessoas,
        IGenericRepository<Cliente> clientes,
        IUnitOfWork uow)
    {
        _readRepo = readRepo;
        _pessoas = pessoas;
        _clientes = clientes;
        _uow = uow;
    }

    public async Task<IReadOnlyList<ClienteListItemDto>> BuscarAsync(string? nome, CancellationToken ct)
    {
        return await _readRepo.BuscarAsync(nome, take: 50, ct);
    }

    public async Task<ClienteCreatedDto> CriarAsync(CreateClienteRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Nome))
            throw new DomainRuleException("Nome do cliente é obrigatório.");

        var nome = request.Nome.Trim().ToUpperInvariant();

        await using var tx = await _uow.BeginTransactionAsync(ct);

        var existente = await _readRepo.BuscarPorNomeExatoAsync(nome, ct);
        if (existente is not null)
            throw new DomainRuleException("Cliente já cadastrado.");

        var celular = string.IsNullOrWhiteSpace(request.Celular) ? null : request.Celular.Trim();

        var pessoa = new Pessoa
        {
            PesNome = nome,
            PesCelular = celular,
            PesDataNascimento = request.DataNascimento,
        };
        await _pessoas.AdicionarAsync(pessoa, ct);
        await _uow.SaveChangesAsync(ct);

        var cliente = new Cliente
        {
            PesId = pessoa.PesId,
            CliDataCadastro = DateOnly.FromDateTime(DateTime.Today),
        };
        await _clientes.AdicionarAsync(cliente, ct);
        await _uow.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
        return new ClienteCreatedDto(cliente.CliId, nome, celular, request.DataNascimento);
    }
}

