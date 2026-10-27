using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas;
using RSIV.Domain.Campanhas;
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

        var regras = await db.CampanhasRegras
            .AsNoTracking()
            .Include(r => r.TipoRegra)
            .Where(r => r.CampanhaId == campanhaId)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync();

        if (regras.Count == 0)
            pendencias.Add(new ErroDetalhe("regras", "REGRA_OBRIGATORIA", "Cadastre pelo menos uma regra válida."));

        for (var i = 0; i < regras.Count; i++)
            if (ValidarRegra(regras[i], $"regras[{i}]") is { } erro)
                pendencias.Add(erro);

        return pendencias;
    }

    // Mesmo contrato que o CampanhaRegraService (B18) exige ao salvar e que o MotorDeRegras (B19)
    // precisa para avaliar: uma regra fora dele nunca seria atendida, então barra a publicação.
    private static ErroDetalhe? ValidarRegra(CampanhaRegra regra, string campo)
    {
        try
        {
            return regra.TipoRegra.Codigo switch
            {
                TipoRegraCodigo.ValorMinimo when regra.Valor is not > 0 =>
                    Invalida($"{campo}.valor", "O valor mínimo da regra deve ser maior que zero."),
                TipoRegraCodigo.ItemEspecifico when ConfiguracaoRegra.LerProdutoIds(regra.Configuracao).Count == 0 =>
                    Invalida($"{campo}.produtoIds", "Informe ao menos um produto na regra."),
                TipoRegraCodigo.Categoria when ConfiguracaoRegra.LerCategoriaIds(regra.Configuracao).Count == 0 =>
                    Invalida($"{campo}.categoriaIds", "Informe ao menos uma categoria na regra."),
                var codigo when !TipoRegraCodigo.Todos.Contains(codigo) =>
                    Invalida($"{campo}.tipo", $"O tipo de regra '{codigo}' não é suportado pelo motor de regras."),
                _ => null
            };
        }
        catch (JsonException)
        {
            return Invalida($"{campo}.configuracao", "A configuração da regra não é um JSON válido.");
        }
    }

    private static ErroDetalhe Invalida(string campo, string mensagem) => new(campo, "REGRA_INVALIDA", mensagem);
}
