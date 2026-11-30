# RSIV — Gestão de Campanhas e Geração de Vouchers

Sistema para criação e gestão de campanhas promocionais que geram vouchers resgatáveis por clientes em compras.

Este repositório é a **API (back-end, .NET 10 + PostgreSQL)**. A interface web fica no repositório
[SQUAD-29-FRONT](https://github.com/RoqueTavares/SQUAD-29-FRONT). Este README é o guia de implantação dos dois.

## Sumário

1. [Como funciona](#como-funciona)
2. [Pré-requisitos](#pré-requisitos)
3. [Guia rápido: sistema completo em 5 passos](#guia-rápido-sistema-completo-em-5-passos)
4. [Variáveis de ambiente](#variáveis-de-ambiente)
5. [Chaves de API e serviços de IA](#chaves-de-api-e-serviços-de-ia)
6. [Rodando a API com Docker](#rodando-a-api-com-docker)
7. [Rodando a API localmente (sem Docker)](#rodando-a-api-localmente-sem-docker)
8. [Dados de demonstração e acessos](#dados-de-demonstração-e-acessos)
9. [Testes](#testes)
10. [Migrations](#migrations)
11. [Segurança e autenticação](#segurança-e-autenticação)
12. [Endpoints principais](#endpoints-principais)
13. [Solução de problemas](#solução-de-problemas)
14. [Estrutura do projeto e documentação](#estrutura-do-projeto-e-documentação)

## Como funciona

O RSIV é dividido em dois serviços de negócio dentro de uma única API .NET, ambos acessando o mesmo banco PostgreSQL:

- **Serviço de Campanhas** — cria e gerencia campanhas, define regras de geração/uso de vouchers e controla o fluxo de aprovação antes da publicação.
- **Serviço de Vendas** — registra compras e valida/consome vouchers no momento da transação.

### Fluxo principal

1. Um administrador cria uma campanha, associa lojas e canais de venda e define as regras (valor mínimo de compra, produto específico etc.). A data de fim não pode ser anterior a hoje; o início pode.
2. A campanha passa por aprovação: um gestor analisa e aprova ou rejeita a publicação.
3. Com a campanha ativa, o sistema gera vouchers para clientes elegíveis. Uma campanha ativa pode ser inativada e reativada (enquanto o período não terminou).
4. Na hora da compra, o Motor de Regras valida, de forma determinística, se a transação cumpre as condições da campanha e aceita ou rejeita o voucher.
5. O desconto pode ter um **valor máximo em R$** (ex.: 20% com teto de R$ 200), que evita descontos exagerados em compras de valor alto.
6. Toda mudança de status de voucher é registrada em histórico; operações relevantes são auditadas em log, com o nome de quem as executou.

## Pré-requisitos

| Para | Precisa de |
|---|---|
| Rodar a API com Docker (recomendado) | Docker e Docker Compose |
| Rodar a API sem Docker | .NET 10 SDK e um PostgreSQL 16 (pode ser o do `docker compose up db`) |
| Rodar o front | Node.js 20 ou superior e npm |
| Rodar os testes | Docker (ou .NET 10 SDK) |

## Guia rápido: sistema completo em 5 passos

```bash
# 1. Back-end
git clone https://github.com/RoqueTavares/SQUAD-29-BACK.git
cd SQUAD-29-BACK
cp .env.example .env          # no PowerShell: Copy-Item .env.example .env

# 2. Edite o .env (veja a tabela de variáveis abaixo). No mínimo:
#    POSTGRES_USER, POSTGRES_PASSWORD, JWT_KEY (32+ caracteres),
#    SEED_ADMIN_EMAIL, SEED_ADMIN_SENHA, FRONT_ORIGEM=http://localhost:5173

# 3. Suba banco + API (a API aplica as migrations sozinha)
docker compose up --build

# 4. Em outro terminal, o front-end
cd ..
git clone https://github.com/RoqueTavares/SQUAD-29-FRONT.git
cd SQUAD-29-FRONT
cp .env.example .env          # confira: VITE_API_BASE_URL=http://localhost:5000
npm install
npm run dev

# 5. Abra http://localhost:5173 e entre com o administrador definido no .env do back
```

> Dica: para ver dados de exemplo desde o primeiro acesso, defina `SEED_DADOS_DEMONSTRACAO=true` no `.env` do back **antes** do primeiro `docker compose up`.

## Variáveis de ambiente

### Back-end (`.env` na raiz de `SQUAD-29-BACK`)

O `docker compose` lê este arquivo. O `.env` **não é versionado** (está no `.gitignore`): nunca faça commit dele.

| Variável | Obrigatória | Padrão | Descrição |
|---|---|---|---|
| `POSTGRES_USER` | Sim | — | Usuário do PostgreSQL. |
| `POSTGRES_PASSWORD` | Sim | — | Senha do PostgreSQL. Use uma senha forte. |
| `POSTGRES_PORT` | Não | `5432` | Porta do banco exposta no computador. |
| `JWT_KEY` | **Sim** | — | Chave de assinatura dos tokens de login, com **no mínimo 32 caracteres**. Sem ela a API não sobe. |
| `FRONT_ORIGEM` | Não | `http://localhost:3000` | Endereço do front liberado no CORS. Para o `npm run dev`, use `http://localhost:5173`. |
| `SEED_ADMIN_EMAIL` | Não | — | E-mail do primeiro Administrador. |
| `SEED_ADMIN_SENHA` | Não | — | Senha do primeiro Administrador. |
| `SEED_DADOS_DEMONSTRACAO` | Não | `false` | `true` cria campanhas, clientes e vouchers de exemplo. |
| `SEED_API_KEY` | Não | — | Chave de API para o sistema de vendas chamar a API (papel `Aplicacao`, header `X-Api-Key`). |
| `SEED_API_KEY_NOME` | Não | `Sistema de vendas` | Nome da chave de API acima. |
| `MIGRAR_AO_INICIAR` | Não | `true` | Aplica as migrations ao subir a API. |
| `HTTPS_REDIRECIONAR` | Não | `false` | Mantenha `true` em produção, atrás de um proxy com TLS. |
| `ASPNETCORE_ENVIRONMENT` | Não | `Production` | Use `Development` apenas em desenvolvimento local. |

`SEED_ADMIN_EMAIL` e `SEED_ADMIN_SENHA` criam o primeiro Administrador na subida da API, **apenas se a tabela `Usuario` estiver vazia**. Depois disso, os demais usuários são criados pela tela **Usuários** do sistema.

Exemplo de `.env` para desenvolvimento (troque os valores):

```env
POSTGRES_USER=rsiv_user
POSTGRES_PASSWORD=troque_esta_senha
POSTGRES_PORT=5432
JWT_KEY=troque-por-uma-chave-aleatoria-com-32-ou-mais-caracteres
FRONT_ORIGEM=http://localhost:5173
SEED_ADMIN_EMAIL=admin@rsiv.local
SEED_ADMIN_SENHA=troque_esta_senha_tambem
SEED_DADOS_DEMONSTRACAO=true
```

Para gerar uma `JWT_KEY` aleatória: `openssl rand -base64 48` (Linux/macOS/Git Bash) ou, no PowerShell,
`[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))`.

### Front-end (`.env` na raiz de `SQUAD-29-FRONT`)

| Variável | Padrão | Descrição |
|---|---|---|
| `VITE_API_BASE_URL` | `http://localhost:5000` | URL base da API. |

## Chaves de API e serviços de IA

O RSIV **não utiliza serviços de inteligência artificial**: não há chave de IA nem variável de ambiente de IA para configurar. O Motor de Regras que valida os vouchers é determinístico.

As únicas chaves do sistema são:

- `JWT_KEY` — assina os tokens de login (obrigatória).
- `SEED_API_KEY` — permite que um sistema de vendas externo valide vouchers via `X-Api-Key` (opcional).

Se um serviço de IA for adicionado no futuro, documente aqui o nome da variável e onde obter a chave, e inclua-a no `.env.example` **sem valor**.

## Rodando a API com Docker

1. Crie e edite o `.env` (seção anterior).
2. Suba os containers:

   ```bash
   docker compose up --build
   ```

   Na primeira execução o build pode levar alguns minutos. A API aplica as migrations, cria o administrador (e os dados de demonstração, se ativados) e passa a escutar em `http://localhost:5000`.

3. Acesse:
   - API: `http://localhost:5000`
   - Documentação OpenAPI: `http://localhost:5000/openapi/v1.json`
   - PostgreSQL: `localhost:5432` (banco `rsiv`, usuário e senha do `.env`)

Comandos úteis:

| Comando | O que faz |
|---|---|
| `docker compose up --build -d` | Sobe em segundo plano. |
| `docker compose logs -f api` | Acompanha os logs da API. |
| `docker compose down` | Para os containers, mantendo os dados. |
| `docker compose down -v` | Para os containers **e apaga o banco**. |

> O log da API mostra consultas SQL repetidas (o job de geração de vouchers consulta a fila periodicamente). É normal.

## Rodando a API localmente (sem Docker)

1. Suba apenas o banco:

   ```bash
   docker compose up db
   ```

2. Configure a conexão e a chave JWT, sem versionar segredos. Use variáveis de ambiente (ou `dotnet user-secrets`) em vez de editar o `appsettings.json`:

   ```bash
   # Linux/macOS/Git Bash
   export ConnectionStrings__Default="Host=localhost;Port=5432;Database=rsiv;Username=rsiv_user;Password=SUA_SENHA"
   export Jwt__Key="sua-chave-com-32-ou-mais-caracteres"
   export Cors__Origens__0="http://localhost:5173"
   export Seed__AdminEmail="admin@rsiv.local"
   export Seed__AdminSenha="sua-senha-de-admin"
   ```

   ```powershell
   # PowerShell
   $env:ConnectionStrings__Default="Host=localhost;Port=5432;Database=rsiv;Username=rsiv_user;Password=SUA_SENHA"
   $env:Jwt__Key="sua-chave-com-32-ou-mais-caracteres"
   $env:Cors__Origens__0="http://localhost:5173"
   $env:Seed__AdminEmail="admin@rsiv.local"
   $env:Seed__AdminSenha="sua-senha-de-admin"
   ```

3. Aplique as migrations (ou deixe a API aplicar ao iniciar, com `Database__MigrarAoIniciar=true`):

   ```bash
   dotnet ef database update --project src/RSIV.Infrastructure --startup-project src/RSIV.Api
   ```

4. Rode a API:

   ```bash
   dotnet run --project src/RSIV.Api
   ```

   Confira no console a porta em que ela escuta e ajuste o `VITE_API_BASE_URL` do front, se for diferente de 5000.

## Dados de demonstração e acessos

Com `SEED_DADOS_DEMONSTRACAO=true`, a API cria campanhas, clientes e vouchers de exemplo (detalhes em `docs/DEMONSTRACAO.md`):

| Item | Valor |
|---|---|
| Login do administrador | e-mail e senha de `SEED_ADMIN_EMAIL` / `SEED_ADMIN_SENHA` |
| Voucher com desconto de 10% | `DEMO-DESC10` |
| Voucher já utilizado | `DEMO-USADO` |
| Voucher expirado | `DEMO-EXPIRADO` |
| CPF de cliente de exemplo | `529.982.247-25` |

Perfis do sistema: **Administrador**, **Gestor**, **Personalizado** (permissões escolhidas na tela Usuários) e **Cliente** (portal "Meus vouchers"). Para ver a separação de papéis, crie um usuário Gestor pela tela **Usuários**: o administrador envia a campanha para análise e o gestor a aprova.

> Os dados de demonstração são só para ambiente de teste. Não ative `SEED_DADOS_DEMONSTRACAO` em produção.

## Testes

A suíte (mais de 420 testes, incluindo o fluxo ponta a ponta Q12) roda com banco em memória e não precisa do PostgreSQL.

Com .NET 10 SDK:

```bash
dotnet test src/RSIV.slnx
```

Só com Docker (útil em máquinas Windows em que o Controle de Aplicativo bloqueia DLLs recém-compiladas, erro `0x800711C7`). Rode na raiz do repositório:

```bash
docker run --rm -v "$(pwd):/repo" -w /repo mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet test src/RSIV.slnx --artifacts-path /tmp/artifacts
```

No PowerShell, troque `$(pwd)` por `${PWD}` e escreva o comando numa linha só.

Para rodar apenas o teste ponta a ponta: acrescente `--filter "FullyQualifiedName~PontaAPonta"`.

Não estão cobertos por testes automatizados: concorrência no resgate com PostgreSQL real, desempenho com grande volume de dados e porcentagem de cobertura.

## Migrations

Criar uma migration após alterar entidades do domínio:

```bash
dotnet ef migrations add <NomeDaMigration> \
  --project src/RSIV.Infrastructure \
  --startup-project src/RSIV.Api
```

Validar as migrations (requer Docker e .NET 10 SDK):

```bash
./scripts/validar-migrations.sh
```

O script sobe o banco, restaura o `dotnet-ef` fixado em `.config/dotnet-tools.json`, compila a solução, confere se o modelo bate com o snapshot (`migrations has-pending-model-changes`) e aplica, reverte e reaplica as migrations.

## Segurança e autenticação

- O login (`POST /api/v1/auth/login`) grava dois **cookies HttpOnly**: token de acesso (validade de 15 minutos) e token de renovação (7 dias). O front renova a sessão sozinho em `POST /api/v1/auth/refresh`.
- Os cookies são `Secure` e `SameSite=Strict`, então só funcionam em **HTTPS ou em `localhost`**. Fora disso o login não "pega".
- O CORS libera apenas a origem configurada em `FRONT_ORIGEM`, com credenciais.
- As permissões são verificadas por perfil em cada endpoint.
- A validação de voucher aceita login (Administrador/Gestor) ou `X-Api-Key` (papel `Aplicacao`).
- Não foi feita análise de dependências nem teste de invasão.

## Endpoints principais

Todos sob `/api/v1`. A documentação completa está em `/openapi/v1.json`.

| Endpoint | O que faz |
|---|---|
| `POST /auth/login`, `/auth/refresh`, `/auth/logout` | Sessão. |
| `POST /campanhas` | Cria campanha (fim não pode ser anterior a hoje; `valorMaximoDesconto` opcional). |
| `POST /campanhas/{id}/inativar`, `/reativar` | Inativa e reativa. Reativar só vale para campanha inativa com período ainda vigente (409 nos demais casos). |
| `GET /campanhas/{id}/desempenho` | Indicadores de uma campanha. |
| `GET /campanhas/desempenho-resumo` | Resumo geral por período. |
| `POST /transacoes` | Registra a compra uma única vez por `vendaId`. Com `codigoVoucher`, valida, resgata e aplica o desconto (percentual ou valor, respeitando o teto da campanha). Voucher rejeitado não impede a compra. Reenvio do mesmo `vendaId` retorna 200 sem duplicar. |
| `GET /transacoes/{id}` | Compra processada, com itens, valores e resultado do voucher. |
| `GET /clientes/{clienteId}/vouchers` | Vouchers do cliente, com status (Disponível, Utilizado, Expirado, Cancelado). |
| `GET /vouchers/{codigo}` | Voucher com campanha de origem, validade e restrições. |
| `GET /vouchers/{codigo}/historico` | Mudanças de status do voucher, em ordem cronológica, com o nome de quem alterou. |
| `POST /vouchers/validar` | Pré-checagem sem resgatar: retorna `aprovado`, motivos, `desconto`, `valorFinal` e o benefício. |
| `GET /logs` | Log de operações, com `usuarioNome` (apenas Administrador). |

Regras do resgate:

- O resgate é um `UPDATE` condicional (`WHERE status = 'Disponível'`) na mesma transação do histórico: em requisições simultâneas, só uma passa e a outra recebe 409.
- "Expirado" é calculado na consulta: voucher Disponível com validade vencida aparece como Expirado.
- Depois de gravar a compra, um `BackgroundService` gera um voucher para cada campanha ativa e elegível da loja e do canal (`transacao_origem_id` + `campanha_id` é único, então reprocessar não duplica). **A fila é em memória: o que estiver pendente se perde se a API cair.**

Formato de erro: `{ "erros": [ { "campo": "...", "codigo": "...", "mensagem": "..." } ] }`.

## Solução de problemas

| Sintoma | Causa provável e solução |
|---|---|
| A API reinicia em loop com `relation "Canal" already exists` | O volume do banco tem tabelas criadas fora das migrations. Rode `docker compose down -v` e suba de novo (apaga os dados locais). |
| A API não sobe e reclama de `Jwt__Key` | Defina `JWT_KEY` no `.env` com 32 ou mais caracteres. |
| Mensagem `libgssapi_krb5.so.2` no log | Aviso inofensivo; ignore. |
| O login falha ou o navegador mostra erro de CORS | `FRONT_ORIGEM` precisa ser exatamente o endereço do front (`http://localhost:5173`, sem barra no final). Depois de mudar, rode `docker compose up -d --force-recreate api`. |
| O login funciona mas a sessão não se mantém | Os cookies são `Secure`: acesse por `localhost` ou HTTPS. |
| Não existe usuário administrador | `SEED_ADMIN_EMAIL` e `SEED_ADMIN_SENHA` só criam o admin se a tabela `Usuario` estiver vazia e as duas variáveis estiverem preenchidas. Para recomeçar: `docker compose down -v`. |
| `docker compose up` falha por porta ocupada | Mude `POSTGRES_PORT` no `.env`, ou libere a porta 5000. |
| Testes bloqueados no Windows com `0x800711C7` | Rode os testes pelo Docker (seção Testes). |

## Estrutura do projeto e documentação

```
src/
├── RSIV.Domain/          # Entidades e regras de domínio
├── RSIV.Application/     # Casos de uso (Campanhas e Vendas) e DTOs
├── RSIV.Infrastructure/  # Acesso ao banco (EF Core + PostgreSQL), serviços e migrations
├── RSIV.Api/             # Controllers e configuração da API
└── RSIV.Tests/           # Testes automatizados
```

- Modelo de dados e regras de negócio: `docs/CONTEXTO_SISTEMA.md`
- Roteiro de demonstração: `docs/DEMONSTRACAO.md`
- Teste ponta a ponta: `docs/testes/Q12-PONTA-A-PONTA.md`
- Resiliência em chamadas de saída: `docs/RESILIENCIA.md`
- Decisões arquiteturais (ADRs): `docs/adr/`

### Pendências conhecidas

- Os enums de status ainda não têm decisão fechada do time.
- A validade do voucher (restrições da campanha) ainda aceita data de fim no passado.
- Não foram medidos: concorrência real no resgate, desempenho com volume e cobertura de testes.
