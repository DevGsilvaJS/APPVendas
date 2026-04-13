namespace APPVendas.Domain.Entities;

public sealed class CaixaMovimentacao
{
    public int CxmId { get; set; }
    public DateOnly CxmData { get; set; }
    public string CxmTipo { get; set; } = string.Empty; // E=Entrada, S=Saída
    public decimal CxmValor { get; set; }
    public int? PedId { get; set; }
    public int? MpgId { get; set; }
    public string? CxmObservacao { get; set; }
    public DateTime CxmDataCadastro { get; set; }

    public Pedido? Pedido { get; set; }
    public MeioPagamento? MeioPagamento { get; set; }
}

