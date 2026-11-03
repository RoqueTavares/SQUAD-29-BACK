namespace RSIV.Application.Vendas.DTOs;

public record ItemTransacaoRequest(
    Guid ProdutoId,
    Guid? CategoriaId,
    string? Descricao,
    int Quantidade,
    decimal ValorUnitario);

public record RegistrarTransacaoRequest(
    Guid ClienteId,
    Guid LojaId,
    Guid CanalId,
    string? CodigoVoucher,
    List<ItemTransacaoRequest> Itens);

public record MotivoVoucherResponse(string Codigo, string Mensagem);

// Resultado do voucher na compra: aceito (com desconto aplicado) ou rejeitado (com os motivos).
public record VoucherAplicadoResponse(
    string Codigo,
    bool Aceito,
    IReadOnlyList<MotivoVoucherResponse> Motivos);

public record ItemTransacaoResponse(
    Guid ProdutoId,
    Guid? CategoriaId,
    string? Descricao,
    int Quantidade,
    decimal ValorUnitario,
    decimal ValorTotal);

public record TransacaoResponse(
    Guid Id,
    Guid ClienteId,
    Guid LojaId,
    Guid CanalId,
    DateTime DataCompra,
    string Status,
    decimal ValorTotal,
    decimal Desconto,
    decimal ValorFinal,
    VoucherAplicadoResponse? Voucher,
    IReadOnlyList<ItemTransacaoResponse> Itens);
