namespace APPVendas.Domain.Entities;

public class Receita
{
    public int RecId { get; set; }
    public int PesId { get; set; }
    public int? PedId { get; set; }
    public DateOnly RecData { get; set; }
    public DateTime RecDataCadastro { get; set; }
    public string? RecJson { get; set; }

    public Pessoa Pessoa { get; set; } = null!;
    public Pedido? Pedido { get; set; }

    public ICollection<Dioptria> Dioptrias { get; set; } = new List<Dioptria>();
}

