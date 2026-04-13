namespace APPVendas.Application.Contracts.Caixa;

public sealed record FechamentoCaixaVendaDto(
    int PedidoId,
    int Os,
    string Cliente,
    decimal Dinheiro,
    decimal Cartao,
    decimal Pix,
    decimal Total,
    bool Cancelada
);

public sealed record FechamentoCaixaResponse(
    DateOnly Data,
    List<FechamentoCaixaVendaDto> Vendas
);

