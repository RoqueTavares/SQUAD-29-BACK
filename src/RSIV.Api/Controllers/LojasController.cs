using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Lojas;
using RSIV.Application.Lojas.DTOs;

namespace RSIV.Api.Controllers;

// TODO(merge): aplicar [Authorize] quando a base de autenticação (JWT) for integrada à main.
[ApiController]
[Route("lojas")]
public class LojasController(ILojaService lojaService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarLojaRequest request)
    {
        var nome = request.Nome?.Trim() ?? string.Empty;
        if (nome.Length == 0)
            return BadRequest(Erro("NOME_OBRIGATORIO", "O nome é obrigatório.", "nome"));

        if (request.GrupoLojasId is null || request.GrupoLojasId == Guid.Empty)
            return BadRequest(Erro("GRUPO_LOJAS_OBRIGATORIO", "O grupo de lojas é obrigatório.", "grupoLojasId"));

        var loja = await lojaService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = loja.Id }, loja);
    }

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        Ok(await lojaService.ListarAsync(page, pageSize));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var loja = await lojaService.ObterPorIdAsync(id);
        return loja is null
            ? NotFound(Erro("LOJA_NAO_ENCONTRADA", "Loja não encontrada."))
            : Ok(loja);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarLojaRequest request)
    {
        if (request.Nome is not null && request.Nome.Trim().Length == 0)
            return BadRequest(Erro("NOME_OBRIGATORIO", "O nome é obrigatório.", "nome"));

        if (request.GrupoLojasId == Guid.Empty)
            return BadRequest(Erro("GRUPO_LOJAS_OBRIGATORIO", "O grupo de lojas é obrigatório.", "grupoLojasId"));

        var loja = await lojaService.AtualizarAsync(id, request);
        return loja is null
            ? NotFound(Erro("LOJA_NAO_ENCONTRADA", "Loja não encontrada."))
            : Ok(loja);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluida = await lojaService.ExcluirAsync(id);
        return excluida ? NoContent() : NotFound(Erro("LOJA_NAO_ENCONTRADA", "Loja não encontrada."));
    }

    // Mesmo formato de erro padronizado do restante da API: { erros: [{ campo, codigo, mensagem }] }.
    private static object Erro(string codigo, string mensagem, string? campo = null) =>
        new { erros = new[] { new { campo, codigo, mensagem } } };
}
