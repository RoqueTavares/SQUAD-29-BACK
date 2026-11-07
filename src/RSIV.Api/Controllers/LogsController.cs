using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Logs;
using RSIV.Application.Logs.DTOs;
using RSIV.Domain.Enums;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/logs")]
[Authorize(Roles = nameof(PerfilUsuario.Administrador))]
public class LogsController(ILogConsultaService consulta) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] string? entidade = null,
        [FromQuery] string? operacao = null,
        [FromQuery] DateTime? de = null,
        [FromQuery] DateTime? ate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await consulta.ListarAsync(new ListarLogsRequest(entidade, operacao, de, ate, page, pageSize), ct));
}
