using APPVendas.Application;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Pagamentos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace APPVendas.API.Controllers;

[ApiController]
[Route("api/formas-pagamento")]
public sealed class FormasPagamentoController : ControllerBase
{
    private readonly IFormaPagamentoService _service;

    public FormasPagamentoController(IFormaPagamentoService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<ActionResult<IReadOnlyList<FormaPagamentoDto>>> Criar([FromBody] CreateFormaPagamentoRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _service.CriarAsync(request, ct);
            return Ok(created);
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new { message = "Forma de pagamento já cadastrada." });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FormaPagamentoDto>> Atualizar([FromRoute] int id, [FromBody] UpdateFormaPagamentoRequest request, CancellationToken ct)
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
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new { message = "Forma de pagamento já cadastrada." });
        }
    }
}

