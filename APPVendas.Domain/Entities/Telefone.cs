namespace APPVendas.Domain.Entities;

public class Telefone
{
    public int TelId { get; set; }
    public int PesId { get; set; }
    public int TelDdd { get; set; }
    public int TelNumero { get; set; }

    public Pessoa Pessoa { get; set; } = null!;
}

