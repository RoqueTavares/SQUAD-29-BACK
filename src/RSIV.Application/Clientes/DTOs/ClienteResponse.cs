namespace RSIV.Application.Clientes.DTOs;

public record ClienteResponse(
    Guid Id,
    string Cpf,
    string Nome,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
