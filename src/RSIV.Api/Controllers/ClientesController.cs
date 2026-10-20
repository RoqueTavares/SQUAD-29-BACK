using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Clientes;
using RSIV.Application.Clientes.DTOs;

namespace RSIV.Api.Controllers;

// TODO(merge): aplicar [Authorize] quando a base de autenticação (JWT) for integrada à main.
[ApiController]
[Route("clientes")]
public class ClientesController(IClienteService clienteService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CriarOuSincronizar([FromBody] CriarClienteRequest request)
    {
        var cpf = SomenteDigitos(request.Cpf);
        if (cpf.Length != 11)
            return BadRequest(Erro("CPF_INVALIDO", "O CPF é obrigatório e deve conter 11 dígitos.", "cpf"));

        var nome = request.Nome?.Trim() ?? string.Empty;
        if (nome.Length == 0)
            return BadRequest(Erro("NOME_OBRIGATORIO", "O nome é obrigatório.", "nome"));

        var (cliente, criado) = await clienteService.CriarOuSincronizarAsync(cpf, nome);

        return criado
            ? CreatedAtAction(nameof(ObterPorId), new { id = cliente.Id }, cliente)
            : Ok(cliente);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var cliente = await clienteService.ObterPorIdAsync(id);
        return cliente is null
            ? NotFound(Erro("CLIENTE_NAO_ENCONTRADO", "Cliente não encontrado."))
            : Ok(cliente);
    }

    private static string SomenteDigitos(string? valor) =>
        new string((valor ?? string.Empty).Where(char.IsDigit).ToArray());

    // Mesmo formato de erro padronizado do restante da API: { erros: [{ campo, codigo, mensagem }] }.
    private static object Erro(string codigo, string mensagem, string? campo = null) =>
        new { erros = new[] { new { campo, codigo, mensagem } } };
}
