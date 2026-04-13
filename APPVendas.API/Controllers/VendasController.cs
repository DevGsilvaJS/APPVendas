using APPVendas.Application;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Vendas;
using APPVendas.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace APPVendas.API.Controllers;

[ApiController]
[Route("api/vendas")]
public class VendasController : ControllerBase
{
    private readonly IVendaService _service;
    private readonly AppVendasDbContext _db;

    public VendasController(IVendaService service, AppVendasDbContext db)
    {
        _service = service;
        _db = db;
    }

    [HttpGet("next-os")]
    public async Task<ActionResult<int>> ProximoOs(CancellationToken ct)
    {
        var max = await _db.Pedidos.AsNoTracking()
            .Select(p => (int?)p.PedNumero)
            .MaxAsync(ct) ?? 1000;

        var next = Math.Max(1000, max) + 1;
        return Ok(next);
    }

    [HttpPost]
    public async Task<ActionResult<CreateVendaResponse>> Criar([FromBody] CreateVendaRequest request, CancellationToken ct)
    {
        try
        {
            var max = await _db.Pedidos.AsNoTracking()
                .Select(p => (int?)p.PedNumero)
                .MaxAsync(ct) ?? 1000;
            var pedNumero = Math.Max(1000, max) + 1;

            var req = request with { PedNumero = pedNumero };

            var created = await _service.CriarAsync(req, ct);
            return Ok(created);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CreateVendaResponse>> Atualizar([FromRoute] int id, [FromBody] CreateVendaRequest request, CancellationToken ct)
    {
        try
        {
            var updated = await _service.AtualizarAsync(id, request, ct);
            return Ok(updated);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<VendaListItemDto>>> Buscar([FromQuery] string? campo, [FromQuery] string? q, CancellationToken ct)
    {
        try
        {
            // Regra: não retorna nada sem pesquisa (q vazio).
            if (string.IsNullOrWhiteSpace(q))
                return Ok(Array.Empty<VendaListItemDto>());

            var list = await _service.BuscarAsync(campo, q, ct);
            return Ok(list);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VendaDetalheDto>> BuscarPorId([FromRoute] int id, CancellationToken ct)
    {
        try
        {
            var dto = await _service.BuscarPorIdAsync(id, ct);
            return Ok(dto);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/entregar")]
    public async Task<ActionResult> Entregar([FromRoute] int id, CancellationToken ct)
    {
        try
        {
            await _service.EntregarAsync(id, ct);
            return NoContent();
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/entrega")]
    public async Task<ActionResult<VendaEntregaDto>> BuscarEntrega([FromRoute] int id, CancellationToken ct)
    {
        try
        {
            var dto = await _service.BuscarEntregaAsync(id, ct);
            return Ok(dto);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/entrega")]
    public async Task<ActionResult<VendaEntregaDto>> AtualizarEntrega([FromRoute] int id, [FromBody] AtualizarEntregaRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await _service.AtualizarEntregaAsync(id, request, ct);
            return Ok(dto);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/remover-entrega")]
    public async Task<ActionResult<VendaEntregaDto>> RemoverEntrega([FromRoute] int id, CancellationToken ct)
    {
        try
        {
            var dto = await _service.RemoverEntregaAsync(id, ct);
            return Ok(dto);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/cancelar")]
    public async Task<ActionResult> Cancelar([FromRoute] int id, CancellationToken ct)
    {
        try
        {
            await _service.CancelarAsync(id, ct);
            return NoContent();
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/receitas")]
    public async Task<ActionResult<IEnumerable<ReceitaVendaDto>>> ListarReceitas([FromRoute] int id, CancellationToken ct)
    {
        var pedido = await _db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.PedId == id, ct);
        if (pedido is null) return NotFound(new { message = "Venda não encontrada." });

        var list = await _db.Receitas
            .AsNoTracking()
            .Where(r => r.PedId == id)
            .OrderByDescending(r => r.RecId)
            .Select(r => new { r.RecId, r.RecDataCadastro, r.RecJson })
            .ToListAsync(ct);

        var outList = list.Select(r =>
        {
            var json = string.IsNullOrWhiteSpace(r.RecJson) ? "{}" : r.RecJson!;
            using var doc = JsonDocument.Parse(json);
            return new ReceitaVendaDto(r.RecId, r.RecDataCadastro, doc.RootElement.Clone());
        }).ToList();

        return Ok(outList);
    }

    [HttpPost("{id:int}/receitas")]
    public async Task<ActionResult<ReceitaVendaDto>> CriarReceita([FromRoute] int id, [FromBody] UpsertReceitaVendaRequest request, CancellationToken ct)
    {
        var pedido = await _db.Pedidos.AsNoTracking().FirstOrDefaultAsync(p => p.PedId == id, ct);
        if (pedido is null) return NotFound(new { message = "Venda não encontrada." });

        var now = DateTime.UtcNow;
        var entity = new APPVendas.Domain.Entities.Receita
        {
            PesId = pedido.PesId,
            PedId = id,
            RecData = DateOnly.FromDateTime(DateTime.Today),
            RecDataCadastro = now,
            RecJson = request.Model.ValueKind == JsonValueKind.Undefined ? "{}" : request.Model.GetRawText(),
        };

        _db.Receitas.Add(entity);
        await _db.SaveChangesAsync(ct);

        await UpsertDioptriasAsync(entity.RecId, request.Model, ct);
        await _db.SaveChangesAsync(ct);

        return Ok(new ReceitaVendaDto(entity.RecId, entity.RecDataCadastro, request.Model));
    }

    [HttpPut("{id:int}/receitas/{recId:int}")]
    public async Task<ActionResult> AtualizarReceita([FromRoute] int id, [FromRoute] int recId, [FromBody] UpsertReceitaVendaRequest request, CancellationToken ct)
    {
        var entity = await _db.Receitas.FirstOrDefaultAsync(r => r.RecId == recId && r.PedId == id, ct);
        if (entity is null) return NotFound(new { message = "Receita não encontrada." });

        entity.RecJson = request.Model.ValueKind == JsonValueKind.Undefined ? "{}" : request.Model.GetRawText();

        await UpsertDioptriasAsync(entity.RecId, request.Model, ct);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}/receitas/{recId:int}")]
    public async Task<ActionResult> RemoverReceita([FromRoute] int id, [FromRoute] int recId, CancellationToken ct)
    {
        var entity = await _db.Receitas.FirstOrDefaultAsync(r => r.RecId == recId && r.PedId == id, ct);
        if (entity is null) return NotFound(new { message = "Receita não encontrada." });

        await _db.Dioptrias.Where(d => d.RecId == entity.RecId).ExecuteDeleteAsync(ct);
        _db.Receitas.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task UpsertDioptriasAsync(int recId, JsonElement model, CancellationToken ct)
    {
        await _db.Dioptrias.Where(d => d.RecId == recId).ExecuteDeleteAsync(ct);

        if (model.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return;

        ReceitaRequest? dto = null;
        try
        {
            dto = model.Deserialize<ReceitaRequest>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch
        {
            dto = null;
        }

        if (dto is null)
            return;

        var diops = BuildDioptrias(recId, dto);
        if (diops.Count == 0)
            return;

        _db.Dioptrias.AddRange(diops);
        await Task.CompletedTask;
    }

    private static List<Domain.Entities.Dioptria> BuildDioptrias(int recId, ReceitaRequest r)
    {
        var list = new List<Domain.Entities.Dioptria>();

        TryAdd(list, recId, "LD", r.Longe?.Od, useAltura: false);
        TryAdd(list, recId, "LE", r.Longe?.Oe, useAltura: false);
        TryAdd(list, recId, "PD", r.Perto?.Od, useAltura: true);
        TryAdd(list, recId, "PE", r.Perto?.Oe, useAltura: true);

        return list;
    }

    private static void TryAdd(List<Domain.Entities.Dioptria> list, int recId, string olho, ReceitaCamposRequest? c, bool useAltura)
    {
        if (c is null) return;

        if (c.Esferico is null || c.Cilindrico is null || c.Eixo is null || c.Dnp is null)
            return;

        list.Add(new Domain.Entities.Dioptria
        {
            RecId = recId,
            RecOlho = olho,
            RecEsf = Math.Round(c.Esferico.Value, 2, MidpointRounding.AwayFromZero),
            RecCil = Math.Round(c.Cilindrico.Value, 2, MidpointRounding.AwayFromZero),
            RecEixo = c.Eixo.Value,
            RecAltura = useAltura && c.Altura is not null ? (int)Math.Round(c.Altura.Value) : null,
            RecDnp = Math.Round(c.Dnp.Value, 2, MidpointRounding.AwayFromZero),
        });
    }
}
