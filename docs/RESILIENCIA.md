# Resiliência em chamadas de saída

Este documento registra o estado atual da resiliência na API e a política a aplicar quando houver chamadas HTTP para sistemas externos.

## Situação atual

Não existe nenhuma chamada HTTP de saída no back-end. Não há uso de `HttpClient`, `IHttpClientFactory` nem sincronização de clientes ou produtos com outro sistema. `ProdutoId` e `CategoriaId` chegam no corpo da transação e não são validados contra um catálogo externo.

Por isso, nenhuma política de resiliência foi aplicada no código. Adicionar Polly ou tabela de falhas agora seria código sem uso.

O processamento assíncrono interno (geração de vouchers) não é uma chamada de saída e não se enquadra nesta política. Ele tem fila e retry próprios.

## Política a aplicar quando houver chamada de saída

Quando uma integração externa for criada, aplicar:

| Situação | Comportamento |
|---|---|
| Erro de conexão (`HttpRequestException`) ou timeout (`TaskCanceledException` sem cancelamento do chamador) | Retry com espera crescente (backoff exponencial com jitter) |
| Falhas seguidas acima do limiar | Circuit breaker abre e a API responde **502 Bad Gateway** (falha do upstream) ou **504 Gateway Timeout** (timeout do upstream) sem chamar o serviço externo |
| Circuit breaker aberto | Chamadas são rejeitadas imediatamente até o período de reabertura |
| Toda falha definitiva | Registrada no Postgres com endpoint, código de status, mensagem, número de tentativas e id de correlação |

Valores iniciais sugeridos: 3 tentativas de retry, espera base de 500 ms, circuit breaker com 5 falhas seguidas e 30 s de duração aberto.

## Onde aplicar

Usar `IHttpClientFactory` com a biblioteca `Microsoft.Extensions.Http.Resilience`, que já integra retry, timeout e circuit breaker:

```csharp
builder.Services.AddHttpClient<IClienteSyncClient, ClienteSyncClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Integracoes:Clientes:BaseUrl"]!);
})
.AddStandardResilienceHandler();
```

Os limites devem ficar em `appsettings.json` (seção `Integracoes`), não fixos no código.

## Mapeamento de erro para resposta

Quando a chamada externa falhar, o `GlobalExceptionHandler` deve responder:

- `BrokenCircuitException` ou falha de conexão definitiva: `502`
- `TimeoutRejectedException` ou timeout definitivo: `504`

## Registro de falhas

Ao aplicar, criar a tabela de falhas de integração no Postgres (entidade e migration próprias) com: id, nome da integração, endpoint, código de status, mensagem de erro, número de tentativas, id de correlação e data de criação. A escrita deve ser feita de forma que uma falha de gravação não derrube a resposta.
