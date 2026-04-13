namespace APPVendas.Application.Contracts.Clientes;

public sealed record ClienteListItemDto(int Id, string Nome, string? Celular, DateOnly? DataNascimento);

public sealed record CreateClienteRequest(string Nome, string? Celular = null, DateOnly? DataNascimento = null);

public sealed record ClienteCreatedDto(int Id, string Nome, string? Celular, DateOnly? DataNascimento);

