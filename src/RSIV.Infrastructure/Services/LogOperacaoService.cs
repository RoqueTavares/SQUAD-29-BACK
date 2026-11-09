using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Logs;
using RSIV.Application.Logs.DTOs;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class LogOperacaoService(AppDbContext db) : ILogOperacaoService, ILogConsultaService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task RegistrarAsync(string operacao, string entidade, Guid? entidadeId, Guid? usuarioId, string? detalhes = null, CancellationToken ct = default)
    {
        db.LogsOperacao.Add(new LogOperacao
        {
            Id = Guid.NewGuid(),
            Operacao = operacao,
            Entidade = entidade,
            EntidadeId = entidadeId,
            UsuarioId = usuarioId,
            DataOperacao = DateTime.UtcNow,
            Detalhes = detalhes
        });
        await db.SaveChangesAsync(ct);
    }

    private static DateTime Utc(DateTime data) =>
        data.Kind == DateTimeKind.Utc ? data : DateTime.SpecifyKind(data, DateTimeKind.Utc);

    public async Task<PagedResult<LogOperacaoResponse>> ListarAsync(ListarLogsRequest req, CancellationToken ct = default)
    {
        var page = Math.Max(req.Page, 1);
        var pageSize = Math.Clamp(req.PageSize, 1, TamanhoMaximoPagina);

        var query = db.LogsOperacao.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(req.Entidade))
            query = query.Where(l => l.Entidade == req.Entidade);
        if (!string.IsNullOrWhiteSpace(req.Operacao))
            query = query.Where(l => l.Operacao == req.Operacao);
        if (req.De.HasValue)
            query = query.Where(l => l.DataOperacao >= Utc(req.De.Value));
        if (req.Ate.HasValue)
            query = query.Where(l => l.DataOperacao <= Utc(req.Ate.Value));

        var total = await query.CountAsync(ct);
        var itens = await query
            .OrderByDescending(l => l.DataOperacao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new LogOperacaoResponse(l.Id, l.Operacao, l.Entidade, l.EntidadeId, l.UsuarioId, l.Usuario != null ? l.Usuario.Nome : null, l.DataOperacao, l.Detalhes))
            .ToListAsync(ct);

        return new PagedResult<LogOperacaoResponse>(itens, total, page, pageSize);
    }
}
