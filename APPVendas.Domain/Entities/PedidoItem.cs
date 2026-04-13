namespace APPVendas.Domain.Entities;

public class PedidoItem
{
    public int PitId { get; set; }
    public int PedId { get; set; }

    public string PitDescricao { get; set; } = string.Empty;
    public int PitQtd { get; set; }
    public decimal PitValorUnitario { get; set; }
    public decimal PitValorTotal { get; set; }
    public bool PitEntregue { get; set; }

    public Pedido Pedido { get; set; } = null!;
}

