using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Clientes;
using RSIV.Application.Clientes.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class ClienteService(AppDbContext db) : IClienteService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<ClienteResponse> CriarAsync(CriarClienteRequest request)
    {
        var nome = request.Nome.Trim();
        if (nome.Length == 0)
            throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");

        var agora = DateTime.UtcNow;
        var cliente = new Cliente
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        return ToResponse(cliente);
    }

    public async Task<PagedResult<ClienteResponse>> ListarAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var total = await db.Clientes.CountAsync();
        var clientes = await db.Clientes
            .OrderBy(c => c.Nome)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<ClienteResponse>(clientes.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<ClienteResponse> ObterPorIdAsync(Guid id) => ToResponse(await BuscarAsync(id));

    private async Task<Cliente> BuscarAsync(Guid id) =>
        await db.Clientes.FindAsync(id)
        ?? throw new NaoEncontradoException("CLIENTE_NAO_ENCONTRADO", "Cliente não encontrado.");

    private static ClienteResponse ToResponse(Cliente c) =>
        new(c.Id, c.Nome, c.CreatedAt, c.UpdatedAt);
}
