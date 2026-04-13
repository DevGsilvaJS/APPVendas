namespace APPVendas.Domain.Entities;

public class Dioptria
{
    public int DioId { get; set; }
    public int RecId { get; set; }

    public string RecOlho { get; set; } = string.Empty;
    public decimal RecEsf { get; set; }
    public decimal RecCil { get; set; }
    public int RecEixo { get; set; }
    public int? RecAltura { get; set; }
    public decimal RecDnp { get; set; }

    public Receita Receita { get; set; } = null!;
}

