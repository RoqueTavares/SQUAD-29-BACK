using System.ComponentModel.DataAnnotations;

namespace RSIV.Application.Clientes.DTOs;

// TODO: cpf não presente no schema atual — alinhar com o time antes de adicionar migration
public record CriarClienteRequest(
    [Required] [MaxLength(200)] string Nome
);
