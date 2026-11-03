using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Campanhas.Avaliadores;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Tests.Vendas;

public record Cenario(Guid ClienteId, Guid LojaId, Guid CanalId, Guid CampanhaId, Guid GrupoId, Guid TipoBeneficioId);

// Monta o mínimo de dados para exercitar resgate, validação, compra e geração de vouchers.
public static class CenarioVendas
{
    public static AppDbContext NovoBanco() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"vendas-{Guid.NewGuid()}")
        .Options);

    public static MotorDeRegras NovoMotor() =>
        new([new AvaliadorValorMinimo(), new AvaliadorItemEspecifico(), new AvaliadorCategoria()]);

    public static async Task<Cenario> SemearAsync(
        AppDbContext db,
        string unidadeValor = "PERCENTUAL",
        decimal valorBeneficio = 10m,
        decimal? valorMinimoDaRegra = null,
        bool publicada = true,
        int inicioEmDias = -1,
        int fimEmDias = 30)
    {
        var agora = DateTime.UtcNow;
        var grupo = new GrupoLojas { Id = Guid.NewGuid(), Nome = "Grupo", CreatedAt = agora };
        var loja = new Loja { Id = Guid.NewGuid(), GrupoId = grupo.Id, Nome = "Loja", Status = "Ativo", CreatedAt = agora };
        var canal = new Canal { Id = Guid.NewGuid(), Nome = "App", Status = "Ativo", CreatedAt = agora };
        var cliente = new Cliente
        {
            Id = Guid.NewGuid(),
            Cpf = Random.Shared.NextInt64(10_000_000_000, 99_999_999_999).ToString(),
            Nome = "Cliente",
            CreatedAt = agora
        };
        var tipo = new TipoBeneficio
        {
            Id = Guid.NewGuid(), Codigo = $"T-{Guid.NewGuid():N}", Nome = "Desconto",
            UnidadeValor = unidadeValor, CreatedAt = agora
        };

        db.AddRange(grupo, loja, canal, cliente, tipo);

        var campanha = NovaCampanha(grupo.Id, tipo, valorBeneficio, publicada, inicioEmDias, fimEmDias, loja.Id, canal.Id);
        if (valorMinimoDaRegra is { } minimo)
            campanha.Regras.Add(RegraValorMinimo(campanha.Id, minimo));

        db.Campanhas.Add(campanha);
        await db.SaveChangesAsync();

        return new Cenario(cliente.Id, loja.Id, canal.Id, campanha.Id, grupo.Id, tipo.Id);
    }

    // Outra campanha no mesmo grupo/loja/canal do cenário (para testar mais de uma elegível).
    public static async Task<Guid> SemearCampanhaAdicionalAsync(
        AppDbContext db, Cenario cenario, Func<Campanha, Campanha>? ajustar = null)
    {
        var campanha = NovaCampanha(cenario.GrupoId, new TipoBeneficio { Id = cenario.TipoBeneficioId }, 5m,
            publicada: true, inicioEmDias: -1, fimEmDias: 30, cenario.LojaId, cenario.CanalId);
        campanha = ajustar?.Invoke(campanha) ?? campanha;
        db.Campanhas.Add(campanha);
        await db.SaveChangesAsync();
        return campanha.Id;
    }

    public static CampanhaRegra RegraValorMinimo(Guid campanhaId, decimal minimo) => new()
    {
        Id = Guid.NewGuid(),
        CampanhaId = campanhaId,
        Valor = minimo,
        CreatedAt = DateTime.UtcNow,
        TipoRegra = new TipoRegra
        {
            Id = Guid.NewGuid(), Codigo = TipoRegraCodigo.ValorMinimo, Nome = "Valor mínimo", CreatedAt = DateTime.UtcNow
        }
    };

    public static async Task<Guid> SemearVoucherAsync(
        AppDbContext db,
        Cenario cenario,
        string codigo,
        string status = StatusVoucher.Disponivel,
        DateTime? validade = null,
        Guid? clienteId = null,
        Guid? campanhaId = null)
    {
        var agora = DateTime.UtcNow;
        var voucher = new Voucher
        {
            Id = Guid.NewGuid(),
            Codigo = codigo,
            CampanhaId = campanhaId ?? cenario.CampanhaId,
            ClienteId = clienteId ?? cenario.ClienteId,
            Status = status,
            DataGeracao = agora.AddMinutes(-5),
            DataValidade = validade ?? agora.AddDays(10),
            CreatedAt = agora
        };
        db.Vouchers.Add(voucher);
        await db.SaveChangesAsync();
        return voucher.Id;
    }

    public static async Task<Guid> SemearTransacaoAsync(
        AppDbContext db, Cenario cenario, decimal valorTotal, params (Guid ProdutoId, Guid? CategoriaId, int Quantidade, decimal Valor)[] itens)
    {
        var agora = DateTime.UtcNow;
        var transacao = new TransacaoCompra
        {
            Id = Guid.NewGuid(),
            ClienteId = cenario.ClienteId,
            LojaId = cenario.LojaId,
            CanalId = cenario.CanalId,
            ValorTotal = valorTotal,
            Status = StatusTransacao.Concluida,
            VendaId = Guid.NewGuid(),
            ResultadoVoucher = ResultadosVoucher.SemVoucher,
            DataCompra = agora,
            CreatedAt = agora
        };
        foreach (var i in itens)
            transacao.Itens.Add(new TransacaoItem
            {
                Id = Guid.NewGuid(), TransacaoId = transacao.Id, ProdutoId = i.ProdutoId, CategoriaId = i.CategoriaId,
                Quantidade = i.Quantidade, ValorUnitario = i.Valor, ValorTotal = i.Quantidade * i.Valor
            });

        db.TransacoesCompra.Add(transacao);
        await db.SaveChangesAsync();
        return transacao.Id;
    }

    private static Campanha NovaCampanha(
        Guid grupoId, TipoBeneficio tipo, decimal valorBeneficio, bool publicada,
        int inicioEmDias, int fimEmDias, Guid lojaId, Guid canalId)
    {
        var agora = DateTime.UtcNow;
        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = $"Campanha {Guid.NewGuid():N}",
            GrupoId = grupoId,
            TipoBeneficioId = tipo.Id,
            ValorBeneficio = valorBeneficio,
            DataInicio = agora.Date.AddDays(inicioEmDias),
            DataFim = agora.Date.AddDays(fimEmDias),
            Status = publicada ? StatusCampanha.Aprovada : StatusCampanha.AguardandoAnalise,
            DataPublicacao = publicada ? agora : null,
            CreatedAt = agora
        };
        campanha.Lojas.Add(new CampanhaLoja { CampanhaId = campanha.Id, LojaId = lojaId });
        campanha.Canais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = canalId });
        return campanha;
    }
}
