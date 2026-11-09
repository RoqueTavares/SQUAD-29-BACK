using Microsoft.EntityFrameworkCore;
using RSIV.Application.Clientes;
using RSIV.Application.Clientes.DTOs;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class ClienteService(AppDbContext db) : IClienteService
{
    public async Task<(ClienteResponse Cliente, bool Criado)> CriarOuSincronizarAsync(string cpf, string nome)
    {
        var agora = DateTime.UtcNow;
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Cpf == cpf);

        if (cliente is not null)
        {
            // CPF já cadastrado: sincroniza os dados vindos do sistema externo.
            cliente.Nome = nome;
            cliente.UpdatedAt = agora;
            await db.SaveChangesAsync();
            return (ToResponse(cliente), false);
        }

        cliente = new Cliente
        {
            Id = Guid.NewGuid(),
            Cpf = cpf,
            Nome = nome,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.Clientes.Add(cliente);
        await db.SaveChangesAsync();
        return (ToResponse(cliente), true);
    }

    public async Task<ClienteResponse?> ObterPorIdAsync(Guid id)
    {
        var cliente = await db.Clientes.FindAsync(id);
        return cliente is null ? null : ToResponse(cliente);
    }

    public async Task<ClienteResponse?> ObterPorCpfAsync(string cpf)
    {
        var cliente = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Cpf == cpf);
        return cliente is null ? null : ToResponse(cliente);
    }

    private static ClienteResponse ToResponse(Cliente c) =>
        new(c.Id, c.Cpf, c.Nome, c.CreatedAt, c.UpdatedAt ?? c.CreatedAt);
}
