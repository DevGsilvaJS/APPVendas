namespace APPVendas.Domain.Entities;

public class VendaPedido
{
    public int VpeId { get; set; }
    public int PedId { get; set; }
    public int? FpgId { get; set; }

    public string VpeStatus { get; set; } = string.Empty;
    public DateTime VpeDataCadastro { get; set; }
    public decimal VpeValor { get; set; }

    public Pedido Pedido { get; set; } = null!;
    public FormaPagamento? FormaPagamento { get; set; }
}

