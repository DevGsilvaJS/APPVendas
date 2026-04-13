namespace APPVendas.Domain.Entities;

public class MeioPagamento
{
    public int MpgId { get; set; }
    public string MpgDescricao { get; set; } = string.Empty;
    public int MpgStatus { get; set; }

    public ICollection<FormaPagamento> FormasPagamento { get; set; } = new List<FormaPagamento>();
}

