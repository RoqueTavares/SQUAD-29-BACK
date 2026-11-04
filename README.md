# RSIV — Gestão de Campanhas e Geração de Vouchers

Sistema para criação e gestão de campanhas promocionais que geram vouchers resgatáveis por clientes em compras.

## Como funciona

O RSIV é dividido em dois serviços de negócio dentro de uma única API .NET, ambos acessando o mesmo banco PostgreSQL:

- **Serviço de Campanhas** — cria e gerencia campanhas, define regras de geração/uso de vouchers, controla o fluxo de aprovação antes da publicação.
- **Serviço de Vendas** — registra compras e valida/consome vouchers no momento da transação.

### Fluxo principal

1. Um administrador cria uma **campanha**, associa lojas e canais de venda, e define as **regras** (valor mínimo de compra, produto específico, etc.).
2. A campanha passa por **aprovação**: um gestor analisa e aprova ou rejeita a publicação.
3. Com a campanha ativa, o sistema pode **gerar vouchers** para clientes elegíveis.
4. Na hora da compra, o **Motor de Regras** valida se a transação cumpre as condições da campanha — de forma determinística — e aceita ou rejeita o voucher.
5. Toda mudança de status de voucher é registrada em histórico; operações relevantes são auditadas em log.

## Pré-requisitos

- [Docker](https://www.docker.com/) e Docker Compose
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (apenas para desenvolvimento local sem Docker)

## Rodando com Docker (recomendado)

**1. Clone o repositório e entre na pasta:**

```bash
git clone <url-do-repositorio>
cd SQUAD-29-BACKEND
```

**2. Crie o arquivo de variáveis de ambiente:**

```bash
cp .env.example .env
```

Edite o `.env` e defina uma senha segura para o banco:

```env
POSTGRES_USER=rsiv_user
POSTGRES_PASSWORD=sua_senha_aqui
SEED_ADMIN_EMAIL=admin@rsiv.local
SEED_ADMIN_SENHA=senha_do_admin
```

`SEED_ADMIN_EMAIL` e `SEED_ADMIN_SENHA` criam o primeiro Administrador na subida da API, apenas se a tabela `Usuario` estiver vazia e as migrations já tiverem sido aplicadas. Com ele você faz login em `POST /auth/login` e cadastra os demais usuários em `/usuarios`.

**3. Suba os containers:**

```bash
docker compose up --build
```

Aguarde a mensagem de que o banco está pronto e a API iniciou. Na primeira execução o build pode levar alguns minutos.

**4. Acesse a API:**

- Documentação interativa (OpenAPI): [http://localhost:5000/openapi/v1.json](http://localhost:5000/openapi/v1.json)
- Banco de dados PostgreSQL: `localhost:5432` — banco `rsiv`, usuário e senha conforme seu `.env`

Para parar os containers:

```bash
docker compose down
```

Para parar e remover os dados do banco:

```bash
docker compose down -v
```

## Rodando localmente (sem Docker)

**1. Suba apenas o banco via Docker:**

```bash
docker compose up db
```

**2. Configure a string de conexão:**

Edite [src/RSIV.Api/appsettings.json](src/RSIV.Api/appsettings.json) e ajuste `ConnectionStrings:Default` com o usuário e senha do seu `.env`.

**3. Execute as migrations:**

```bash
dotnet ef database update --project src/RSIV.Infrastructure --startup-project src/RSIV.Api
```

**4. Rode a API:**

```bash
dotnet run --project src/RSIV.Api
```

## Estrutura do projeto

```
src/
├── RSIV.Domain/          # Entidades e interfaces de domínio
├── RSIV.Application/     # Casos de uso (Campanhas e Vendas)
├── RSIV.Infrastructure/  # Acesso ao banco (EF Core + PostgreSQL)
├── RSIV.Api/             # Controllers e configuração da API
└── RSIV.Tests/           # Testes automatizados
```

## Criando migrations

Após alterar entidades no domínio, gere uma nova migration:

```bash
dotnet ef migrations add <NomeDaMigration> \
  --project src/RSIV.Infrastructure \
  --startup-project src/RSIV.Api
```

## Validando as migrations

Com Docker e o .NET 10 SDK instalados, rode:

```bash
./scripts/validar-migrations.sh
```

O script sobe o banco, restaura o `dotnet-ef` fixado em `.config/dotnet-tools.json`, compila a solução, confere se o modelo bate com o snapshot (`migrations has-pending-model-changes`) e aplica, reverte e reaplica as migrations.

## Vendas e vouchers

| Endpoint | O que faz |
|---|---|
| `POST /api/v1/transacoes` | Registra a compra uma única vez por `vendaId`. Com `codigoVoucher`, valida, resgata e aplica o desconto (percentual ou valor, conforme o tipo de benefício da campanha). Voucher rejeitado não impede a compra: a resposta traz `voucher.aceito = false` e os motivos. A resposta traz `valorTotal`, `desconto` e `valorFinal`. Reenvio do mesmo `vendaId` retorna `200` com a transação existente, sem duplicar. |
| `GET /api/v1/transacoes/{id}` | Devolve a compra processada, com itens, valores e resultado do voucher. |
| `GET /api/v1/clientes/{clienteId}/vouchers` | Vouchers do cliente, com `status` (Disponível, Utilizado, Expirado, Cancelado), `page` e `pageSize`. |
| `GET /api/v1/vouchers/{codigo}` | Voucher com campanha de origem, validade e restrições. |
| `POST /api/v1/vouchers/validar` | Pré-checagem do voucher sem resgatá-lo. Recebe cliente, loja, canal, `codigoVoucher`, `valorTotal` e itens opcionais. Retorna `aprovado`, `motivos`, `desconto`, `valorFinal` e o `beneficio` a aplicar. |

A rota de validação de voucher aceita JWT com os papéis `Administrador`/`Gestor`
e `X-Api-Key` com o papel `Aplicacao`.

- O resgate é um `UPDATE` condicional (`WHERE status = 'Disponível'`) na mesma transação do histórico:
  em requisições simultâneas, só uma passa e a outra recebe `409`.
- "Expirado" é calculado na consulta: voucher Disponível com validade vencida aparece como Expirado.
- Depois de gravar a compra, um `BackgroundService` gera um voucher para cada campanha ativa e elegível
  da loja e do canal (`transacao_origem_id + campanha_id` é único, então reprocessar não duplica).
  A fila é em memória: o que estiver pendente se perde se a API cair.
- Dados de exemplo para demonstração: `SEED_DADOS_DEMONSTRACAO=true` (ver [docs/DEMONSTRACAO.md](docs/DEMONSTRACAO.md)).

## Documentação do sistema

- Modelo de dados e regras de negócio: [docs/CONTEXTO_SISTEMA.md](docs/CONTEXTO_SISTEMA.md)
- Resiliência em chamadas de saída: [docs/RESILIENCIA.md](docs/RESILIENCIA.md)
- Decisões arquiteturais (ADRs): [docs/adr/](docs/adr/) (criadas conforme necessário)
