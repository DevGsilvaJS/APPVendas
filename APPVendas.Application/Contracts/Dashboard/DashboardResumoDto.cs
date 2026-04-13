namespace APPVendas.Application.Contracts.Dashboard;



/// <summary>
/// Indicadores do dashboard para um intervalo de datas (caixa + vendas).
/// </summary>
public sealed record DashboardResumoDto(
    DateOnly DataInicio,
    DateOnly DataFim,
    decimal TotalDinheiro,
    decimal TotalCartao,
    decimal TotalPix,
    decimal TotalGeralCaixa,
    int QuantidadeVendas,
    decimal Faturamento,
    decimal Desconto,
    decimal SaldoAReceber,
    decimal TicketMedio
);
