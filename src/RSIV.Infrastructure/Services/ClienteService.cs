using Microsoft.EntityFrameworkCore;
using RSIV.Application.Clientes;
using RSIV.Application.Clientes.DTOs;
using RSIV.Domain.Entities;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class ClienteService(AppDbContext db) : IClienteService
{
    public async Task<(ClienteResponse Cliente, bool Criado)> CriarOuSincronizarAsync(string cpf, string nome)
    {
        var agora = DateTime.UtcNow;
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.cpf == cpf);

        if (cliente is not null)
        {
            // CPF já cadastrado: sincroniza os dados vindos do sistema externo.
            cliente.nome = nome;
            cliente.updated_at = agora;
            await db.SaveChangesAsync();
            return (ToResponse(cliente), false);
        }

        cliente = new Cliente
        {
            id = Guid.NewGuid(),
            cpf = cpf,
            nome = nome,
            created_at = agora,
            updated_at = agora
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

    private static ClienteResponse ToResponse(Cliente c) =>
        new(c.id, c.cpf, c.nome, c.created_at, c.updated_at);
}
