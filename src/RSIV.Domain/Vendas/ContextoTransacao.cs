namespace RSIV.Domain.Vendas;

// Item de uma compra, montado a partir dos insumos recebidos pelo Serviço de
// Vendas. Carrega produto e categoria para que os avaliadores de regra consigam
// decidir a elegibilidade sem consultar o banco.
public record ItemTransacao(
    Guid ProdutoId,
    Guid? CategoriaId,
    int Quantidade,
    decimal ValorUnitario);

// Pacote de dados de uma compra entregue ao MotorDeRegras.
public record ContextoTransacao(
    Guid ClienteId,
    Guid VendaId,
    decimal ValorTotal,
    IReadOnlyList<ItemTransacao> Itens);
