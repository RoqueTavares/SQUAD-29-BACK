using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RSIV.Api.Seguranca;
using RSIV.Domain.Seguranca;
using RSIV.Application.Clientes;
using RSIV.Application.Clientes.DTOs;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/clientes")]
[Authorize]
[EnableRateLimiting(SegurancaExtensions.PoliticaGeral)]
public class ClientesController(IClienteService clienteService) : ControllerBase
{
    [HttpPost]
    [RequerPermissao(Permissoes.ClientesGerenciar)]
    public async Task<IActionResult> CriarOuSincronizar([FromBody] CriarClienteRequest request)
    {
        var cpf = SomenteDigitos(request.Cpf);
        if (cpf.Length != 11)
            return BadRequest(Erro("CPF_INVALIDO", "O CPF é obrigatório e deve conter 11 dígitos.", "cpf"));

        var nome = request.Nome?.Trim() ?? string.Empty;
        if (nome.Length == 0)
            return BadRequest(Erro("NOME_OBRIGATORIO", "O nome é obrigatório.", "nome"));
        if (nome.Length > 200)
            return BadRequest(Erro("NOME_INVALIDO", "O nome deve ter no máximo 200 caracteres.", "nome"));

        var (cliente, criado) = await clienteService.CriarOuSincronizarAsync(cpf, nome);

        return criado
            ? CreatedAtAction(nameof(ObterPorId), new { id = cliente.Id }, cliente)
            : Ok(cliente);
    }

    // Busca por CPF (ex.: Nova venda): ?cpf=00000000000. Aceita máscara; 404 quando não cadastrado.
    [HttpGet]
    [RequerPermissao(Permissoes.ClientesGerenciar, Permissoes.VendasRegistrar)]
    public async Task<IActionResult> ObterPorCpf([FromQuery] string? cpf)
    {
        var digitos = SomenteDigitos(cpf);
        if (digitos.Length != 11)
            return BadRequest(Erro("CPF_INVALIDO", "Informe o CPF com 11 dígitos.", "cpf"));

        var cliente = await clienteService.ObterPorCpfAsync(digitos);
        return cliente is null
            ? NotFound(Erro("CLIENTE_NAO_ENCONTRADO", "Cliente não encontrado."))
            : Ok(cliente);
    }

    [HttpGet("{id:guid}")]
    [RequerPermissao(Permissoes.ClientesGerenciar, Permissoes.VendasRegistrar)]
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
