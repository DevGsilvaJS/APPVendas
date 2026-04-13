namespace APPVendas.Application.Contracts.Vendas;

public sealed record VendaListItemDto(
    int Id,
    int PedNumero,
    string Cliente,
    DateOnly Data,
    decimal Valor,
    decimal Desconto,
    decimal TotalLiquido,
    decimal Saldo,
    string StatusVenda, // PENDENTE|PARCIAL|RECEBIDA
    string StatusEntrega, // PENDENTE|PARCIAL|ENTREGUE
    DateOnly? DataEntrega
);

