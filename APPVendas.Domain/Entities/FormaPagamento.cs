namespace APPVendas.Domain.Entities;

public class FormaPagamento
{
    public int FpgId { get; set; }
    public int MpgId { get; set; }

    public string FpgDescricao { get; set; } = string.Empty;
    public int FpgNumeroParcela { get; set; }
    public int FpgStatus { get; set; }

    public MeioPagamento MeioPagamento { get; set; } = null!;

    public ICollection<VendaPedido> Vendas { get; set; } = new List<VendaPedido>();
}

