namespace APPVendas.Application.Contracts.Vendas;

public sealed record CreateVendaItemRequest(string Descricao, int Quantidade, decimal ValorUnitario, int? PitId = null);

public sealed record CreateVendaPagamentoRequest(
    int MeioPagamentoId,
    int FormaPagamentoId,
    decimal Valor,
    DateTime? DataLancamento = null);

public sealed record CreateVendaRequest(
    int ClienteId,
    int PedNumero,
    DateTime? Data,
    DateTime? PrevisaoEntrega,
    decimal? Desconto,
    List<CreateVendaItemRequest> Itens,
    List<CreateVendaPagamentoRequest>? Pagamentos,
    ReceitaRequest? Receita,
    string? Observacao
);

public sealed record CreateVendaResponse(int Id, int PedNumero, decimal TotalBruto, decimal Desconto, decimal TotalLiquido);

public sealed record ReceitaRequest(
    ReceitaOlhoRequest Longe,
    ReceitaOlhoRequest Perto,
    string? Observacoes,
    ReceitaArmacaoRequest? Armacao
);

public sealed record ReceitaArmacaoRequest(
    string? Modelo,
    string? Cor,
    string? Medidas,
    decimal? Ponte,
    decimal? Horizontal,
    decimal? Vertical,
    decimal? DiagonalMaior
);

public sealed record ReceitaOlhoRequest(ReceitaCamposRequest Od, ReceitaCamposRequest Oe);

public sealed record ReceitaCamposRequest(
    decimal? Esferico,
    decimal? Cilindrico,
    int? Eixo,
    decimal? Dnp,
    decimal? Adicao,
    decimal? Altura,
    decimal? Dp
);

