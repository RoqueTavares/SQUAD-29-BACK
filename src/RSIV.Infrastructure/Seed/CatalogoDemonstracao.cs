namespace RSIV.Infrastructure.Seed;

// Catálogo fixo de produtos e categorias usado no checkout simulado e na apresentação (B32).
// O modelo ainda não tem tabelas de produto/categoria: as campanhas apontam para estes ids
// (regras ITEM_ESPECIFICO e CATEGORIA) e o checkout envia os mesmos ids nos itens da compra.
// Se a B20 definir uma origem externa de produtos, este catálogo vira apenas o fallback.
public static class CatalogoDemonstracao
{
    public record CategoriaDemo(Guid Id, string Nome);
    public record ProdutoDemo(Guid Id, string Nome, Guid CategoriaId, decimal Preco);

    public static readonly CategoriaDemo Bebidas = new(Id("c0000000-0000-0000-0000-000000000001"), "Bebidas");
    public static readonly CategoriaDemo Padaria = new(Id("c0000000-0000-0000-0000-000000000002"), "Padaria");
    public static readonly CategoriaDemo Higiene = new(Id("c0000000-0000-0000-0000-000000000003"), "Higiene");

    public static readonly ProdutoDemo CafePremium = new(Id("a0000000-0000-0000-0000-000000000001"), "Café Premium 500g", Bebidas.Id, 32.90m);
    public static readonly ProdutoDemo SucoDeLaranja = new(Id("a0000000-0000-0000-0000-000000000002"), "Suco de Laranja 1L", Bebidas.Id, 9.50m);
    public static readonly ProdutoDemo ChaVerde = new(Id("a0000000-0000-0000-0000-000000000003"), "Chá Verde 20 sachês", Bebidas.Id, 12.00m);
    public static readonly ProdutoDemo PaoFrances = new(Id("a0000000-0000-0000-0000-000000000004"), "Pão Francês (kg)", Padaria.Id, 14.90m);
    public static readonly ProdutoDemo BoloDeCenoura = new(Id("a0000000-0000-0000-0000-000000000005"), "Bolo de Cenoura", Padaria.Id, 18.00m);
    public static readonly ProdutoDemo Sabonete = new(Id("a0000000-0000-0000-0000-000000000006"), "Sabonete", Higiene.Id, 3.50m);
    public static readonly ProdutoDemo Shampoo = new(Id("a0000000-0000-0000-0000-000000000007"), "Shampoo 400ml", Higiene.Id, 21.90m);
    public static readonly ProdutoDemo CremeDental = new(Id("a0000000-0000-0000-0000-000000000008"), "Creme Dental", Higiene.Id, 7.90m);

    public static readonly IReadOnlyList<CategoriaDemo> Categorias = [Bebidas, Padaria, Higiene];

    public static readonly IReadOnlyList<ProdutoDemo> Produtos =
        [CafePremium, SucoDeLaranja, ChaVerde, PaoFrances, BoloDeCenoura, Sabonete, Shampoo, CremeDental];

    private static Guid Id(string valor) => Guid.Parse(valor);
}
