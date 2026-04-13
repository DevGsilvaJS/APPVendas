using APPVendas.Application;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Lojas;
using Microsoft.AspNetCore.Mvc;

namespace APPVendas.API.Controllers;

[ApiController]
[Route("api/lojas")]
public class LojasController : ControllerBase
{
    private readonly ILojaService _service;

    public LojasController(ILojaService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<LojaDto>>> Listar(CancellationToken ct)
        => Ok(await _service.ListarAsync(ct));

    [HttpGet("preferida")]
    public async Task<ActionResult<LojaDto?>> Preferida(CancellationToken ct)
        => Ok(await _service.BuscarLojaPreferidaAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LojaDto>> BuscarPorId([FromRoute] int id, CancellationToken ct)
    {
        var dto = await _service.BuscarPorIdAsync(id, ct);
        if (dto is null) return NotFound();
        return Ok(dto);
    }

    [HttpPost]
    public async Task<ActionResult<LojaDto>> Criar([FromBody] CreateLojaRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await _service.CriarAsync(request, ct);
            return CreatedAtAction(nameof(BuscarPorId), new { id = dto.Id }, dto);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<LojaDto>> Atualizar([FromRoute] int id, [FromBody] UpdateLojaRequest request, CancellationToken ct)
    {
        try
        {
            var dto = await _service.AtualizarAsync(id, request, ct);
            return Ok(dto);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Remover([FromRoute] int id, CancellationToken ct)
    {
        try
        {
            await _service.RemoverAsync(id, ct);
            return NoContent();
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

