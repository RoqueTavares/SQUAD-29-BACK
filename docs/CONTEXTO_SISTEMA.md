# Contexto do Sistema — RSIV (Gestão de Campanhas e Geração de Vouchers)

> Fonte: `ANOTAÇÕES_-_RSIV.pdf`, seção 3.1 — Representação da estrutura do banco de dados.
> Responsáveis pela modelagem: Antônio Calu, Miguel Araújo, João Marcos e Gustavo Henriques.
> Este documento é a referência de domínio para todos os agentes do projeto. Mantenha-o
> atualizado sempre que o modelo de dados ou as regras de negócio mudarem.

## 1. Visão geral

O sistema gerencia **campanhas promocionais** que geram **vouchers** resgatáveis por
clientes em compras. O banco de dados é **PostgreSQL**, e apenas a **API .NET** acessa
diretamente o banco. A API é dividida em dois serviços de negócio:

- **Serviço de Vendas** — registra compras (`Transacao_Compra`, `Transacao_Item`) e
  valida/consome vouchers no momento da compra.
- **Serviço de Campanhas** — cria e gerencia campanhas, regras, aprovação e o ciclo de
  vida dos vouchers.

Essa divisão é apenas organizacional (nível de código): **os dois serviços acessam o
mesmo banco de dados**, não há bancos separados nem replicação entre eles.

### Autenticação
- Usuários administrativos usam JWT, com os papéis `Administrador` e `Gestor`.
- O sistema de vendas é uma aplicação cliente e usa o header `X-Api-Key`. A chave é
  armazenada apenas como hash SHA-256 na tabela `Chave_Api` e autentica com o papel
  `Aplicacao`.
- As rotas de compra e de validação de voucher aceitam JWT com os papéis
  `Administrador`/`Gestor` e a chave de API com o papel `Aplicacao`.
- A rota de validação de voucher aceita JWT com os papéis `Administrador`/`Gestor` e a
  chave de API com o papel `Aplicacao`.
- A chave em texto puro nunca deve ser registrada em log; os logs identificam a chave
  apenas pelo nome.

## 2. Convenções do modelo de dados

- **Tabelas**: nomes em PascalCase/Título, alinhados às histórias de usuário
  (`Campanha`, `Voucher`, `Transacao_Compra`).
- **Campos**: `snake_case` (ex.: `data_inicio`, `campanha_id`).
- **Chave primária**: toda tabela tem `id` do tipo **UUID**, igual ao diagrama de classes.
  - **Exceções**: `Campanha_Loja` e `Campanha_Canal` usam **chave primária composta**
    pela combinação das duas chaves estrangeiras (`campanha_id + loja_id` e
    `campanha_id + canal_id`), pois representam relacionamentos **N:N**.
- **Chaves estrangeiras**: sempre no padrão `entidade_id` (sem exceção).
- **Status e tipos de regra**: os valores possíveis de `status` e do tipo da regra
  **ainda estão em definição pelo grupo** — não assumir um enum fechado sem confirmar.
- **Multi-tenancy**: toda tabela de dados tem também `tenant_id` (uuid, FK → `Tenant`), exceto os catálogos
  globais `Tipo_Regra`, `Tipo_Beneficio` e `Campo_Parametro` (ver seção 8).

## 3. Entidades e relacionamentos

### Núcleo — Campanhas e regras
- **`Campanha`**: entidade central. Pertence a um `Grupo_Lojas`. Relaciona-se com lojas
  e canais via tabelas associativas N:N (`Campanha_Loja`, `Campanha_Canal`). Referencia
  um `Tipo_Beneficio`.
- **`Campanha_Regra`**: condições de geração e uso de vouchers para uma campanha.
  Referencia `Tipo_Regra`. Os valores preenchidos pelo usuário ficam no campo
  `configuracao` (**jsonb**).
- **`Tipo_Beneficio`**: catálogo de tipos de benefício (desconto percentual, cashback,
  brinde etc.) — cadastrável sem alteração de código.
- **`Tipo_Regra`**: catálogo de tipos de regra (geração, uso etc.) — cadastrável sem
  alteração de código.
- **`Campo_Parametro`**: descreve quais campos cada `Tipo_Regra` exige (chave, rótulo,
  tipo de dado, obrigatoriedade), permitindo montar o formulário de criação de regras
  **dinamicamente**.

### Estrutura comercial
- **`Grupo_Lojas`**: agrupamento de lojas.
- **`Loja`**: pertence a um `Grupo_Lojas`.
- **`Canal`**: canal de venda.
- **`Campanha_Loja`** (N:N): em quais lojas a campanha é válida.
- **`Campanha_Canal`** (N:N): em quais canais a campanha é válida.

### Aprovação / publicação
- **`Solicitacao_Publicacao`**: fluxo de aprovação da campanha. Referencia o `Usuario`
  solicitante e o `Usuario` analista (gestor). Controla o `status` da campanha antes de
  ela se tornar pública.
- **`Usuario`**: pertence a um grupo/perfil (`grupo_id`, `perfil`, `perfil_acesso_id`). Usuários do
  portal do cliente têm `perfil = 'Cliente'` e `cliente_id` (FK → `Cliente`, único; ver seção 7).
- **`Perfil_Acesso`**: perfil personalizado com lista de permissões (ver seção 7).

### Consumo (lado do cliente)
- **`Voucher`**: referencia a `Campanha` que o originou e o `Cliente` a quem pertence.
  O ciclo de vida usa o enum `StatusVoucher`: `Disponivel`, `Utilizado`, `Expirado` e
  `Cancelado`.
- **`Cliente`**: cliente final que recebe/usa vouchers.
- **`Transacao_Compra`**: compra registrada, vinculada a `Cliente`, `Loja`, `Canal` e,
  quando aplicável, a um `Voucher` utilizado. `venda_id` é o identificador externo único
  da venda e `resultado_voucher` registra o resultado da validação do voucher.
- **`Transacao_Item`**: itens detalhados de cada `Transacao_Compra`, com produto,
  categoria, quantidade e valor unitário.

### Segurança
- **`Tenant`**: organização dona de um conjunto isolado de dados (seção 8).
- **`Chave_Api`**: credencial do sistema de vendas. Guarda apenas o hash SHA-256 da
  chave, o nome de identificação, a flag `ativo` e o `tenant_id` a que pertence.

### Rastreabilidade
- **`Voucher_Historico`**: registra cada troca de status do voucher
  (`status_anterior`, `status_novo`, `data_evento`, `origem`) junto ao usuário responsável.
  Cobre o ciclo **geração → uso → expiração → cancelamento**.
- **`Log_Operacao`**: registra operações sobre campanhas e vouchers de forma genérica,
  via os campos `entidade` e `entidade_id` (log polimórfico).

## 4. Fluxo de negócio (alto nível)

1. Um administrador cria uma **Campanha**, associa **Grupo_Lojas**, **lojas/canais**
   (via `Campanha_Loja`/`Campanha_Canal`) e define **regras** (`Campanha_Regra` +
   `Campo_Parametro` para os campos dinâmicos).
2. A campanha passa por aprovação: uma **`Solicitacao_Publicacao`** é criada, e um
   gestor (usuário analista) aprova ou rejeita. Administrador, Gestor e perfis com `campanhas.aprovar`
   podem decidir (e veem todas as solicitações); a decisão exige restrições e ao menos uma regra válidas
   (pendências voltam em 400 como lista `erros[{campo,codigo,mensagem}]`).
3. Uma vez pública, a campanha pode gerar/validar **vouchers** conforme suas regras.
4. No **Serviço de Vendas**, ao registrar uma **`Transacao_Compra`**, o sistema monta um
   `ContextoTransacao` com os dados da compra e envia ao **`MotorDeRegras`**.
5. O `MotorDeRegras` confirma se a transação cumpre as condições definidas em
   `Campanha_Regra` (detalhadas via `Campo_Parametro`). O voucher é aceito ou rejeitado.
6. Toda mudança de status do voucher é registrada em `Voucher_Historico`; toda operação
   relevante sobre campanhas/vouchers é registrada em `Log_Operacao`.

## 5. Uso de IA no sistema — **não há**

> **Importante para todos os agentes**: o sistema **não utiliza nenhuma estrutura de
> Inteligência Artificial ou aprendizado de máquina.**

A validação das regras de campanha ocorre em um componente chamado **`MotorDeRegras`**,
que é um **validador determinístico e puramente lógico**:

- Recebe um `ContextoTransacao` montado a partir dos dados da compra.
- Confirma se a transação cumpre as condições definidas em `Campanha_Regra`
  (parametrizadas via `Campo_Parametro`).
- Retorna aceitação ou rejeição do voucher de forma previsível e auditável.

A flexibilidade do modelo (tipos e campos configuráveis via `Tipo_Beneficio`,
`Tipo_Regra`, `Campo_Parametro`) é **parametrização de regras de negócio**, não IA/ML.
**Nenhum agente deve propor, implementar ou descrever o `MotorDeRegras` (ou qualquer
parte do fluxo de regras) como IA, machine learning, modelo preditivo ou similar.**
Se uma tarefa parecer pedir "inteligência" no sistema, trate-a como regra de negócio
configurável, e não como um problema de ML — a menos que o time explicitamente decida
mudar essa decisão de arquitetura (o que exigiria atualizar este documento).

## 6. Vendas e vouchers (B26–B32)

- **Registro da compra (B26)**: `POST /api/v1/transacoes` recebe `venda_id` (UUID externo),
  `valor_total`, itens, cliente, loja, canal e voucher opcional. `venda_id` é único; reenvio
  retorna a transação existente sem duplicar. `GET /api/v1/transacoes/{id}` devolve a compra
  processada. As rotas aceitam JWT de `Administrador`/`Gestor` e chave de API com papel `Aplicacao`.
- **Status do voucher** (`Voucher.status`): `Disponível`, `Utilizado`, `Expirado`, `Cancelado`
  (`StatusVoucher`). `Expirado` é **derivado na consulta**: voucher `Disponível` com `data_validade`
  vencida é exibido como `Expirado`, sem job que atualize a linha.
- **Validação (B27)**: `POST /api/v1/vouchers/validar` faz a pré-checagem sem resgatar nem alterar o
  voucher. Confere existência, cliente, status, validade, loja, canal, restrições (B16) e regras da
  campanha; devolve `aprovado`, `motivos`, desconto e valor final. A rota aceita JWT de
  `Administrador`/`Gestor` e `X-Api-Key` com papel `Aplicacao`.
- **Resgate (B28)**: `UPDATE ... WHERE status = 'Disponível'` + linha em `Voucher_Historico` na mesma
  transação. Só uma de duas requisições simultâneas vence; a outra recebe 409 (`VOUCHER_JA_UTILIZADO`).
- **Compra com voucher (B29)**: `POST /api/v1/transacoes` valida o voucher (restrições + `MotorDeRegras`),
  resgata e calcula o desconto conforme `Tipo_Beneficio.unidade_valor` (`PERCENTUAL` ou `MONETARIO`) e
  `Campanha.valor_beneficio`. Voucher rejeitado não bloqueia a compra: grava-se o motivo em
  `Transacao_Compra.motivo_rejeicao_voucher`. O desconto nunca passa do total.
- **Geração automática (B30)**: depois da compra, um `BackgroundService` cria um voucher `Disponível`
  por campanha ativa (situação derivada) e elegível da loja e do canal. `Voucher.transacao_origem_id` +
  `campanha_id` é único, o que torna o reprocessamento idempotente. `data_validade` = fim da validade das
  restrições, ou fim da campanha.
- **Campos novos**: `Campanha.valor_beneficio`, `Voucher.transacao_origem_id`,
  `Transacao_Compra.valor_desconto` / `codigo_voucher_informado` / `motivo_rejeicao_voucher`,
  `Transacao_Item.categoria_id` (a geração precisa da categoria para avaliar regras `CATEGORIA`).
- **Dados de exemplo (B32)**: ver [DEMONSTRACAO.md](DEMONSTRACAO.md).

## 7. Usuários, perfis de acesso e permissões

- **Perfis de sistema** (em código, imutáveis): `Administrador` (todas as permissões), `Gestor`
  (campanhas, aprovação, vouchers, vendas e clientes) e `Cliente` (somente `meus_vouchers.ver`).
  `Usuario.perfil` guarda `Administrador`, `Gestor`, `Personalizado` ou `Cliente`.
- **`Perfil_Acesso`** (tabela nova): perfis personalizados criados por quem tem `usuarios.gerenciar`.
  Campos: `id` (uuid), `nome` (único), `descricao`, `permissoes` (`text[]` com códigos do catálogo),
  `created_at`, `updated_at`. `Usuario.perfil_acesso_id` (FK, nulo) aponta para ele e é obrigatório
  exatamente quando `perfil = 'Personalizado'` (`ck_usuario_perfil_acesso`).
- **Catálogo de permissões** (`RSIV.Domain.Seguranca.Permissoes`, formato `recurso.acao`):
  `campanhas.ver|criar|editar|excluir|enviar_aprovacao|aprovar`, `vouchers.ver|validar|cancelar`,
  `vendas.registrar`, `clientes.gerenciar`, `lojas.gerenciar`, `canais.gerenciar`, `tipos.gerenciar`,
  `logs.ver`, `usuarios.gerenciar`, `meus_vouchers.ver` (exclusiva do perfil `Cliente`; não aparece em
  `GET /api/v1/permissoes` nem entra em perfis personalizados). Chave de API (`Aplicacao`):
  `vendas.registrar` e `vouchers.validar`.
- **Aplicação**: o JWT leva uma claim `permissao` por permissão efetiva, e a cada requisição a API
  recarrega papel e permissões do banco (mudança de perfil, desativação ou exclusão valem na hora).
  Controllers usam `[RequerPermissao(Permissoes.X)]` (policy dinâmica `perm:<codigo>`); os papéis
  `Administrador`/`Gestor` continuam valendo pelos padrões do catálogo.
- **Endpoints** (`usuarios.gerenciar`): `GET /api/v1/permissoes`, `GET|POST /api/v1/perfis-acesso`,
  `PUT|DELETE /api/v1/perfis-acesso/{id}`, `POST /api/v1/usuarios`, `PUT|DELETE /api/v1/usuarios/{id}`,
  `POST /api/v1/usuarios/{id}/redefinir-senha`. `/auth/login` e `/auth/me` devolvem `permissoes`.
- **Regras de segurança**: ninguém concede permissão que não possui (perfis, usuários e Administrador);
  quem não tem todas as permissões de um usuário não o altera; ninguém altera o próprio perfil, grupo
  ou situação; não é possível desativar, rebaixar ou excluir o último administrador ativo; redefinir
  senha e desativar revogam os refresh tokens; senha com 8 a 128 caracteres (BCrypt).
- **Rastreabilidade**: `Log_Operacao` registra `USUARIO_CRIADO|ATUALIZADO|DESATIVADO|EXCLUIDO|SENHA_REDEFINIDA`
  e `PERFIL_ACESSO_CRIADO|ATUALIZADO|EXCLUIDO` (entidades `Usuario` e `PerfilAcesso`; nunca a senha).

### Portal do cliente (perfil `Cliente`)
- **Login**: o mesmo `POST /api/v1/auth/login`. `Usuario.cliente_id` (FK nula → `Cliente`, índice único
  parcial `ux_usuario_cliente_id`) é obrigatório exatamente quando `perfil = 'Cliente'`
  (`ck_usuario_cliente`); um cliente tem no máximo um usuário. `/auth/login` e `/auth/me` devolvem
  `perfil`, `permissoes` e `clienteId`; o JWT leva a claim `cliente_id` (recarregada do banco a cada requisição).
- **Criação**: `POST /api/v1/usuarios` com `perfil: "Cliente"` e `clienteId` (sem `grupoId` nem `perfilAcessoId`).
  Quem tem `usuarios.gerenciar` pode conceder (é o perfil de menor privilégio). O perfil de um usuário
  Cliente não muda depois, e ninguém vira Cliente por edição.
- **Rotas** (`meus_vouchers.ver`): `GET /api/v1/meus-vouchers?status&page&pageSize` e
  `GET /api/v1/meus-vouchers/{codigo}`. O cliente é sempre o do token (nunca um parâmetro, sem IDOR);
  voucher de outro cliente responde 404. Mesmo formato de `/clientes/{id}/vouchers`
  (`VoucherResumoResponse` paginado; `Expirado` derivado). O perfil Cliente recebe 403 em qualquer outra rota.

### Ciclo da campanha e desempenho
- `POST /api/v1/campanhas/{id}/inativar` (`campanhas.editar`): `Aprovada`/`Ativa` → `Inativa` (409 em
  outro estado). Vouchers já emitidos seguem as regras atuais de validade; `Log_Operacao` `CAMPANHA_INATIVADA`.
- `POST /api/v1/campanhas/{id}/reenviar` (`campanhas.enviar_aprovacao`): `Rejeitada` → `Aguardando análise`,
  cria nova `Solicitacao_Publicacao` (histórico anterior preservado), limpa `justificativa_rejeicao`,
  `data_decisao` e `gestor_id`, e revalida as pendências de publicação (400 com a lista). `CAMPANHA_REENVIADA`.
- `GET /api/v1/campanhas/{id}/desempenho` e `GET /api/v1/campanhas/desempenho-resumo?de&ate`
  (`campanhas.ver`): vouchers por status (com `Expirado` derivado), taxa de utilização, clientes
  contemplados, desconto total concedido (soma de `Transacao_Compra.valor_desconto` com voucher),
  `topCampanhas` (5) e `porCampanha`. `de`/`ate` filtram a geração do voucher e a data da compra (`ate` inclusivo).

### Leituras para a Nova venda e grupos de lojas
- Leitura (GET) de lojas, canais, grupos de lojas, tipos de benefício/regra e campos-parâmetro também aceita
  `vendas.registrar`; escrita exige a permissão `*.gerenciar`. `GET /api/v1/clientes?cpf=` (com ou sem máscara)
  e `GET /api/v1/clientes/{id}` aceitam `clientes.gerenciar` ou `vendas.registrar`.
- `Grupo_Lojas`: CRUD completo (`/api/v1/grupos-lojas`), nome único (sem distinguir caixa, 409), máx. 200
  caracteres, exclusão com 409 se houver lojas, campanhas ou usuários; registra `GRUPO_LOJAS_*` em `Log_Operacao`.
- `DadosDemonstracaoSeeder` (`Seed:DadosDemonstracao=true`) só roda em banco sem campanhas e sem vouchers `DEMO-*`.

## 8. Multi-tenancy

Decisão e detalhes em [adr/0001-multi-tenancy.md](adr/0001-multi-tenancy.md).

- **`Tenant`** (nova): organização dona dos dados. Campos: `id` (uuid), `nome`, `slug` (único), `ativo`,
  `created_at`, `updated_at`. A migration `MultiTenant` cria o tenant padrão (`slug = padrao`,
  id fixo `00000000-0000-0000-0000-00000000a001`) e atribui a ele os dados que já existiam.
- **Isolamento**: banco único; toda tabela de dados tem `tenant_id` (uuid, FK → `Tenant`, índice). Ficam
  **globais**, sem `tenant_id`: `Tipo_Regra`, `Tipo_Beneficio` e `Campo_Parametro`. O `AppDbContext` filtra por
  tenant em toda consulta e preenche `tenant_id` ao gravar; gravar em outro tenant é erro.
- **Identificação**: o JWT leva a claim `tenant_id` (emitida no login) e a `Chave_Api` pertence a um tenant.
  Nunca vem de header ou parâmetro. Token sem a claim, ou com tenant que não é o do usuário, responde 401.
  Tenant com `ativo = false` perde acesso na hora (token, chave de API, login e refresh).
- **Unicidade**: por tenant — CPF do cliente, CNPJ da loja, nome do perfil de acesso, código do voucher e
  `venda_id`. Global — e-mail do usuário (o login não pede o tenant), hash da chave de API e refresh token.
- **Rotinas de background** (geração e expiração de vouchers) rodam em modo sistema; cada job/linha mantém o
  tenant de origem. SQL cru não recebe o filtro e precisa filtrar `tenant_id` à mão.
- **Configuração**: `Seed:TenantSlug` e `Seed:TenantNome` definem o tenant em que rodam os seeders (administrador
  inicial, chave de API inicial e dados de demonstração).
- **Em aberto**: API/perfil de super-administrador para provisionar tenants, Row-Level Security no PostgreSQL e
  quem pode editar os catálogos globais.

## 9. O que ainda está em aberto

- Valores possíveis de `status` (campanha e solicitação) — em definição.
- Valores possíveis de tipo de regra — em definição.
- Este documento reflete o estado da modelagem na seção 3.1 das anotações do grupo;
  confira se há versões mais novas do diagrama/ERD antes de assumir que algo mudou.
