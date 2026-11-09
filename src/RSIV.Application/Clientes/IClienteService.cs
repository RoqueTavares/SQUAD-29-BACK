using RSIV.Application.Clientes.DTOs;

namespace RSIV.Application.Clientes;

public interface IClienteService
{
    // Cria o cliente; se o CPF já existir, atualiza os dados (sincronização de sistema externo).
    Task<(ClienteResponse Cliente, bool Criado)> CriarOuSincronizarAsync(string cpf, string nome);

    Task<ClienteResponse?> ObterPorIdAsync(Guid id);

    // Busca pelo CPF (somente dígitos).
    Task<ClienteResponse?> ObterPorCpfAsync(string cpf);
}
