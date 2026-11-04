# Demonstração — dados de exemplo e roteiro (B32)

O seed de demonstração serve ao checkout simulado e à apresentação. É **idempotente** e fica
desligado por padrão.

## Ligando

No `.env`:

```
SEED_DADOS_DEMONSTRACAO=true
SEED_ADMIN_EMAIL=admin@rsiv.local
SEED_ADMIN_SENHA=<uma senha sua, mínimo 8 caracteres>
```

Depois `docker compose up --build`. O seed roda na subida da API, depois das migrations
(se houver migration pendente, ele avisa no log e não cria nada). Fora do Docker, use
`Seed__DadosDemonstracao=true`.

## O que é criado

| Item | Detalhe |
|---|---|
| Clientes (4) | Ana Souza `52998224725`, Bruno Lima `11144477735`, Carla Mendes `39053344705`, Diego Rocha `16899535009` (CPFs de exemplo com dígitos válidos) |
| Lojas (2) | Loja Centro `d0000000-0000-0000-0000-000000000011`, Loja Shopping `…0012` |
| Canais (3) | Loja física `…0021`, App `…0022`, Site `…0023` |
| Campanhas (3) | Já publicadas (situação derivada **Ativa**), nas 2 lojas e 3 canais, por 90 dias |
| Vouchers da Ana (5) | `DEMO-DESC10`, `DEMO-CAFE15`, `DEMO-BEB05` (Disponíveis), `DEMO-EXPIRADO` (Disponível no banco, aparece como **Expirado**), `DEMO-USADO` (Utilizado) |

Os IDs fixos estão em `DadosDemonstracaoSeeder` (clientes `d0000000-…-0031` a `…0034`).
Os tipos de benefício e de regra são reaproveitados se já existirem; senão, são criados.

### Campanhas

| Campanha | Regra | Benefício | Restrições |
|---|---|---|---|
| 10% em compras acima de R$ 100 | `VALOR_MINIMO` 100 | 10% | valor mínimo 100, até 3 usos por cliente |
| R$ 15 de desconto no Café Premium | `ITEM_ESPECIFICO` (Café Premium) | R$ 15 | 1 uso por cliente |
| 5% em Bebidas | `CATEGORIA` (Bebidas) | 5% | — |

### Catálogo (produtos e categorias)

O modelo ainda não tem tabelas de produto e categoria. As regras apontam para os IDs abaixo,
e o checkout envia os mesmos IDs nos itens (`produtoId`, `categoriaId`). Se a B20 definir uma
origem externa, este catálogo (`CatalogoDemonstracao`) vira apenas o fallback.

| Categoria | ID |
|---|---|
| Bebidas | `c0000000-0000-0000-0000-000000000001` |
| Padaria | `c0000000-0000-0000-0000-000000000002` |
| Higiene | `c0000000-0000-0000-0000-000000000003` |

| Produto | Categoria | Preço | ID |
|---|---|---|---|
| Café Premium 500g | Bebidas | 32,90 | `a0000000-0000-0000-0000-000000000001` |
| Suco de Laranja 1L | Bebidas | 9,50 | `…0002` |
| Chá Verde 20 sachês | Bebidas | 12,00 | `…0003` |
| Pão Francês (kg) | Padaria | 14,90 | `…0004` |
| Bolo de Cenoura | Padaria | 18,00 | `…0005` |
| Sabonete | Higiene | 3,50 | `…0006` |
| Shampoo 400ml | Higiene | 21,90 | `…0007` |
| Creme Dental | Higiene | 7,90 | `…0008` |

## Roteiro

Os endpoints exigem login (cookie HttpOnly ou `Authorization: Bearer`).

```bash
# 1. Login (guarda o cookie)
curl -c cj -H 'Content-Type: application/json' \
  -d '{"email":"admin@rsiv.local","senha":"<sua senha>"}' http://localhost:5000/api/v1/auth/login

# 2. Vouchers da Ana (note DEMO-EXPIRADO como "Expirado")
curl -b cj 'http://localhost:5000/api/v1/clientes/d0000000-0000-0000-0000-000000000031/vouchers'
curl -b cj 'http://localhost:5000/api/v1/clientes/d0000000-0000-0000-0000-000000000031/vouchers?status=expirado'

# 3. Detalhe do voucher: campanha de origem, validade e restrições
curl -b cj http://localhost:5000/api/v1/vouchers/DEMO-CAFE15

# 3b. Pré-checagem do voucher (não consome): 1 Café Premium + 2 Sucos, canal App, Loja Centro
curl -b cj -H 'Content-Type: application/json' -X POST http://localhost:5000/api/v1/vouchers/validar -d '{
  "clienteId":"d0000000-0000-0000-0000-000000000031",
  "lojaId":"d0000000-0000-0000-0000-000000000011",
  "canalId":"d0000000-0000-0000-0000-000000000022",
  "codigoVoucher":"DEMO-CAFE15",
  "valorTotal": 51.90,
  "itens":[
    {"produtoId":"a0000000-0000-0000-0000-000000000001","categoriaId":"c0000000-0000-0000-0000-000000000001","quantidade":1,"valorUnitario":32.90},
    {"produtoId":"a0000000-0000-0000-0000-000000000002","categoriaId":"c0000000-0000-0000-0000-000000000001","quantidade":2,"valorUnitario":9.50}
  ]}'
# -> 200, aprovado = true, desconto = 15.00, valorFinal = 36.90; o voucher continua Disponível

# 4. Compra usando o voucher: 1 Café Premium + 2 Sucos, canal App, Loja Centro
curl -b cj -H 'Content-Type: application/json' -X POST http://localhost:5000/api/v1/transacoes -d '{
  "clienteId":"d0000000-0000-0000-0000-000000000031",
  "vendaId":"e0000000-0000-0000-0000-000000000001",
  "lojaId":"d0000000-0000-0000-0000-000000000011",
  "canalId":"d0000000-0000-0000-0000-000000000022",
  "codigoVoucher":"DEMO-CAFE15",
  "valorTotal": 51.90,
  "itens":[
    {"produtoId":"a0000000-0000-0000-0000-000000000001","categoriaId":"c0000000-0000-0000-0000-000000000001","quantidade":1,"valorUnitario":32.90},
    {"produtoId":"a0000000-0000-0000-0000-000000000002","categoriaId":"c0000000-0000-0000-0000-000000000001","quantidade":2,"valorUnitario":9.50}
  ]}'
# -> 201, valorTotal 51.90, desconto 15.00, valorFinal 36.90, voucher.aceito = true

# 5. Repetir a mesma compra (mesmo vendaId) -> 200 com a transação já gravada, sem duplicar.
#    Para testar o reuso do voucher, use outro vendaId -> 201, aceito = false (VOUCHER_JA_UTILIZADO).
# 6. Com "codigoVoucher":"DEMO-EXPIRADO" e outro vendaId -> 201, aceito = false (VOUCHER_EXPIRADO), sem desconto

# 7. Geração automática: depois da compra do passo 4 a Ana ganha vouchers novos
#    (campanhas de item e de categoria; a de valor mínimo não, pois 51,90 < 100)
curl -b cj 'http://localhost:5000/api/v1/clientes/d0000000-0000-0000-0000-000000000031/vouchers'
```

## Verificando a concorrência do resgate (B28)

O teste automatizado usa o provedor InMemory, que não reproduz corrida entre requisições.
Para ver "uma passa e a outra recebe 409" no PostgreSQL, dispare duas compras ao mesmo tempo
com o mesmo voucher (o seed deixa `DEMO-DESC10` disponível; precisa de compra ≥ R$ 100):

```bash
cat > compra.json <<'JSON'
{"clienteId":"d0000000-0000-0000-0000-000000000031",
 "vendaId":"e0000000-0000-0000-0000-000000000001",
 "lojaId":"d0000000-0000-0000-0000-000000000011",
 "canalId":"d0000000-0000-0000-0000-000000000022",
 "codigoVoucher":"DEMO-DESC10",
 "valorTotal":149.00,
 "itens":[{"produtoId":"a0000000-0000-0000-0000-000000000004","categoriaId":"c0000000-0000-0000-0000-000000000002","quantidade":10,"valorUnitario":14.90}]}
JSON
# Duas compras distintas com o mesmo voucher precisam de vendaId diferentes;
# com o mesmo vendaId a segunda seria idempotente (200), não uma nova compra.
cp compra.json compra-1.json
cp compra.json compra-2.json
sed -i 's/e0000000-0000-0000-0000-000000000001/e0000000-0000-0000-0000-000000000002/' compra-2.json
seq 2 | xargs -P2 -I{} curl -s -o /dev/null -w '%{http_code}\n' -b cj \
  -H 'Content-Type: application/json' -X POST http://localhost:5000/api/v1/transacoes -d @compra-{}.json
```

Esperado: um `201` com `voucher.aceito = true` e um `409` (`VOUCHER_JA_UTILIZADO`). Se as duas
requisições passarem pela validação antes de qualquer resgate, só uma consegue o `UPDATE ... WHERE
status = 'Disponível'`; a outra afeta 0 linhas, a transação do banco é desfeita (a compra dela
não é gravada) e ela recebe 409. Se uma terminar antes da outra começar, a segunda é rejeitada
na validação (`201` com `aceito = false`). Rode algumas vezes, ou repita o voucher com
`xargs -P8`, para ver a corrida.
