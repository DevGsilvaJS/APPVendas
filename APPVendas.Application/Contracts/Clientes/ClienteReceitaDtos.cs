namespace APPVendas.Application.Contracts.Clientes;

public sealed record ClienteReceitaListItemDto(
    int Id,
    DateOnly Data,
    int? Os
);

