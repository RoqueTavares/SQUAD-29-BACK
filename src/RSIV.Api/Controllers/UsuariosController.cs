using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Enums;
using RSIV.Domain.Seguranca;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/usuarios")]
[RequerPermissao(Permissoes.UsuariosGerenciar)]
public class UsuariosController(IUsuarioService usuarioService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarUsuarioRequest request)
    {
        var usuario = await usuarioService.CriarAsync(request, User.ParaAtor());
        return CreatedAtAction(nameof(ObterPorId), new { id = usuario.Id }, usuario);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] PerfilUsuario? perfil = null,
        [FromQuery] string? busca = null,
        [FromQuery] bool? ativo = null)
    {
        return Ok(await usuarioService.ListarAsync(page, pageSize, perfil, busca, ativo));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id) => Ok(await usuarioService.ObterPorIdAsync(id));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarUsuarioRequest request) =>
        Ok(await usuarioService.AtualizarAsync(id, request, User.ParaAtor()));

    [HttpPost("{id:guid}/redefinir-senha")]
    public async Task<IActionResult> RedefinirSenha(Guid id, [FromBody] RedefinirSenhaRequest request)
    {
        await usuarioService.RedefinirSenhaAsync(id, request, User.ParaAtor());
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await usuarioService.ExcluirAsync(id, User.ParaAtor());
        return NoContent();
    }
}
