# Q12 — Teste ponta a ponta

**Fluxo do card:** administrador solicita a campanha → gestor aprova → cliente compra → voucher é
gerado → cliente usa → administrador vê desempenho e histórico.
**Pronto quando:** o fluxo roda sem intervenção no banco e o resultado fica registrado.

## Como é testado

Automatizado em `src/RSIV.Tests/PontaAPonta/FluxoPontaAPontaTests.cs`. Todos os passos são feitos
por **HTTP na API**, com usuários Administrador e Gestor. Nenhum passo lê ou grava direto no banco,
inclusive a espera pela geração do voucher, que consulta `GET /api/v1/clientes/{id}/vouchers`.

```bash
cd src
dotnet test RSIV.Tests --filter "FullyQualifiedName~PontaAPonta" --logger "console;verbosity=detailed"
```

A saída mostra cada passo e o status HTTP de cada chamada.

| Teste | O que cobre | Situação |
|---|---|---|
| `Admin_solicita_gestor_aprova_..._admin_ve_desempenho_e_historico` | Fluxo completo do card (passos 0 a 6) | Habilitado (Skip removido) — rodar e registrar o resultado abaixo |
| `TrechoCompraGeracaoEUso.Cliente_compra_voucher_e_gerado_e_o_cliente_usa_sem_intervencao_no_banco` | Passos 3 a 5, com as campanhas publicadas do seed de demonstração (`Seed:DadosDemonstracao`) | Roda e passa |

O `Skip` foi removido: o backend agora cria a Solicitação de Publicação ao criar a campanha, expõe
`GET /api/v1/campanhas/{id}/desempenho` e `GET /api/v1/logs`, e grava log de voucher gerado, utilizado e expirado.
O resultado da primeira execução completa deve ser registrado na seção "Resultado" abaixo.

## Roteiro

| Passo | Quem | Chamada | Esperado |
|---|---|---|---|
| 0 | Admin | `POST /api/v1/tipos-beneficio`, `/tipos-regra`, `/grupos-lojas`, `/lojas`, `/canais`, `POST /clientes` | 201 em todos |
| 1 | Admin | `POST /api/v1/campanhas` (10% acima de R$ 100), `POST /campanhas/{id}/regras`, `POST /api/v1/campanhas/{id}/restricoes` | 201; `GET .../pendencias` vazio |
| 2 | Gestor | `GET /solicitacoes` → `PATCH /solicitacoes/{id}/aprovar` | Campanha na fila; depois de aprovar, situação `Ativa` |
| 3 | Admin (caixa) | `POST /api/v1/transacoes` de R$ 160, sem voucher | 201, `valorFinal` 160 |
| 4 | — | `GET /api/v1/clientes/{id}/vouchers` (até 5 s) | Voucher da campanha, `Disponível` |
| 5 | Admin (caixa) | `POST /api/v1/transacoes` de R$ 200 com o voucher; `GET /api/v1/vouchers/{codigo}` | `aceito`, desconto 20, final 180; voucher `Utilizado` |
| 6a | Admin | `GET /api/v1/campanhas/{id}/desempenho` | 1 gerado, 1 utilizado, 1 cliente contemplado |
| 6b | Admin / Gestor | `GET /api/v1/logs` | Operações da campanha e do voucher, com data, tipo e responsável, da mais recente para a mais antiga; Gestor recebe 403 |

## Resultado — execução de 06/11/2026

Base: `main` em `aefe6d4`, mais a correção do `Program.cs` deste mesmo PR (ver D0). Sem essa
correção, a `main` não compila e não é possível rodar nenhum teste.

| Passo | Resultado | Observação |
|---|---|---|
| 0. Cadastros | ✅ Passou | Antes da correção D0, `POST /api/v1/lojas` respondia **500** |
| 1. Admin cria a campanha | ✅ Passou | Campanha, regra e restrições gravadas, sem pendências |
| 2. Gestor aprova | ❌ **Falhou** | `GET /solicitacoes` não traz a campanha: nenhuma Solicitação de Publicação é criada (D1) |
| 3. Cliente compra | ✅ Passou* | Compra de R$ 32,90 gravada (201) |
| 4. Voucher gerado | ✅ Passou* | Voucher gerado pelo worker em cerca de 0,9 s e visível na API |
| 5. Cliente usa | ✅ Passou* | Desconto de R$ 15, final R$ 17,90, voucher `Utilizado`; reuso recusado (`VOUCHER_JA_UTILIZADO`) |
| 6a. Desempenho | ⛔ Bloqueado | Endpoint não existe (D2) |
| 6b. Histórico | ⛔ Bloqueado | Log não é gravado e o endpoint não existe (D3) |

\* Os passos 3 a 5 só puderam ser verificados com uma campanha já publicada pelo seed de
demonstração, porque o passo 2 impede publicar a campanha criada no passo 1.

**Conclusão:** o critério "fluxo roda sem intervenção no banco" **não é atendido** hoje. O fluxo
para no passo 2. Compra, geração e uso de voucher funcionam pela API.

## Defeitos encontrados

| # | Defeito | Impacto | Situação |
|---|---|---|---|
| D0 | `Program.cs` da `main` registrava `FilaGeracaoVoucher`, apagada na B30 (sobra do merge `a9a8b6f`), e tinha perdido os registros de `ILojaService` e `ICanalService` | A `main` não compila; depois de compilar, todo `/api/v1/lojas` e `/api/v1/canais` responde 500 | **Corrigido neste PR** |
| D1 | `POST /api/v1/campanhas` cria a campanha como "Aguardando análise", mas nenhum código cria a `Solicitacao_Publicacao` | O Gestor nunca vê a campanha; só dá para publicar inserindo a solicitação no banco | Aberto |
| D2 | Não existe `GET /campanhas/{id}/desempenho`; o front (`DesempenhoCampanhaPage`) já chama essa rota | O Administrador não vê o desempenho | Aberto |
| D3 | Nenhuma operação grava `Log_Operacao` e não existe `GET /logs-operacoes`; o front (`HistoricoOperacoesPage`, Q10) já chama essa rota | O Administrador não vê o histórico | Aberto |

### Observações para a integração com o front

- No front (`developer`), login, campanhas, aprovação, vendas e vouchers ainda usam dados
  simulados. Só desempenho e histórico chamam a API, justamente as rotas de D2 e D3. Por isso,
  hoje não dá para rodar o fluxo pelas telas, nem com Playwright.
- O front monta as URLs sem `/api/v1` (`VITE_API_BASE_URL=http://localhost:5000` mais
  `/campanhas/{id}/desempenho`). No backend, algumas rotas têm o prefixo e outras não
  (`/clientes`, `/solicitacoes`, `/campanhas/{id}/regras`).
- Os contratos de desempenho e histórico no front usam snake_case (`vouchers_gerados`,
  `data_operacao`), e a API responde em camelCase.
- `GET /api/v1/vouchers/{codigo}` não devolve o histórico de status do voucher
  (`Voucher_Historico`).
