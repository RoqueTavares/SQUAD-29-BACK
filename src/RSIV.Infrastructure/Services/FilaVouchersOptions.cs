namespace RSIV.Infrastructure.Services;

// Configuração da fila de geração de vouchers (seção "Fila" do appsettings).
public class FilaVouchersOptions
{
    public const string Secao = "Fila";

    // Intervalo entre as consultas da tabela de jobs pelo worker.
    public int IntervaloPollingSegundos { get; set; } = 1;

    // Quantidade de jobs pegos por rodada.
    public int LoteTamanho { get; set; } = 20;

    // Após esse número de falhas o job vai para Falhou e deixa de ser tentado.
    public int MaxTentativas { get; set; } = 5;

    // Espera antes da primeira nova tentativa; dobra a cada falha, até EsperaMaximaSegundos.
    public int EsperaBaseSegundos { get; set; } = 5;
    public int EsperaMaximaSegundos { get; set; } = 3600;

    // Tempo que um job fica reservado por um worker. Se o worker cair, o job volta a ser pego após isso.
    public int ConcessaoSegundos { get; set; } = 300;
}
