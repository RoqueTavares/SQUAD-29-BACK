using RSIV.Domain.Campanhas;

namespace RSIV.Tests.Vendas;

public class CalculadoraDescontoTests
{
    [Theory]
    [InlineData("PERCENTUAL", 10, 200, 20)]
    [InlineData("PERCENTUAL", 5, 99.99, 5.00)]       // 4,9995 arredonda para 5,00
    [InlineData("percentual", 10, 50, 5)]            // não diferencia maiúsculas
    [InlineData("PERCENTUAL", 150, 80, 80)]          // nunca passa do total
    [InlineData("MONETARIO", 15, 100, 15)]
    [InlineData("MONETARIO", 500, 100, 100)]         // valor fixo maior que a compra: limita ao total
    public void Calcula_o_desconto_conforme_o_tipo_de_beneficio(string unidade, double beneficio, double total, double esperado)
    {
        var desconto = CalculadoraDesconto.Calcular(unidade, (decimal)beneficio, (decimal)total);

        Assert.Equal((decimal)esperado, desconto);
    }

    [Theory]
    [InlineData("PERCENTUAL", 20, 80, 200, 16)]        // compra pequena: o teto não interfere
    [InlineData("PERCENTUAL", 20, 8000, 200, 200)]     // 20% de 8.000 = 1.600, limitado a 200
    [InlineData("MONETARIO", 500, 8000, 300, 300)]     // valor fixo também respeita o teto
    [InlineData("PERCENTUAL", 20, 8000, 0, 1600)]      // teto zerado/ausente = sem limite
    public void Limita_o_desconto_ao_valor_maximo_da_campanha(string unidade, double beneficio, double total, double teto, double esperado)
    {
        var desconto = CalculadoraDesconto.Calcular(unidade, (decimal)beneficio, (decimal)total, (decimal)teto);

        Assert.Equal((decimal)esperado, desconto);
    }

    [Theory]
    [InlineData("PONTOS", 10, 100)]
    [InlineData("UNIDADE", 1, 100)]
    [InlineData(null, 10, 100)]
    [InlineData("PERCENTUAL", 0, 100)]
    [InlineData("PERCENTUAL", -10, 100)]
    [InlineData("MONETARIO", 15, 0)]
    public void Nao_gera_desconto_para_tipos_sem_efeito_monetario_ou_valores_invalidos(string? unidade, double beneficio, double total)
    {
        Assert.Equal(0m, CalculadoraDesconto.Calcular(unidade, (decimal)beneficio, (decimal)total));
    }

    [Fact]
    public void Sem_valor_de_beneficio_nao_gera_desconto()
    {
        Assert.Equal(0m, CalculadoraDesconto.Calcular("PERCENTUAL", null, 100m));
    }
}
