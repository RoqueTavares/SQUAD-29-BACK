using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/usuarios")]
[Authorize(Roles = nameof(PerfilUsuario.Administrador))]
public class UsuariosController(IUsuarioService usuarioService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarUsuarioRequest request)
    {
        var usuario = await usuarioService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = usuario.Id }, usuario);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] PerfilUsuario? perfil = null)
    {
        return Ok(await usuarioService.ListarAsync(page, pageSize, perfil));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id) => Ok(await usuarioService.ObterPorIdAsync(id));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarUsuarioRequest request) =>
        Ok(await usuarioService.AtualizarAsync(id, request));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await usuarioService.ExcluirAsync(id, UsuarioLogadoId());
        return NoContent();
    }

    private Guid UsuarioLogadoId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id)
            ? id
            : throw new NaoAutenticadoException("TOKEN_INVALIDO", "Token sem identificação do usuário.");
    }
}
