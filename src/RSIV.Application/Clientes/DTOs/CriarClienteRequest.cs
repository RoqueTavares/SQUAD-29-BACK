namespace RSIV.Application.Clientes.DTOs;

// CPF aceito com ou sem pontuação; o serviço armazena apenas os 11 dígitos.
public record CriarClienteRequest(string? Cpf, string? Nome);
