using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Clientes;
using RSIV.Application.Clientes.DTOs;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/clientes")]
[Authorize]
public class ClientesController(IClienteService clienteService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarClienteRequest request)
    {
        var cliente = await clienteService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = cliente.Id }, cliente);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return Ok(await clienteService.ListarAsync(page, pageSize));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var cliente = await clienteService.ObterPorIdAsync(id);
        return Ok(cliente);
    }
}
