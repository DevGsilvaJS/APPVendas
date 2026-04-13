namespace APPVendas.Domain.Entities;

public class Pessoa
{
    public int PesId { get; set; }
    public string PesNome { get; set; } = string.Empty;

    public string? PesCelular { get; set; }

    public DateOnly? PesDataNascimento { get; set; }

    public ICollection<Telefone> Telefones { get; set; } = new List<Telefone>();
    public ICollection<Cliente> Clientes { get; set; } = new List<Cliente>();
    public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
    public ICollection<Receita> Receitas { get; set; } = new List<Receita>();
}

