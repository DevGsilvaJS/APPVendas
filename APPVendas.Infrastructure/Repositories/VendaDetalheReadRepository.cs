using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Contracts.Vendas;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace APPVendas.Infrastructure.Repositories;

public sealed class VendaDetalheReadRepository : IVendaDetalheReadRepository
{
    private readonly AppVendasDbContext _db;

    public VendaDetalheReadRepository(AppVendasDbContext db)
    {
        _db = db;
    }

    public async Task<VendaDetalheDto?> BuscarPorIdAsync(int pedidoId, CancellationToken ct)
    {
        if (pedidoId <= 0) return null;

        var pedido = await _db.Pedidos
            .AsNoTracking()
            .Include(p => p.Pessoa)
            .Include(p => p.Itens)
            .Include(p => p.Vendas)
                .ThenInclude(v => v.FormaPagamento!)
                    .ThenInclude(f => f.MeioPagamento)
            .Include(p => p.Receitas)
            .FirstOrDefaultAsync(p => p.PedId == pedidoId, ct);

        if (pedido is null) return null;

        var clienteId = await _db.Clientes
            .AsNoTracking()
            .Where(c => c.PesId == pedido.PesId)
            .Select(c => (int?)c.CliId)
            .FirstOrDefaultAsync(ct) ?? 0;

        var itens = (pedido.Itens ?? Array.Empty<APPVendas.Domain.Entities.PedidoItem>())
            .OrderByDescending(i => i.PitId)
            .Select(i => new VendaDetalheItemDto(
                i.PitId,
                i.PitDescricao,
                i.PitQtd,
                i.PitValorUnitario,
                i.PitValorTotal,
                i.PitEntregue
            ))
            .ToList();

        var pagamentos = (pedido.Vendas ?? Array.Empty<APPVendas.Domain.Entities.VendaPedido>())
            .Where(v => v.VpeStatus == "A" && v.FpgId is not null && v.FormaPagamento is not null)
            .OrderByDescending(v => v.VpeId)
            .Select(v => new VendaDetalhePagamentoDto(
                v.VpeId,
                v.FormaPagamento!.MpgId,
                v.FormaPagamento!.MeioPagamento.MpgDescricao,
                v.FormaPagamento!.FpgId,
                v.FormaPagamento!.FpgDescricao,
                v.FormaPagamento!.FpgNumeroParcela,
                v.VpeValor,
                v.VpeDataCadastro
            ))
            .ToList();

        ReceitaRequest? receita = null;
        var rec = (pedido.Receitas ?? Array.Empty<APPVendas.Domain.Entities.Receita>())
            .OrderByDescending(r => r.RecDataCadastro)
            .FirstOrDefault();

        if (rec?.RecJson is string json && !string.IsNullOrWhiteSpace(json))
        {
            try
            {
                receita = JsonSerializer.Deserialize<ReceitaRequest>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch
            {
                receita = null;
            }
        }

        return new VendaDetalheDto(
            pedido.PedId,
            pedido.PedNumero,
            clienteId,
            pedido.Pessoa.PesNome,
            pedido.Pessoa.PesCelular,
            pedido.Pessoa.PesDataNascimento,
            pedido.PedDataCadastro,
            pedido.PedDtEntrega,
            pedido.PedValor,
            pedido.PedDesconto,
            pedido.PedValorLiquido,
            itens,
            pagamentos,
            receita
        );
    }
}

