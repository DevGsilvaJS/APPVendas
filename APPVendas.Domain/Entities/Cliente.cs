namespace APPVendas.Domain.Entities;

public class Cliente
{
    public int CliId { get; set; }
    public int PesId { get; set; }
    public DateOnly CliDataCadastro { get; set; }

    public Pessoa Pessoa { get; set; } = null!;
}

