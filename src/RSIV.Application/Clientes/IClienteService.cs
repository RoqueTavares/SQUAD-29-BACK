using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Clientes.DTOs;

namespace RSIV.Application.Clientes;

public interface IClienteService
{
    Task<ClienteResponse> CriarAsync(CriarClienteRequest request);
    Task<PagedResult<ClienteResponse>> ListarAsync(int page, int pageSize);
    Task<ClienteResponse> ObterPorIdAsync(Guid id);
}
