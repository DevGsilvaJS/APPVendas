namespace APPVendas.Application.Contracts.Vendas;

public sealed record VendaEntregaItemDto(
    int Id,
    string Descricao,
    int Quantidade,
    bool Entregue
);

public sealed record VendaEntregaDto(
    int VendaId,
    int StatusEntrega, // 0=Pendente, 1=Parcial, 2=Entregue
    string? DataEntrega, // yyyy-MM-dd (null se não entregue)
    IReadOnlyList<VendaEntregaItemDto> Itens
);

public sealed record AtualizarEntregaRequest(
    IReadOnlyList<int> ItensEntregues,
    DateTime? DataEntrega = null);

