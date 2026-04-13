namespace APPVendas.Domain.Entities;

public class Pedido
{
    public int PedId { get; set; }
    public int PesId { get; set; }

    public int PedNumero { get; set; }
    public int PedStatus { get; set; }
    public DateOnly PedDataCadastro { get; set; }

    public decimal PedValor { get; set; }
    public decimal PedDesconto { get; set; }
    public decimal PedValorLiquido { get; set; }

    public string? PedObservacao { get; set; }
    public DateOnly? PedDtEntrega { get; set; }

    public Pessoa Pessoa { get; set; } = null!;

    public ICollection<PedidoItem> Itens { get; set; } = new List<PedidoItem>();
    public ICollection<Receita> Receitas { get; set; } = new List<Receita>();
    public ICollection<VendaPedido> Vendas { get; set; } = new List<VendaPedido>();
}

