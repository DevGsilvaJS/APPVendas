using APPVendas.Application;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Contracts.Pagamentos;
using Microsoft.AspNetCore.Mvc;

namespace APPVendas.API.Controllers;

[ApiController]
[Route("api/meios-pagamento")]
public sealed class MeiosPagamentoController : ControllerBase
{
    private readonly IFormaPagamentoService _service;

    public MeiosPagamentoController(IFormaPagamentoService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MeioPagamentoDto>>> Listar([FromQuery] bool somenteAtivos = true, CancellationToken ct = default)
    {
        var list = await _service.ListarMeiosComFormasAsync(somenteAtivos, ct);
        return Ok(list);
    }
}

