using Microsoft.AspNetCore.Mvc;
using RSIV.Api.Seguranca;
using RSIV.Application.PerfisAcesso;
using RSIV.Application.PerfisAcesso.DTOs;
using RSIV.Domain.Seguranca;

namespace RSIV.Api.Controllers;

[ApiController]
[RequerPermissao(Permissoes.UsuariosGerenciar)]
public class PerfisAcessoController(IPerfilAcessoService service) : ControllerBase
{
    [HttpGet("api/v1/permissoes")]
    public IActionResult ListarPermissoes() => Ok(service.ListarPermissoes());

    [HttpGet("api/v1/perfis-acesso")]
    public async Task<IActionResult> Listar() => Ok(await service.ListarAsync());

    [HttpPost("api/v1/perfis-acesso")]
    public async Task<IActionResult> Criar([FromBody] SalvarPerfilAcessoRequest request)
    {
        var perfil = await service.CriarAsync(request, User.ParaAtor());
        return Created($"api/v1/perfis-acesso/{perfil.Id}", perfil);
    }

    [HttpPut("api/v1/perfis-acesso/{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] SalvarPerfilAcessoRequest request) =>
        Ok(await service.AtualizarAsync(id, request, User.ParaAtor()));

    [HttpDelete("api/v1/perfis-acesso/{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        await service.ExcluirAsync(id, User.ParaAtor());
        return NoContent();
    }
}
