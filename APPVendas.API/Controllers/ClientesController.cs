using System.Text.Json;
using APPVendas.Application;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Clientes;
using APPVendas.Application.Contracts.Vendas;
using APPVendas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace APPVendas.API.Controllers;

[ApiController]
[Route("api/clientes")]
public class ClientesController : ControllerBase
{
    private readonly IClienteService _service;
    private readonly AppVendasDbContext _db;

    public ClientesController(IClienteService service, AppVendasDbContext db)
    {
        _service = service;
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ClienteListItemDto>>> Buscar([FromQuery] string? nome, CancellationToken ct)
    {
        var list = await _service.BuscarAsync(nome, ct);
        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<ClienteCreatedDto>> Criar([FromBody] CreateClienteRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _service.CriarAsync(request, ct);
            return CreatedAtAction(nameof(Buscar), new { nome = created.Nome }, created);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new { message = "Cliente já cadastrado." });
        }
    }

    [HttpGet("{id:int}/receitas")]
    public async Task<ActionResult<IEnumerable<ClienteReceitaListItemDto>>> ListarReceitas([FromRoute] int id, CancellationToken ct)
    {
        var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.CliId == id, ct);
        if (cliente is null) return NotFound(new { message = "Cliente não encontrado." });

        var list = await _db.Receitas
            .AsNoTracking()
            .Include(r => r.Pedido)
            .Where(r => r.PesId == cliente.PesId)
            .OrderByDescending(r => r.RecId)
            .Select(r => new ClienteReceitaListItemDto(r.RecId, r.RecData, r.Pedido == null ? null : (int?)r.Pedido.PedNumero))
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpGet("{id:int}/receitas/{recId:int}")]
    public async Task<ActionResult<ReceitaVendaDto>> BuscarReceita([FromRoute] int id, [FromRoute] int recId, CancellationToken ct)
    {
        var cliente = await _db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.CliId == id, ct);
        if (cliente is null) return NotFound(new { message = "Cliente não encontrado." });

        var r = await _db.Receitas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.RecId == recId && x.PesId == cliente.PesId, ct);
        if (r is null) return NotFound(new { message = "Receita não encontrada." });

        var json = string.IsNullOrWhiteSpace(r.RecJson) ? "{}" : r.RecJson!;
        using var doc = JsonDocument.Parse(json);
        return Ok(new ReceitaVendaDto(r.RecId, r.RecDataCadastro, doc.RootElement.Clone()));
    }
}
