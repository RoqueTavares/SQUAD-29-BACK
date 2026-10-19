using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Canais;
using RSIV.Application.Canais.DTOs;

namespace RSIV.Api.Controllers;

// TODO(merge): aplicar [Authorize] quando a base de autenticação (JWT) for integrada à main.
[ApiController]
[Route("canais")]
public class CanaisController(ICanalService canalService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarCanalRequest request)
    {
        var nome = request.Nome?.Trim() ?? string.Empty;
        if (nome.Length == 0)
            return BadRequest(Erro("NOME_OBRIGATORIO", "O nome é obrigatório.", "nome"));

        var canal = await canalService.CriarAsync(request);
        return CreatedAtAction(nameof(ObterPorId), new { id = canal.Id }, canal);
    }

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        Ok(await canalService.ListarAsync(page, pageSize));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var canal = await canalService.ObterPorIdAsync(id);
        return canal is null
            ? NotFound(Erro("CANAL_NAO_ENCONTRADO", "Canal não encontrado."))
            : Ok(canal);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Atualizar(Guid id, [FromBody] AtualizarCanalRequest request)
    {
        if (request.Nome is not null && request.Nome.Trim().Length == 0)
            return BadRequest(Erro("NOME_OBRIGATORIO", "O nome é obrigatório.", "nome"));

        var canal = await canalService.AtualizarAsync(id, request);
        return canal is null
            ? NotFound(Erro("CANAL_NAO_ENCONTRADO", "Canal não encontrado."))
            : Ok(canal);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var excluido = await canalService.ExcluirAsync(id);
        return excluido ? NoContent() : NotFound(Erro("CANAL_NAO_ENCONTRADO", "Canal não encontrado."));
    }

    // Mesmo formato de erro padronizado do restante da API: { erros: [{ campo, codigo, mensagem }] }.
    private static object Erro(string codigo, string mensagem, string? campo = null) =>
        new { erros = new[] { new { campo, codigo, mensagem } } };
}
