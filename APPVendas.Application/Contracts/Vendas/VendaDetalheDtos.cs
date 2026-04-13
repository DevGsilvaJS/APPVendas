namespace APPVendas.Application.Contracts.Vendas;

public sealed record VendaDetalheDto(
    int Id,
    int PedNumero,
    int ClienteId,
    string Cliente,
    string? ClienteCelular,
    DateOnly? ClienteDataNascimento,
    DateOnly Data,
    DateOnly? PrevisaoEntrega,
    decimal Valor,
    decimal Desconto,
    decimal TotalLiquido,
    List<VendaDetalheItemDto> Itens,
    List<VendaDetalhePagamentoDto> Pagamentos,
    ReceitaRequest? Receita
);

public sealed record VendaDetalheItemDto(
    int Id,
    string Descricao,
    int Quantidade,
    decimal ValorUnitario,
    decimal ValorTotal,
    bool Entregue
);

public sealed record VendaDetalhePagamentoDto(
    int Id,
    int MeioPagamentoId,
    string MeioPagamento,
    int FormaPagamentoId,
    string FormaPagamento,
    int NumeroParcela,
    decimal Valor,
    DateTime DataInsercao
);

