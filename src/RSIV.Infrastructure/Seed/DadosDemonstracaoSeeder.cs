using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Seed;

// B32 — dados de exemplo para o checkout simulado e para a apresentação.
// Só roda com Seed:DadosDemonstracao=true e é idempotente: pode subir a API várias vezes.
public static class DadosDemonstracaoSeeder
{
    public const string ChaveConfiguracao = "Seed:DadosDemonstracao";

    public static readonly Guid GrupoId = Guid.Parse("d0000000-0000-0000-0000-000000000001");
    public static readonly Guid LojaCentroId = Guid.Parse("d0000000-0000-0000-0000-000000000011");
    public static readonly Guid LojaShoppingId = Guid.Parse("d0000000-0000-0000-0000-000000000012");
    public static readonly Guid CanalLojaFisicaId = Guid.Parse("d0000000-0000-0000-0000-000000000021");
    public static readonly Guid CanalAppId = Guid.Parse("d0000000-0000-0000-0000-000000000022");
    public static readonly Guid CanalSiteId = Guid.Parse("d0000000-0000-0000-0000-000000000023");

    public static readonly Guid ClienteAnaId = Guid.Parse("d0000000-0000-0000-0000-000000000031");
    public static readonly Guid ClienteBrunoId = Guid.Parse("d0000000-0000-0000-0000-000000000032");
    public static readonly Guid ClienteCarlaId = Guid.Parse("d0000000-0000-0000-0000-000000000033");
    public static readonly Guid ClienteDiegoId = Guid.Parse("d0000000-0000-0000-0000-000000000034");

    public static readonly Guid CampanhaValorMinimoId = Guid.Parse("d0000000-0000-0000-0000-000000000041");
    public static readonly Guid CampanhaItemId = Guid.Parse("d0000000-0000-0000-0000-000000000042");
    public static readonly Guid CampanhaCategoriaId = Guid.Parse("d0000000-0000-0000-0000-000000000043");

    // Vouchers prontos para a Ana: permitem demonstrar o resgate sem precisar fazer uma compra antes.
    public const string CodigoValorMinimo = "DEMO-DESC10";
    public const string CodigoItem = "DEMO-CAFE15";
    public const string CodigoCategoria = "DEMO-BEB05";
    public const string CodigoExpirado = "DEMO-EXPIRADO";
    public const string CodigoUtilizado = "DEMO-USADO";

    private const string PrefixoCodigoDemo = "DEMO-";
    private const string CodigoTipoPercentual = "DESCONTO_PERCENTUAL";
    private const string CodigoTipoValor = "DESCONTO_VALOR";

    public static async Task ExecutarAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        if (!bool.TryParse(config[ChaveConfiguracao], out var habilitado) || !habilitado)
            return;

        if (db.Database.IsRelational() && (await db.Database.GetPendingMigrationsAsync()).Any())
        {
            logger.LogWarning("Dados de demonstração não criados: existem migrations pendentes. Rode 'dotnet ef database update' e reinicie a API.");
            return;
        }

        // Banco que já tem campanhas (seed manual/SQL ou dados reais) ou vouchers DEMO-* não recebe a demonstração:
        // evita duplicar códigos únicos e misturar dados fictícios com dados do time.
        if (await db.Campanhas.AnyAsync() || await db.Vouchers.AnyAsync(v => v.Codigo.StartsWith(PrefixoCodigoDemo)))
        {
            logger.LogInformation("Dados de demonstração não criados: o banco já possui campanhas ou vouchers DEMO-*.");
            return;
        }

        var agora = DateTime.UtcNow;

        SemearEstruturaComercial(db, agora);
        await SemearClientesAsync(db, agora);
        var (tipoPercentual, tipoValor) = await SemearTiposDeBeneficioAsync(db, agora);
        var tiposRegra = await SemearTiposDeRegraAsync(db, agora);
        await db.SaveChangesAsync();

        SemearCampanhas(db, agora, tipoPercentual, tipoValor, tiposRegra);
        await db.SaveChangesAsync();

        SemearVouchers(db, agora);
        await db.SaveChangesAsync();

        logger.LogInformation("Dados de demonstração criados (clientes, lojas, canais e 3 campanhas publicadas).");
    }

    private static void SemearEstruturaComercial(AppDbContext db, DateTime agora)
    {
        if (!db.GruposLojas.Any(g => g.Id == GrupoId))
            db.GruposLojas.Add(new GrupoLojas { Id = GrupoId, Nome = "Grupo Demonstração", CreatedAt = agora, UpdatedAt = agora });

        AdicionarLoja(db, LojaCentroId, "Loja Centro (demo)", "11222333000181", agora);
        AdicionarLoja(db, LojaShoppingId, "Loja Shopping (demo)", "44555666000181", agora);

        AdicionarCanal(db, CanalLojaFisicaId, "Loja física (demo)", agora);
        AdicionarCanal(db, CanalAppId, "App (demo)", agora);
        AdicionarCanal(db, CanalSiteId, "Site (demo)", agora);
    }

    private static void AdicionarLoja(AppDbContext db, Guid id, string nome, string cnpj, DateTime agora)
    {
        if (db.Lojas.Any(l => l.Id == id || l.Cnpj == cnpj)) return;
        db.Lojas.Add(new Loja { Id = id, GrupoId = GrupoId, Nome = nome, Cnpj = cnpj, Status = "Ativo", CreatedAt = agora, UpdatedAt = agora });
    }

    private static void AdicionarCanal(AppDbContext db, Guid id, string nome, DateTime agora)
    {
        if (db.Canais.Any(c => c.Id == id)) return;
        db.Canais.Add(new Canal { Id = id, Nome = nome, Status = "Ativo", CreatedAt = agora, UpdatedAt = agora });
    }

    private static async Task SemearClientesAsync(AppDbContext db, DateTime agora)
    {
        // CPFs com dígitos verificadores válidos, mas de exemplo.
        var clientes = new (Guid Id, string Cpf, string Nome)[]
        {
            (ClienteAnaId, "52998224725", "Ana Souza"),
            (ClienteBrunoId, "11144477735", "Bruno Lima"),
            (ClienteCarlaId, "39053344705", "Carla Mendes"),
            (ClienteDiegoId, "16899535009", "Diego Rocha")
        };

        foreach (var (id, cpf, nome) in clientes)
        {
            if (await db.Clientes.AnyAsync(c => c.Id == id || c.Cpf == cpf)) continue;
            db.Clientes.Add(new Cliente { Id = id, Cpf = cpf, Nome = nome, CreatedAt = agora, UpdatedAt = agora });
        }
    }

    // Reaproveita tipos já cadastrados pelo time (mesma unidade_valor) antes de criar os de demonstração.
    private static async Task<(TipoBeneficio Percentual, TipoBeneficio Valor)> SemearTiposDeBeneficioAsync(AppDbContext db, DateTime agora)
    {
        var percentual = await db.TiposBeneficio.FirstOrDefaultAsync(t => t.Ativo && t.UnidadeValor == CalculadoraDesconto.Percentual)
            ?? Adicionar(db, new TipoBeneficio
            {
                Id = Guid.NewGuid(), Codigo = CodigoTipoPercentual, Nome = "Desconto percentual",
                UnidadeValor = CalculadoraDesconto.Percentual, Ativo = true, CreatedAt = agora, UpdatedAt = agora
            });

        var valor = await db.TiposBeneficio.FirstOrDefaultAsync(t => t.Ativo && t.UnidadeValor == CalculadoraDesconto.Monetario)
            ?? Adicionar(db, new TipoBeneficio
            {
                Id = Guid.NewGuid(), Codigo = CodigoTipoValor, Nome = "Desconto em valor",
                UnidadeValor = CalculadoraDesconto.Monetario, Ativo = true, CreatedAt = agora, UpdatedAt = agora
            });

        return (percentual, valor);
    }

    private static async Task<Dictionary<string, TipoRegra>> SemearTiposDeRegraAsync(AppDbContext db, DateTime agora)
    {
        var nomes = new Dictionary<string, string>
        {
            [TipoRegraCodigo.ValorMinimo] = "Valor mínimo de compra",
            [TipoRegraCodigo.ItemEspecifico] = "Item específico",
            [TipoRegraCodigo.Categoria] = "Categoria"
        };

        var resultado = new Dictionary<string, TipoRegra>();
        foreach (var (codigo, nome) in nomes)
        {
            resultado[codigo] = await db.TiposRegra.FirstOrDefaultAsync(t => t.Codigo == codigo)
                ?? Adicionar(db, new TipoRegra
                {
                    Id = Guid.NewGuid(), Codigo = codigo, Nome = nome, Ativo = true, CreatedAt = agora, UpdatedAt = agora
                });
        }

        return resultado;
    }

    private static T Adicionar<T>(AppDbContext db, T entidade) where T : class
    {
        db.Add(entidade);
        return entidade;
    }

    private static void SemearCampanhas(
        AppDbContext db,
        DateTime agora,
        TipoBeneficio percentual,
        TipoBeneficio valor,
        Dictionary<string, TipoRegra> tiposRegra)
    {
        var inicio = agora.Date.AddDays(-1);
        var fim = agora.Date.AddDays(90);

        // 1) Valor mínimo: 10% em compras a partir de R$ 100.
        var valorMinimo = NovaCampanha(CampanhaValorMinimoId, "Demo: 10% em compras acima de R$ 100", percentual, 10m, inicio, fim, agora);
        valorMinimo.Regras.Add(NovaRegra(valorMinimo.Id, tiposRegra[TipoRegraCodigo.ValorMinimo], agora, valor: 100m, descricao: "Compra de no mínimo R$ 100"));
        valorMinimo.Restricao = new RestricaoCampanha { Id = Guid.NewGuid(), CampanhaId = valorMinimo.Id, ValorMinimo = 100m, LimiteUsoCliente = 3 };

        // 2) Item específico: R$ 15 de desconto levando o Café Premium.
        var item = NovaCampanha(CampanhaItemId, "Demo: R$ 15 de desconto no Café Premium", valor, 15m, inicio, fim, agora);
        item.Regras.Add(NovaRegra(item.Id, tiposRegra[TipoRegraCodigo.ItemEspecifico], agora,
            configuracao: ConfiguracaoRegra.SerializarProdutoIds([CatalogoDemonstracao.CafePremium.Id]),
            descricao: "Compra com Café Premium 500g"));
        item.Restricao = new RestricaoCampanha { Id = Guid.NewGuid(), CampanhaId = item.Id, LimiteUsoCliente = 1 };

        // 3) Categoria: 5% em qualquer compra com item de Bebidas.
        var categoria = NovaCampanha(CampanhaCategoriaId, "Demo: 5% em Bebidas", percentual, 5m, inicio, fim, agora);
        categoria.Regras.Add(NovaRegra(categoria.Id, tiposRegra[TipoRegraCodigo.Categoria], agora,
            configuracao: ConfiguracaoRegra.SerializarCategoriaIds([CatalogoDemonstracao.Bebidas.Id]),
            descricao: "Compra com item da categoria Bebidas"));

        foreach (var campanha in new[] { valorMinimo, item, categoria })
        {
            campanha.Lojas.Add(new CampanhaLoja { CampanhaId = campanha.Id, LojaId = LojaCentroId });
            campanha.Lojas.Add(new CampanhaLoja { CampanhaId = campanha.Id, LojaId = LojaShoppingId });
            campanha.Canais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = CanalLojaFisicaId });
            campanha.Canais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = CanalAppId });
            campanha.Canais.Add(new CampanhaCanal { CampanhaId = campanha.Id, CanalId = CanalSiteId });
            db.Campanhas.Add(campanha);
        }
    }

    private static Campanha NovaCampanha(
        Guid id, string nome, TipoBeneficio tipo, decimal valorBeneficio, DateTime inicio, DateTime fim, DateTime agora) => new()
    {
        Id = id,
        Nome = nome,
        Descricao = "Campanha de demonstração.",
        GrupoId = GrupoId,
        TipoBeneficioId = tipo.Id,
        ValorBeneficio = valorBeneficio,
        DataInicio = inicio,
        DataFim = fim,
        // Já publicada: situação derivada Ativa (B22). Não passa pelo fluxo de aprovação.
        Status = StatusCampanha.Aprovada,
        DataDecisao = agora,
        DataPublicacao = agora,
        CreatedAt = agora,
        UpdatedAt = agora
    };

    private static CampanhaRegra NovaRegra(
        Guid campanhaId, TipoRegra tipo, DateTime agora,
        decimal? valor = null, string? configuracao = null, string? descricao = null) => new()
    {
        Id = Guid.NewGuid(),
        CampanhaId = campanhaId,
        TipoRegraId = tipo.Id,
        Valor = valor,
        Configuracao = configuracao,
        Descricao = descricao,
        CreatedAt = agora,
        UpdatedAt = agora
    };

    private static void SemearVouchers(AppDbContext db, DateTime agora)
    {
        AdicionarVoucher(db, CodigoValorMinimo, CampanhaValorMinimoId, StatusVoucher.Disponivel, agora, agora.Date.AddDays(90).AddDays(1).AddTicks(-1));
        AdicionarVoucher(db, CodigoItem, CampanhaItemId, StatusVoucher.Disponivel, agora, agora.Date.AddDays(90).AddDays(1).AddTicks(-1));
        AdicionarVoucher(db, CodigoCategoria, CampanhaCategoriaId, StatusVoucher.Disponivel, agora, agora.Date.AddDays(90).AddDays(1).AddTicks(-1));

        // Para mostrar o status derivado Expirado: continua "Disponível" no banco, com validade vencida.
        AdicionarVoucher(db, CodigoExpirado, CampanhaCategoriaId, StatusVoucher.Disponivel, agora.AddDays(-30), agora.AddDays(-1));

        AdicionarVoucher(db, CodigoUtilizado, CampanhaValorMinimoId, StatusVoucher.Utilizado, agora.AddDays(-10), agora.AddDays(30), utilizadoEm: agora.AddDays(-2));
    }

    private static void AdicionarVoucher(
        AppDbContext db, string codigo, Guid campanhaId, string status, DateTime geradoEm, DateTime validade, DateTime? utilizadoEm = null)
    {
        if (db.Vouchers.Any(v => v.Codigo == codigo)) return;

        var voucher = new Voucher
        {
            Id = Guid.NewGuid(),
            Codigo = codigo,
            CampanhaId = campanhaId,
            ClienteId = ClienteAnaId,
            Status = status,
            DataGeracao = geradoEm,
            DataValidade = DateTime.SpecifyKind(validade, DateTimeKind.Utc),
            DataUtilizacao = utilizadoEm,
            CreatedAt = geradoEm,
            UpdatedAt = utilizadoEm ?? geradoEm
        };
        db.Vouchers.Add(voucher);

        db.VouchersHistorico.Add(new VoucherHistorico
        {
            Id = Guid.NewGuid(), VoucherId = voucher.Id, StatusAnterior = null,
            StatusNovo = StatusVoucher.Disponivel, DataAlteracao = geradoEm, Observacao = "Gerado (dados de demonstração)."
        });

        if (utilizadoEm is not null)
            db.VouchersHistorico.Add(new VoucherHistorico
            {
                Id = Guid.NewGuid(), VoucherId = voucher.Id, StatusAnterior = StatusVoucher.Disponivel,
                StatusNovo = StatusVoucher.Utilizado, DataAlteracao = utilizadoEm.Value, Observacao = "Resgatado (dados de demonstração)."
            });
    }
}
