using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Logs.DTOs;

namespace RSIV.Application.Logs;

public interface ILogConsultaService
{
    Task<PagedResult<LogOperacaoResponse>> ListarAsync(ListarLogsRequest request, CancellationToken ct = default);
}
