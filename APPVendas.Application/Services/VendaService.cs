using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Vendas;
using APPVendas.Domain.Entities;
using System.Text.Json;

namespace APPVendas.Application.Services;

public sealed class VendaService : IVendaService
{
    private readonly IGenericRepository<Cliente> _clientes;
    private readonly IGenericRepository<Pedido> _pedidos;
    private readonly IGenericRepository<PedidoItem> _itens;
    private readonly IGenericRepository<VendaPedido> _vendasPedido;
    private readonly IGenericRepository<CaixaMovimentacao> _caixaMovs;
    private readonly IGenericRepository<Receita> _receitas;
    private readonly IGenericRepository<Dioptria> _dioptrias;
    private readonly IPagamentoReadRepository _pagRead;
    private readonly IVendaPagamentoReadRepository _vendaPagRead;
    private readonly IVendaReadRepository _readRepo;
    private readonly IVendaDetalheReadRepository _detalheReadRepo;
    private readonly IVendaEntregaRepository _entregaRepo;
    private readonly IVendaAtualizacaoRepository _vendaAtual;
    private readonly IUnitOfWork _uow;

    public VendaService(
        IGenericRepository<Cliente> clientes,
        IGenericRepository<Pedido> pedidos,
        IGenericRepository<PedidoItem> itens,
        IGenericRepository<VendaPedido> vendasPedido,
        IGenericRepository<CaixaMovimentacao> caixaMovs,
        IGenericRepository<Receita> receitas,
        IGenericRepository<Dioptria> dioptrias,
        IPagamentoReadRepository pagRead,
        IVendaPagamentoReadRepository vendaPagRead,
        IVendaReadRepository readRepo,
        IVendaDetalheReadRepository detalheReadRepo,
        IVendaEntregaRepository entregaRepo,
        IVendaAtualizacaoRepository vendaAtual,
        IUnitOfWork uow)
    {
        _clientes = clientes;
        _pedidos = pedidos;
        _itens = itens;
        _vendasPedido = vendasPedido;
        _caixaMovs = caixaMovs;
        _receitas = receitas;
        _dioptrias = dioptrias;
        _pagRead = pagRead;
        _vendaPagRead = vendaPagRead;
        _readRepo = readRepo;
        _detalheReadRepo = detalheReadRepo;
        _entregaRepo = entregaRepo;
        _vendaAtual = vendaAtual;
        _uow = uow;
    }

    public async Task<CreateVendaResponse> CriarAsync(CreateVendaRequest request, CancellationToken ct)
    {
        if (request.ClienteId <= 0)
            throw new DomainRuleException("Cliente é obrigatório.");

        if (request.Itens is null || request.Itens.Count == 0)
            throw new DomainRuleException("Informe pelo menos 1 item/produto.");

        var cliente = await _clientes.BuscarPorIdAsync(request.ClienteId, ct);
        if (cliente is null)
            throw new DomainRuleException("Cliente não encontrado.");

        var itens = request.Itens.Select(i =>
        {
            var desc = (i.Descricao ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(desc))
                throw new DomainRuleException("Todos os itens devem ter descrição do produto.");
            if (i.Quantidade <= 0)
                throw new DomainRuleException("Quantidade deve ser maior que zero.");
            if (i.ValorUnitario <= 0)
                throw new DomainRuleException("Valor unitário deve ser maior que zero.");

            return new PedidoItem
            {
                PitDescricao = desc,
                PitQtd = i.Quantidade,
                PitValorUnitario = Round2(i.ValorUnitario),
                PitValorTotal = Round2(i.Quantidade * i.ValorUnitario),
            };
        }).ToList();

        var totalBruto = Round2(itens.Sum(i => i.PitValorTotal));
        var desconto = Round2(request.Desconto ?? 0m);
        if (desconto < 0) desconto = 0;
        if (desconto > totalBruto) desconto = totalBruto;
        var totalLiquido = Round2(totalBruto - desconto);

        var data = (request.Data ?? DateTime.Today).Date;

        var pedido = new Pedido
        {
            PesId = cliente.PesId,
            PedNumero = request.PedNumero,
            PedStatus = 1,
            PedDataCadastro = DateOnly.FromDateTime(data),
            PedDtEntrega = request.PrevisaoEntrega is null ? null : DateOnly.FromDateTime(request.PrevisaoEntrega.Value.Date),
            PedValor = totalBruto,
            PedDesconto = desconto,
            PedValorLiquido = totalLiquido,
            PedObservacao = string.IsNullOrWhiteSpace(request.Observacao) ? null : request.Observacao.Trim(),
        };

        // Pagamentos opcionais (regra #3). Se vierem, registra FpgId/valor/status.
        IReadOnlyList<VendaPedido>? pagamentos = null;
        if (request.Pagamentos is not null && request.Pagamentos.Count > 0)
        {
            pagamentos = request.Pagamentos
                .Where(p => p.FormaPagamentoId > 0)
                .Select(p => new VendaPedido
                {
                    FpgId = p.FormaPagamentoId,
                    VpeStatus = "A",
                    VpeDataCadastro = ResolveVpeDataCadastro(p.DataLancamento),
                    VpeValor = Round2(p.Valor),
                })
                .ToList();
        }

        await using var tx = await _uow.BeginTransactionAsync(ct);

        await _pedidos.AdicionarAsync(pedido, ct);
        await _uow.SaveChangesAsync(ct);

        foreach (var item in itens)
        {
            item.PedId = pedido.PedId;
        }
        await _itens.AdicionarRangeAsync(itens, ct);

        if (pagamentos is not null && pagamentos.Count > 0)
        {
            foreach (var v in pagamentos)
            {
                v.PedId = pedido.PedId;
            }
            await _vendasPedido.AdicionarRangeAsync(pagamentos, ct);
        }

        if (request.Pagamentos is not null && request.Pagamentos.Count > 0)
        {
            var movs = BuildMovimentacoesEntrada(pedido.PedId, request.Pagamentos);
            if (movs.Count > 0)
                await _caixaMovs.AdicionarRangeAsync(movs, ct);
        }

        if (request.Receita is not null)
        {
            await PersistirReceitaAsync(cliente.PesId, pedido, request.Receita, ct);
        }

        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new CreateVendaResponse(pedido.PedId, pedido.PedNumero, pedido.PedValor, pedido.PedDesconto, pedido.PedValorLiquido);
    }

    public async Task<CreateVendaResponse> AtualizarAsync(int pedidoId, CreateVendaRequest request, CancellationToken ct)
    {
        if (pedidoId <= 0) throw new DomainRuleException("Venda inválida.");

        if (request.ClienteId <= 0)
            throw new DomainRuleException("Cliente é obrigatório.");

        if (request.Itens is null || request.Itens.Count == 0)
            throw new DomainRuleException("Informe pelo menos 1 item/produto.");

        var pedido = await _pedidos.BuscarPorIdAsync(pedidoId, ct);
        if (pedido is null) throw new DomainRuleException("Venda não encontrada.");
        if (pedido.PedStatus == 9) throw new DomainRuleException("Venda cancelada não pode ser alterada.");

        var cliente = await _clientes.BuscarPorIdAsync(request.ClienteId, ct);
        if (cliente is null)
            throw new DomainRuleException("Cliente não encontrado.");

        var pitIdsReq = request.Itens.Where(i => i.PitId is not null).Select(i => i.PitId!.Value).ToList();
        if (pitIdsReq.Count != pitIdsReq.Distinct().Count())
            throw new DomainRuleException("Há itens repetidos na lista.");

        decimal totalBruto = 0;
        foreach (var i in request.Itens)
        {
            var desc = (i.Descricao ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(desc))
                throw new DomainRuleException("Todos os itens devem ter descrição do produto.");
            if (i.Quantidade <= 0)
                throw new DomainRuleException("Quantidade deve ser maior que zero.");
            if (i.ValorUnitario <= 0)
                throw new DomainRuleException("Valor unitário deve ser maior que zero.");
            totalBruto = Round2(totalBruto + Round2(i.Quantidade * i.ValorUnitario));
        }

        var desconto = Round2(request.Desconto ?? 0m);
        if (desconto < 0) desconto = 0;
        if (desconto > totalBruto) desconto = totalBruto;
        var totalLiquido = Round2(totalBruto - desconto);

        var data = (request.Data ?? DateTime.Today).Date;

        var existentesAntesTx = (await _vendaAtual.ListarItensRastreadosDoPedidoAsync(pedidoId, ct)).ToList();
        var idsManterPre = new HashSet<int>(pitIdsReq);
        var removendoAlgumItem = existentesAntesTx.Any(e => !idsManterPre.Contains(e.PitId));
        var temPagamentosNoPedido = request.Pagamentos is not null && request.Pagamentos.Count > 0;
        if (removendoAlgumItem && temPagamentosNoPedido)
            throw new DomainRuleException("Remova todos os pagamentos antes de excluir itens da venda.");

        await using var tx = await _uow.BeginTransactionAsync(ct);

        await _vendaAtual.RemoverEntradasCaixaDaVendaAsync(pedidoId, ct);

        var pagamentosAtivos = (await _vendaAtual.ListarPagamentosAtivosRastreadosAsync(pedidoId, ct)).ToList();
        foreach (var p in pagamentosAtivos)
        {
            p.VpeStatus = "C";
            _vendasPedido.Atualizar(p);
        }

        var existingItens = (await _vendaAtual.ListarItensRastreadosDoPedidoAsync(pedidoId, ct)).ToList();
        var idsManter = new HashSet<int>(pitIdsReq);

        foreach (var ex in existingItens)
        {
            if (!idsManter.Contains(ex.PitId))
                _itens.Remover(ex);
        }

        foreach (var reqItem in request.Itens)
        {
            var desc = (reqItem.Descricao ?? string.Empty).Trim().ToUpperInvariant();

            if (reqItem.PitId is int pid)
            {
                var entity = await _itens.BuscarPorIdAsync(pid, ct);
                if (entity is null || entity.PedId != pedidoId)
                    throw new DomainRuleException("Item da venda inválido ou não pertence a esta O.S.");

                entity.PitDescricao = desc;
                entity.PitQtd = reqItem.Quantidade;
                entity.PitValorUnitario = Round2(reqItem.ValorUnitario);
                entity.PitValorTotal = Round2(reqItem.Quantidade * reqItem.ValorUnitario);
                _itens.Atualizar(entity);
            }
            else
            {
                await _itens.AdicionarAsync(new PedidoItem
                {
                    PedId = pedidoId,
                    PitDescricao = desc,
                    PitQtd = reqItem.Quantidade,
                    PitValorUnitario = Round2(reqItem.ValorUnitario),
                    PitValorTotal = Round2(reqItem.Quantidade * reqItem.ValorUnitario),
                    PitEntregue = false,
                }, ct);
            }
        }

        pedido.PesId = cliente.PesId;
        pedido.PedDataCadastro = DateOnly.FromDateTime(data);
        pedido.PedDtEntrega = request.PrevisaoEntrega is null ? null : DateOnly.FromDateTime(request.PrevisaoEntrega.Value.Date);
        pedido.PedValor = totalBruto;
        pedido.PedDesconto = desconto;
        pedido.PedValorLiquido = totalLiquido;
        pedido.PedObservacao = string.IsNullOrWhiteSpace(request.Observacao) ? null : request.Observacao.Trim();
        _pedidos.Atualizar(pedido);

        await _uow.SaveChangesAsync(ct);

        var itensDb = await _entregaRepo.ListarItensAsync(pedidoId, ct);
        var entregueCount = itensDb.Count(i => i.PitEntregue);
        var totalItens = itensDb.Count;
        if (totalItens > 0)
        {
            if (entregueCount == totalItens)
            {
                pedido.PedStatus = 2;
                pedido.PedDtEntrega = DateOnly.FromDateTime(DateTime.Today);
            }
            else
            {
                pedido.PedStatus = 1;
                pedido.PedDtEntrega = null;
            }

            _pedidos.Atualizar(pedido);
        }

        if (request.Pagamentos is not null && request.Pagamentos.Count > 0)
        {
            var novosPag = request.Pagamentos
                .Where(p => p.FormaPagamentoId > 0)
                .Select(p => new VendaPedido
                {
                    PedId = pedidoId,
                    FpgId = p.FormaPagamentoId,
                    VpeStatus = "A",
                    VpeDataCadastro = ResolveVpeDataCadastro(p.DataLancamento),
                    VpeValor = Round2(p.Valor),
                })
                .ToList();

            foreach (var v in novosPag)
                await _vendasPedido.AdicionarAsync(v, ct);

            var movs = BuildMovimentacoesEntrada(pedidoId, request.Pagamentos);
            if (movs.Count > 0)
                await _caixaMovs.AdicionarRangeAsync(movs, ct);
        }

        await _uow.SaveChangesAsync(ct);

        if (request.Receita is not null)
        {
            await PersistirReceitaAsync(cliente.PesId, pedido, request.Receita, ct);
            await _uow.SaveChangesAsync(ct);
        }

        await tx.CommitAsync(ct);

        return new CreateVendaResponse(pedido.PedId, pedido.PedNumero, pedido.PedValor, pedido.PedDesconto, pedido.PedValorLiquido);
    }

    public async Task CancelarAsync(int pedidoId, CancellationToken ct)
    {
        if (pedidoId <= 0) throw new DomainRuleException("Venda inválida.");

        var pedido = await _pedidos.BuscarPorIdAsync(pedidoId, ct);
        if (pedido is null) throw new DomainRuleException("Venda não encontrada.");

        if (pedido.PedStatus == 9) return; // já cancelada

        var pagamentosAtivos = (await _vendaPagRead.ListarAtivosAsync(pedidoId, ct)).ToList();

        var fpgIds = pagamentosAtivos
            .Where(p => p.FpgId is not null && p.FpgId > 0)
            .Select(p => p.FpgId!.Value)
            .Distinct()
            .ToList();

        var formas = await _pagRead.ListarFormasPorIdsAsync(fpgIds, ct);
        var formaToMeio = formas.ToDictionary(f => f.Id, f => f.MeioPagamentoId);

        await using var tx = await _uow.BeginTransactionAsync(ct);

        pedido.PedStatus = 9;
        _pedidos.Atualizar(pedido);

        foreach (var p in pagamentosAtivos)
        {
            p.VpeStatus = "C";
            _vendasPedido.Atualizar(p);
        }

        var movsSaida = BuildMovimentacoesSaida(pedidoId, pagamentosAtivos, formaToMeio);
        if (movsSaida.Count > 0)
            await _caixaMovs.AdicionarRangeAsync(movsSaida, ct);

        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task EntregarAsync(int pedidoId, CancellationToken ct)
    {
        if (pedidoId <= 0) throw new DomainRuleException("Venda inválida.");

        var pedido = await _pedidos.BuscarPorIdAsync(pedidoId, ct);
        if (pedido is null) throw new DomainRuleException("Venda não encontrada.");

        await EnsureVendaRecebidaParaEntregaAsync(pedidoId, pedido, ct);

        if (pedido.PedDtEntrega is not null && pedido.PedStatus == 2)
            return; // idempotente

        await using var tx = await _uow.BeginTransactionAsync(ct);

        pedido.PedStatus = 2; // entregue
        pedido.PedDtEntrega = DateOnly.FromDateTime(DateTime.Today);

        _pedidos.Atualizar(pedido);
        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public Task<IReadOnlyList<VendaListItemDto>> BuscarAsync(string? campo, string? q, CancellationToken ct)
    {
        return _readRepo.BuscarAsync(campo, q, take: 200, ct);
    }

    public async Task<VendaDetalheDto> BuscarPorIdAsync(int pedidoId, CancellationToken ct)
    {
        var dto = await _detalheReadRepo.BuscarPorIdAsync(pedidoId, ct);
        if (dto is null) throw new DomainRuleException("Venda não encontrada.");
        return dto;
    }

    public async Task<VendaEntregaDto> BuscarEntregaAsync(int vendaId, CancellationToken ct)
    {
        var pedido = await _pedidos.BuscarPorIdAsync(vendaId, ct);
        if (pedido is null) throw new DomainRuleException("Venda não encontrada.");

        await EnsureVendaRecebidaParaEntregaAsync(vendaId, pedido, ct);

        var itens = await _entregaRepo.ListarItensAsync(vendaId, ct);
        return BuildEntregaDto(pedido, itens);
    }

    public async Task<VendaEntregaDto> AtualizarEntregaAsync(int vendaId, AtualizarEntregaRequest request, CancellationToken ct)
    {
        var pedido = await _pedidos.BuscarPorIdAsync(vendaId, ct);
        if (pedido is null) throw new DomainRuleException("Venda não encontrada.");

        await EnsureVendaRecebidaParaEntregaAsync(vendaId, pedido, ct);

        var itens = await _entregaRepo.ListarItensAsync(vendaId, ct);
        if (itens.Count == 0) throw new DomainRuleException("Nenhum item encontrado para a venda.");

        var entregueSet = new HashSet<int>((request.ItensEntregues ?? Array.Empty<int>()));

        await using var tx = await _uow.BeginTransactionAsync(ct);

        foreach (var item in itens)
        {
            var entity = await _itens.BuscarPorIdAsync(item.PitId, ct);
            if (entity is null) continue;
            if (entity.PedId != vendaId) continue;
            entity.PitEntregue = entregueSet.Contains(entity.PitId);
            _itens.Atualizar(entity);
        }

        await _uow.SaveChangesAsync(ct);

        var itensAtualizados = await _entregaRepo.ListarItensAsync(vendaId, ct);
        var entregueCount = itensAtualizados.Count(i => i.PitEntregue);
        var status = entregueCount == 0 ? 0 : (entregueCount == itensAtualizados.Count ? 2 : 1);

        if (status == 2)
        {
            pedido.PedStatus = 2;
            var dataEntrega = request.DataEntrega?.Date ?? DateTime.Today;
            pedido.PedDtEntrega = DateOnly.FromDateTime(dataEntrega);
        }
        else
        {
            pedido.PedStatus = 1;
            pedido.PedDtEntrega = null;
        }

        _pedidos.Atualizar(pedido);
        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return BuildEntregaDto(pedido, itensAtualizados);
    }

    public async Task<VendaEntregaDto> RemoverEntregaAsync(int vendaId, CancellationToken ct)
    {
        var pedido = await _pedidos.BuscarPorIdAsync(vendaId, ct);
        if (pedido is null) throw new DomainRuleException("Venda não encontrada.");

        await EnsureVendaRecebidaParaEntregaAsync(vendaId, pedido, ct);

        var itens = await _entregaRepo.ListarItensAsync(vendaId, ct);

        await using var tx = await _uow.BeginTransactionAsync(ct);

        foreach (var item in itens)
        {
            var entity = await _itens.BuscarPorIdAsync(item.PitId, ct);
            if (entity is null) continue;
            if (entity.PedId != vendaId) continue;
            entity.PitEntregue = false;
            _itens.Atualizar(entity);
        }

        pedido.PedStatus = 1;
        pedido.PedDtEntrega = null;
        _pedidos.Atualizar(pedido);

        await _uow.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var itensAtualizados = await _entregaRepo.ListarItensAsync(vendaId, ct);
        return BuildEntregaDto(pedido, itensAtualizados);
    }

    private async Task EnsureVendaRecebidaParaEntregaAsync(int pedidoId, Pedido pedido, CancellationToken ct)
    {
        if (pedido.PedStatus == 9)
            throw new DomainRuleException("Venda cancelada não permite operações de entrega.");

        var pagamentos = await _vendaPagRead.ListarAtivosAsync(pedidoId, ct);
        var totalPago = Round2(pagamentos.Where(p => p.VpeStatus == "A").Sum(p => p.VpeValor));
        var totalLiquido = Round2(pedido.PedValorLiquido);
        var saldo = Round2(Math.Max(0m, totalLiquido - totalPago));

        var statusFinanceiro = totalPago <= 0m
            ? "PENDENTE"
            : (saldo <= 0m ? "RECEBIDA" : "PARCIAL");

        if (statusFinanceiro != "RECEBIDA")
            throw new DomainRuleException("Só é possível registrar ou alterar entrega quando a venda estiver RECEBIDA (pagamento integral).");
    }

    private static VendaEntregaDto BuildEntregaDto(Pedido pedido, IReadOnlyList<PedidoItem> itens)
    {
        var entregueCount = itens.Count(i => i.PitEntregue);
        var status = entregueCount == 0 ? 0 : (entregueCount == itens.Count ? 2 : 1);

        return new VendaEntregaDto(
            pedido.PedId,
            status,
            pedido.PedDtEntrega is null ? null : pedido.PedDtEntrega.Value.ToString("yyyy-MM-dd"),
            itens.Select(i => new VendaEntregaItemDto(i.PitId, i.PitDescricao, i.PitQtd, i.PitEntregue)).ToList()
        );
    }

    private static decimal Round2(decimal n) => Math.Round(n, 2, MidpointRounding.AwayFromZero);

    private static DateTime ResolveVpeDataCadastro(DateTime? dataLancamento)
    {
        if (dataLancamento is null) return DateTime.UtcNow;
        var d = dataLancamento.Value.Date;
        return new DateTime(d.Year, d.Month, d.Day, 12, 0, 0, DateTimeKind.Utc);
    }

    private static DateOnly ResolveDataCaixaPagamento(DateTime? dataLancamento)
    {
        if (dataLancamento is null) return DateOnly.FromDateTime(DateTime.Today);
        return DateOnly.FromDateTime(dataLancamento.Value.Date);
    }

    private static List<CaixaMovimentacao> BuildMovimentacoesEntrada(int pedidoId, IReadOnlyList<CreateVendaPagamentoRequest> pagamentos)
    {
        var now = DateTime.UtcNow;

        var groups = pagamentos
            .Where(p => p.MeioPagamentoId > 0 && p.Valor > 0)
            .GroupBy(p => p.MeioPagamentoId)
            .Select(g => new
            {
                MeioId = g.Key,
                Valor = Round2(g.Sum(x => x.Valor)),
                DataCaixa = g.Select(x => ResolveDataCaixaPagamento(x.DataLancamento)).Min(),
            })
            .Where(x => x.Valor > 0)
            .ToList();

        return groups.Select(g => new CaixaMovimentacao
        {
            CxmData = g.DataCaixa,
            CxmTipo = "E",
            CxmValor = g.Valor,
            PedId = pedidoId,
            MpgId = g.MeioId,
            CxmObservacao = $"ENTRADA VENDA {pedidoId}",
            CxmDataCadastro = now,
        }).ToList();
    }

    private static List<CaixaMovimentacao> BuildMovimentacoesSaida(int pedidoId, IReadOnlyList<VendaPedido> pagamentosAtivos, IReadOnlyDictionary<int, int> formaToMeio)
    {
        var now = DateTime.UtcNow;
        var data = DateOnly.FromDateTime(DateTime.Today);

        var groups = pagamentosAtivos
            .Where(p => p.FpgId is not null && p.FpgId > 0 && p.VpeValor > 0)
            .Select(p => new
            {
                MeioId = formaToMeio.TryGetValue(p.FpgId!.Value, out var meioId) ? (int?)meioId : null,
                Valor = Round2(p.VpeValor),
            })
            .Where(x => x.MeioId is not null && x.Valor > 0)
            .GroupBy(x => x.MeioId!.Value)
            .Select(g => new { MeioId = g.Key, Valor = Round2(g.Sum(x => x.Valor)) })
            .Where(x => x.Valor > 0)
            .ToList();

        return groups.Select(g => new CaixaMovimentacao
        {
            CxmData = data,
            CxmTipo = "S",
            CxmValor = g.Valor,
            PedId = pedidoId,
            MpgId = g.MeioId,
            CxmObservacao = $"SAIDA CANCELAMENTO VENDA {pedidoId}",
            CxmDataCadastro = now,
        }).ToList();
    }

    private async Task PersistirReceitaAsync(int pesId, Pedido pedido, ReceitaRequest receitaDto, CancellationToken ct)
    {
        var recJson = JsonSerializer.Serialize(receitaDto, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var receita = new Receita
        {
            PesId = pesId,
            PedId = pedido.PedId,
            RecData = pedido.PedDataCadastro,
            RecDataCadastro = DateTime.UtcNow,
            RecJson = recJson,
        };

        await _receitas.AdicionarAsync(receita, ct);
        await _uow.SaveChangesAsync(ct); // gera RECID

        var dios = BuildDioptrias(receitaDto, receita.RecId);
        if (dios.Count > 0)
            await _dioptrias.AdicionarRangeAsync(dios, ct);
    }

    private static List<Dioptria> BuildDioptrias(ReceitaRequest receita, int recId)
    {
        var list = new List<Dioptria>(4);
        TryAdd(list, recId, "LD", receita.Longe.Od, useAltura: false);
        TryAdd(list, recId, "LE", receita.Longe.Oe, useAltura: false);
        TryAdd(list, recId, "PD", receita.Perto.Od, useAltura: true);
        TryAdd(list, recId, "PE", receita.Perto.Oe, useAltura: true);
        return list;
    }

    private static void TryAdd(List<Dioptria> list, int recId, string olho, ReceitaCamposRequest c, bool useAltura)
    {
        // Salva em TB_DIO_DIOPTRIA apenas quando os campos essenciais existem.
        if (c.Esferico is null || c.Cilindrico is null || c.Eixo is null || c.Dnp is null)
            return;

        list.Add(new Dioptria
        {
            RecId = recId,
            RecOlho = olho,
            RecEsf = Round2(c.Esferico.Value),
            RecCil = Round2(c.Cilindrico.Value),
            RecEixo = c.Eixo.Value,
            RecDnp = Round2(c.Dnp.Value),
            RecAltura = useAltura && c.Altura is not null ? (int)Math.Round(c.Altura.Value) : null,
        });
    }
}

