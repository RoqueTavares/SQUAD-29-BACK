using RSIV.Domain.Campanhas;

namespace RSIV.Tests.Vendas;

public class StatusVoucherTests
{
    private static readonly DateTime Agora = new(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Disponivel_com_validade_vencida_aparece_como_expirado()
    {
        Assert.Equal(StatusVoucher.Expirado, StatusVoucher.Derivar(StatusVoucher.Disponivel, Agora.AddSeconds(-1), Agora));
    }

    [Theory]
    [InlineData(StatusVoucher.Disponivel, 1)]
    [InlineData(StatusVoucher.Disponivel, null)]
    public void Disponivel_dentro_da_validade_ou_sem_validade_continua_disponivel(string status, int? diasAFrente)
    {
        DateTime? validade = diasAFrente is { } d ? Agora.AddDays(d) : null;

        Assert.Equal(StatusVoucher.Disponivel, StatusVoucher.Derivar(status, validade, Agora));
    }

    [Theory]
    [InlineData(StatusVoucher.Utilizado)]
    [InlineData(StatusVoucher.Cancelado)]
    public void Outros_status_nao_sao_alterados_pela_validade(string status)
    {
        Assert.Equal(status, StatusVoucher.Derivar(status, Agora.AddDays(-30), Agora));
    }

    [Theory]
    [InlineData("disponivel", StatusVoucher.Disponivel)]
    [InlineData("Disponível", StatusVoucher.Disponivel)]
    [InlineData(" EXPIRADO ", StatusVoucher.Expirado)]
    [InlineData("utilizado", StatusVoucher.Utilizado)]
    public void Normaliza_o_filtro_de_status_ignorando_acento_e_caixa(string entrada, string esperado)
    {
        Assert.True(StatusVoucher.TryNormalizar(entrada, out var status));
        Assert.Equal(esperado, status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("qualquer")]
    public void Rejeita_status_desconhecido(string? entrada)
    {
        Assert.False(StatusVoucher.TryNormalizar(entrada, out _));
    }
}
