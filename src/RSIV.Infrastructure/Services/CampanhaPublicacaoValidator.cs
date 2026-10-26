using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class CampanhaPublicacaoValidator(AppDbContext db) : ICampanhaPublicacaoValidator
{
    public async Task<IReadOnlyList<ErroDetalhe>> ValidarAsync(Guid campanhaId)
    {
        var existe = await db.Campanhas.AnyAsync(c => c.Id == campanhaId);
        if (!existe)
            throw new NaoEncontradoException("CAMPANHA_NAO_ENCONTRADA", "Campanha não encontrada.");

        var pendencias = new List<ErroDetalhe>();

        var restricao = await db.RestricoesCampanha
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.CampanhaId == campanhaId);

        if (restricao?.ValorMinimo is null)
            pendencias.Add(new ErroDetalhe("valorMinimo", "RESTRICAO_OBRIGATORIA", "Informe o valor mínimo da campanha."));
        if (restricao?.LimiteUsoCliente is null)
            pendencias.Add(new ErroDetalhe("limiteUsoCliente", "RESTRICAO_OBRIGATORIA", "Informe o limite de uso por cliente."));
        if (restricao?.DataInicioValidade is null)
            pendencias.Add(new ErroDetalhe("dataInicioValidade", "RESTRICAO_OBRIGATORIA", "Informe o início da validade."));
        if (restricao?.DataFimValidade is null)
            pendencias.Add(new ErroDetalhe("dataFimValidade", "RESTRICAO_OBRIGATORIA", "Informe o fim da validade."));

        var possuiRegraValida = await db.CampanhasRegras.AnyAsync(r =>
            r.CampanhaId == campanhaId && (r.Valor != null || r.Quantidade != null || r.Configuracao != null));

        if (!possuiRegraValida)
            pendencias.Add(new ErroDetalhe("regras", "REGRA_OBRIGATORIA", "Cadastre pelo menos uma regra válida."));

        return pendencias;
    }
}
