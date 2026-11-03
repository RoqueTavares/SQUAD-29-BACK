using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RSIV.Application.Vendas;
using RSIV.Application.Vendas.DTOs;

namespace RSIV.Api.Controllers;

[ApiController]
[Route("api/v1/transacoes")]
[Authorize(Roles = "Administrador,Gestor")]
public class TransacoesController(ITransacaoService transacaoService) : ControllerBase
{
    // Registra a compra (B26). Com "codigoVoucher", valida, resgata e aplica o desconto (B29).
    // 201 mesmo quando o voucher é rejeitado: a resposta traz o resultado do voucher, o desconto e o valor final.
    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] RegistrarTransacaoRequest request, CancellationToken ct)
    {
        var resposta = await transacaoService.RegistrarAsync(request, UsuarioLogadoId(), ct);
        return StatusCode(StatusCodes.Status201Created, resposta);
    }

    private Guid? UsuarioLogadoId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}
