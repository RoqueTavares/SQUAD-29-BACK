# ADR 0001 — Multi-tenancy com banco único e coluna `tenant_id`

- **Status**: aceita (implementação inicial; ver "Pendências")
- **Contexto de decisão**: o RSIV passa a atender várias organizações (tenants) na mesma instalação,
  sem que uma enxergue ou altere dados da outra.

## Decisão

1. **Isolamento**: banco PostgreSQL único (regra do projeto preservada) com a coluna `tenant_id`
   (uuid, obrigatória, FK para `Tenant`) em toda tabela de dados. Sem schema nem banco por tenant.
2. **Identificação do tenant**: vem sempre de uma credencial assinada, nunca de header, subdomínio ou
   parâmetro enviado pelo cliente.
   - JWT: claim `tenant_id`, emitida no login a partir do `Usuario.tenant_id`.
   - Chave de API (`X-Api-Key`): cada `Chave_Api` pertence a um tenant; a claim é montada no handler.
3. **Compartilhado × isolado**
   - **Globais** (sem `tenant_id`): `Tipo_Regra`, `Tipo_Beneficio`, `Campo_Parametro` (o `MotorDeRegras`
     interpreta esses catálogos) e a própria `Tenant`.
   - **Isolados**: todo o resto — `Cliente`, `Canal`, `Loja`, `Grupo_Lojas`, `Usuario`, `Perfil_Acesso`,
     `Refresh_Token`, `Chave_Api`, `Campanha` (+ `Campanha_Loja`, `Campanha_Canal`, `Campanha_Regra`,
     `Restricoes_Campanha`, `Solicitacao_Publicacao`), `Voucher`, `Voucher_Historico`, `Transacao_Compra`,
     `Transacao_Item`, `Job_Geracao_Voucher`, `Log_Operacao`.
4. **Unicidade**
   - Por tenant: `cliente.cpf`, `loja.cnpj`, `perfil_acesso.nome`, `voucher.codigo`, `transacao_compra.venda_id`
     (índices compostos `tenant_id + campo`).
   - Global: `usuario.email` (o login não pede o tenant: o e-mail o resolve), `chave_api.hash`
     (a chave resolve o tenant) e `refresh_token.token_hash`.
5. **Dados existentes**: a migration `MultiTenant` cria o tenant padrão (`Tenant.PadraoId`,
   slug `padrao`) e atribui a ele todas as linhas existentes. O default das colunas existe só durante o
   backfill e é removido ao final.

## Como funciona no código

- `ITenantScoped` marca as entidades isoladas; `ITenantContext` (escopo por requisição/worker) guarda o tenant.
- `AppDbContext` aplica **filtro global** `SemIsolamento || tenant_id == TenantAtual` a todas elas e
  **carimba** `tenant_id` em linhas novas ao salvar. Gravar em outro tenant ou alterar o `tenant_id` de uma
  linha existente lança exceção.
- **Falha fechada**: escopo sem tenant e fora do modo sistema não retorna linhas e rejeita gravações.
- **Modo sistema** (`ITenantContext.UsarSistema()`): só para rotinas internas que atravessam tenants —
  login (`IgnoreQueryFilters` na busca por e-mail e refresh token), resolução da chave de API, e os workers.
  Em modo sistema toda linha nova precisa informar o `TenantId` explicitamente (`VoucherStatusService` usa o
  tenant do voucher). O `ProcessadorJobsVoucher` executa cada job dentro do tenant do próprio job.
- Tenant inativo (`Tenant.ativo = false`) perde acesso na hora: token e chave de API são recusados e
  login/refresh falham.
- `Seed:TenantSlug`/`Seed:TenantNome` (padrão `padrao`/`Padrão`): os seeders de administrador, chave de API e
  demonstração rodam dentro desse tenant.

## Consequências

- Nenhum serviço de aplicação precisou mudar: o isolamento está no `AppDbContext`.
- Todo código novo que use SQL cru (`FromSql`, `ExecuteSql`) **não** recebe o filtro e deve filtrar `tenant_id`
  explicitamente. Hoje não há nenhum.
- Quem tem `tipos.gerenciar` altera catálogos que valem para **todos** os tenants.
- O frontend não muda: o tenant viaja no cookie/JWT.

## Pendências (fora desta etapa)

- **Provisionamento de tenants**: não há API nem perfil de super-administrador da plataforma; tenants novos
  hoje são criados por seed/SQL. Definir um papel acima de `Administrador`.
- **Row-Level Security no PostgreSQL** como segunda barreira (defesa em profundidade).
- **Catálogos globais**: decidir se a escrita deve ficar restrita ao operador da plataforma.
- Limites por tenant (rate limit, cotas) — o rate limit atual segue por IP.
