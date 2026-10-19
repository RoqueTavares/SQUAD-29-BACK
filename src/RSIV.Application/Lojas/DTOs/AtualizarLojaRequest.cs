namespace RSIV.Application.Lojas.DTOs;

// Campos nulos mantêm o valor atual.
public record AtualizarLojaRequest(string? Nome, Guid? GrupoLojasId);
