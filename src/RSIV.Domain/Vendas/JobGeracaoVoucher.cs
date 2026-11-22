namespace RSIV.Domain.Vendas;

// B30 — job durável que pede a geração dos vouchers de uma compra.
// Fica na mesma gravação da compra; o worker o processa com nova tentativa e registra a falha.
public class JobGeracaoVoucher : ITenantScoped
{
    public Guid TenantId { get; set; }

    public Guid Id { get; set; }
    public Guid TransacaoId { get; set; }
    public StatusJobGeracao Status { get; set; }
    public int Tentativas { get; set; }

    // Incrementado a cada reivindicação; usado como token de concorrência.
    public int Versao { get; set; }

    // Quando o job pode ser processado (agora na criação; no futuro após falha, com espera crescente).
    // Para um job em Processando, é o fim da concessão: se passar, outro worker pode retomar.
    public DateTime ProximaTentativaEm { get; set; }
    public string? UltimoErro { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime? ConcluidoEm { get; set; }

    public TransacaoCompra Transacao { get; set; } = null!;
}
