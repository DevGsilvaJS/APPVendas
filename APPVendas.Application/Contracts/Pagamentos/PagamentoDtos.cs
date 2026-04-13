namespace APPVendas.Application.Contracts.Pagamentos;

public sealed record FormaPagamentoDto(
    int Id,
    int MeioPagamentoId,
    string Descricao,
    int NumeroParcela,
    int Status
);

public sealed record MeioPagamentoDto(
    int Id,
    string Descricao,
    int Status,
    IReadOnlyList<FormaPagamentoDto> Formas
);

public sealed record CreateFormaPagamentoRequest(
    int MeioPagamentoId,
    string Descricao,
    int NumeroParcela,
    int Status
);

public sealed record UpdateFormaPagamentoRequest(
    string Descricao,
    int NumeroParcela,
    int Status
);

