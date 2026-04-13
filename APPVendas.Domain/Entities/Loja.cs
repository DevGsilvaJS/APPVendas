namespace APPVendas.Domain.Entities;

public class Loja
{
    public int LojId { get; set; }

    public string LojCnpj { get; set; } = string.Empty;
    public string LojFantasia { get; set; } = string.Empty;
    public string LojRazaoSocial { get; set; } = string.Empty;
    public string LojCelular { get; set; } = string.Empty;
    public string LojEndereco { get; set; } = string.Empty;

    public DateTime LojDataCadastro { get; set; }
}

