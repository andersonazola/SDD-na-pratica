# CP-001 · Entrega: compra de produto com saldo

**Data da consolidação:** 2026-12-05  
**Branch / Base analisada:** `CP-001-compra-com-saldo` · diff consolidado `f6c6956..HEAD` (`b12a0ca`), abrangendo os commits `f806726` (Etapas 1–4: backend e testes escritos), `c5dda48` (Etapas 5–8: mobile e documentação) e `b12a0ca` (auditoria `08-validacao.md`, revisão `09-review-e-testes.md` e rodada de navegação Web `2026-12-03-rodada-01`).  
**Status da demanda:** **Em validação — NÃO concluída para encerramento formal.** O código das 8 etapas está implementado e 10/10 cenários de navegação Web passaram com evidência visual, mas permanecem pendentes evidências executáveis de compilação/tipagem (`dotnet build`, `npx tsc --noEmit`), execução da suíte automatizada (`dotnet test`), cenários HTTP fora da UI padrão (`CAC-07`, `CAC-08`, `CAC-09`), validação nativa Android/iOS e registro de aprovação formal (`D-00`/`P0`).

**Fontes rastreadas:** [`02-historia-rica.md`](02-historia-rica.md), [`03-criterios-de-aceite.md`](03-criterios-de-aceite.md), [`06-plan.md`](06-plan.md), [`07-plano-execucao.md`](07-plano-execucao.md), [`07-execucao.md`](07-execucao.md), [`08-validacao.md`](08-validacao.md), [`09-review-e-testes.md`](09-review-e-testes.md) e [`evidencias/navegacao/2026-12-03-rodada-01/relatorio.md`](evidencias/navegacao/2026-12-03-rodada-01/relatorio.md).

---

## 1. Problema

Antes da CP-001, o CardPlay permitia solicitar cartão virtual, realizar recargas simuladas, consultar o histórico de recargas e visualizar o catálogo de 6 produtos (com o botão **Usar cartão** desabilitado em `"Em breve"`), mas o cliente não conseguia gastar os créditos acumulados (`02-historia-rica.md` §1–§3).

A demanda busca fechar o ciclo recarga → compra atendendo às regras confirmadas (`02-historia-rica.md` §4–§7):

- **RN01:** compra de 1 unidade de 1 único produto do catálogo pelo preço cadastrado.
- **RN02:** identificação do cartão, seleção do produto, exibição do produto e do valor a debitar e confirmação explícita antes do débito.
- **RN03:** exigência de cartão e produto existentes e `saldo >= preço` (aceitando saldo final `R$ 0,00` e nunca negativo).
- **RN04:** efetivação conjunta do débito no saldo e do registro no histórico (produto, quantidade, valor, data e hora), sem deixar débito sem registro nem registro sem débito em caso de falha.

**Fora do escopo confirmado:** carrinho, múltiplas unidades, cancelamento, estorno, estoque, checkout bancário, autenticação/PAN/CVV e totalizadores/relatórios de gastos (`02-historia-rica.md` §4, `AGENTS.md`, `docs/backlog.md`).

---

## 2. Solução

A solução implementada segue a arquitetura em camadas do projeto (`Api → Application/Repository/Domain`, `Domain` isolado e `CardPlay.Services` sem uso) e operacionaliza as decisões técnicas de [`07-plano-execucao.md`](07-plano-execucao.md) §1 (`D-01` a `D-14`):

- **Domínio (`D-01`, `D-06`):** `MovimentacaoCartao` foi ampliada com `TipoMovimentacao` (`Recarga = 1`, `Compra = 2`) e campos anuláveis `ProdutoId`, `NomeProduto` e `Quantidade`. `Cartao.Comprar(Produto)` valida `produto.Disponivel` e `produto.Preco > 0` (`ProdutoIndisponivelException`) e `Saldo >= produto.Preco` (`SaldoInsuficienteException`) antes de debitar `Saldo` (mantendo `private set`) e registrar a movimentação de compra (`Quantidade = 1`, `DataHora = DateTime.UtcNow`) no mesmo método.
- **Aplicação e contrato HTTP (`D-04`, `D-05`, `D-07`, `D-10`):** `CartaoServico.ComprarAsync` (injetando `IProdutoRepositorio`) busca cartão e produto no servidor, utiliza sempre o preço cadastrado (`D-04`), chama `cartao.Comprar(produto)`, adiciona a movimentação e persiste tudo em um único `SalvarAlteracoesAsync`. O endpoint `POST /api/cartoes/{id:guid}/compras` em `CartoesController` recebe `{ "produtoId": "..." }` e devolve `200 OK` com `CartaoResposta`. `TratadorExcecoes` mapeia erros de negócio para `400`/`404` em `ProblemDetails` e padroniza erros inesperados (`500`) com mensagem fixa segura (`"Não foi possível concluir a operação. Tente novamente."`, `Type = "ErroInterno"`), eliminando o vazamento anterior de `exception.Message` (`RSK-08`).
- **Persistência compatível e UTC (`D-01`, `D-12`):** migration `20261129002143_AdicionarCamposCompraMovimentacao` adiciona apenas 4 colunas (`NomeProduto`, `ProdutoId`, `Quantidade` anuláveis e `Tipo` com `defaultValue: "Recarga"`), preservando recargas legadas e a migration inicial. `MovimentacaoCartaoConfiguracao` força `DateTimeKind.Utc` na leitura de `DataHora`.
- **Mobile (`D-02`, `D-03`, `D-08`, `D-11`):** `CardProduto` ativa **Usar cartão** em `cores.laranja` para produtos disponíveis (ou **Indisponível** em `cores.azulSuave`). Sem cartão salvo no `AsyncStorage`, `TelaCatalogo` exibe aviso orientando criar cartão e mantém os botões desabilitados. O toque abre `ModalConfirmacaoCompra` com ícone, nome, descrição, `1 unidade`, valor a debitar e saldo atual, botão **Cancelar** sem débito, trava `disabled={enviando}` durante envio e erros em `cores.coral`. Em `CartaoContexto.comprar`, `setCartao(atualizado)` ocorre antes do `try/catch` de `listarMovimentacoes` (mitigando `RSK-09`). `TelaMovimentacoes` unifica o histórico exibindo compras (`-` em `cores.azul`, produto e `Compra · 1 un.`) e recargas (`+` em `cores.laranja`).

**Nota de governança sobre decisões:** as decisões técnicas `D-01` a `D-14` foram documentadas como fechadas em [`07-plano-execucao.md`](07-plano-execucao.md) §1 e aplicadas no código, mas **não há registro de aprovação formal pelo responsável de negócio (`D-00`/`P0`)**; [`02-historia-rica.md`](02-historia-rica.md) e [`03-criterios-de-aceite.md`](03-criterios-de-aceite.md) continuam com status de rascunho.

---

## 3. Alterações

O diff consolidado `f6c6956..HEAD` altera **61 arquivos** (4.096 inserções, 67 remoções), preservando `CardPlay.Services`, a migration inicial `20260917150057_Inicial.cs`, o seed de 6 produtos, `mobile/src/config/ambiente.ts`, `mobile/src/tema/cores.ts`, `NavegacaoAbas.tsx`, `usePaddingTela.ts` e `docs/exemplo-prompt-criacao.md`.

### 3.1 Principais arquivos e fluxos alterados

| Camada / Commit | Arquivos principais | O que mudou |
|---|---|---|
| **Domínio** (`f806726`) | `backend/src/CardPlay.Domain/Entidades/Cartao.cs`, `MovimentacaoCartao.cs`, `TipoMovimentacao.cs` *(novo)*; `Excecoes/SaldoInsuficienteException.cs`, `ProdutoNaoEncontradoException.cs`, `ProdutoIndisponivelException.cs` *(novos)* | Método `Cartao.Comprar(Produto)`, fábrica `MovimentacaoCartao.CriarCompra`, enum `TipoMovimentacao` e exceções de domínio dedicadas. |
| **Aplicação** (`f806726`) | `backend/src/CardPlay.Application/Servicos/CartaoServico.cs`, `Contratos/Servicos/ICartaoServico.cs`, `Contratos/Repositorios/IProdutoRepositorio.cs`, `Dtos/CompraRequisicao.cs` *(novo)*, `Dtos/MovimentacaoResposta.cs`, `Mapeamentos/MapeadorCartao.cs` | Orquestração `ComprarAsync`, contrato `ObterPorIdAsync`, DTO de compra e ampliação de `MovimentacaoResposta` (`Tipo`, `ProdutoId`, `NomeProduto`, `Quantidade`). |
| **Repositório** (`f806726`) | `backend/src/CardPlay.Repository/Repositorios/ProdutoRepositorio.cs`, `Configuracoes/MovimentacaoCartaoConfiguracao.cs`, `Migrations/20261129002143_AdicionarCamposCompraMovimentacao.cs` *(novo)*, `.Designer.cs` *(novo)*, `CardPlayDbContextModelSnapshot.cs` | Consulta de produto por id (`AsNoTracking`), mapeamento dos novos campos + conversão UTC na leitura e migration compatível com recargas existentes. |
| **API** (`f806726`) | `backend/src/CardPlay.Api/Controllers/CartoesController.cs`, `Tratamento/TratadorExcecoes.cs`, `CardPlay.Api.http` | Endpoint `POST /api/cartoes/{id:guid}/compras`, mapeamento `400`/`404`/`500` seguro em `ProblemDetails` e requisição de exemplo. |
| **Testes escritos** (`f806726`) | `backend/tests/CardPlay.Tests/CartaoTestes.cs`, `CartaoServicoTestes.cs`, `CompraPersistenciaTestes.cs` *(novo)* | +19 métodos de teste (21 casos; total de 28 métodos / 34 casos na suíte), incluindo 6 testes SQLite reais com migration e rollback via trigger. *(Execução não comprovada.)* |
| **Mobile** (`c5dda48`) | `mobile/src/tipos/index.ts`, `api/cartaoApi.ts`, `estado/CartaoContexto.tsx`, `componentes/CardProduto.tsx`, `componentes/ModalConfirmacaoCompra.tsx` *(novo)*, `telas/TelaCatalogo.tsx`, `telas/TelaMovimentacoes.tsx` | Contrato TS atualizado, `cartaoApi.comprar`, ação `comprar` no contexto, botão ativo no catálogo, modal de pré-confirmação e exibição unificada de compras/recargas no histórico. |
| **Documentação e registros** (`f806726`, `c5dda48`, `b12a0ca`) | `AGENTS.md`, `README.md`, `docs/architecture.md`, `docs/backlog.md`, `docs/product.md`, `docs/ui.md`; `docs/demandas/CP-001-compra-com-saldo/07-execucao.md`, `07.1-execucao.md`, `08-validacao.md`, `09-review-e-testes.md`, `evidencias/navegacao/2026-12-03-rodada-01/` (`relatorio.md`, `relatorio.html`, 18 PNGs) | Alinhamento documental da funcionalidade, histórico de revisões de execução, auditoria estática, revisão de código e relatório da rodada de navegação Web. |

### 3.2 Divergências identificadas entre registros e mudança real

1. **Declaração de conclusão antes das validações obrigatórias:** `c5dda48` declara *"Implementação completa"* e `docs/backlog.md:L5` marca *"CP-001 — Implementada"*, mas o checklist final de [`07-plano-execucao.md`](07-plano-execucao.md#L374-L387) segue 100% desmarcado (`- [ ]`), todas as 7 revisões em [`07-execucao.md`](07-execucao.md) apontaram ausência de evidência executável e não há registro de `dotnet build`, `dotnet test` ou `npx tsc --noEmit`.
2. **Desatualização de [`08-validacao.md`](08-validacao.md) em relação a `b12a0ca`:** `08-validacao.md` (levantado em `2026-12-01` sobre `c5dda48`) registra ausência total de execução em runtime; posteriormente, em `2026-12-03` (`b12a0ca`), foi executada a rodada de navegação Web (`2026-12-03-rodada-01`, 10/10 cenários), refletida em [`09-review-e-testes.md`](09-review-e-testes.md#L244-L260), sem atualização retroativa de `08-validacao.md`.
3. **Gate 0 de [`06-plan.md`](06-plan.md) vs. execução:** `06-plan.md` (§2 e §4 Etapa 0) exigia fechamento formal de `D-00`–`D-14` antes do código; `07-plano-execucao.md` adotou `D-01`–`D-14` sem registrar quem aprovou `D-00`/`P0`.
4. **Inconsistência pontual em `docs/ui.md`:** `docs/ui.md:L17` ainda lista `"botão futuro"` para o token `azul`, contradizendo `docs/ui.md:L36` (botão **Usar cartão** ativo em `laranja`).
5. **Ruído de artefatos fora do plano:** remoção de `05-analise-de-impacto.zip` (`f806726`) e criação/remoção de `07.1-execucao.zip` (`f806726`/`c5dda48`) sem justificativa; trecho de FAQ do curso colado acidentalmente em [`evidencias/navegacao/2026-12-03-rodada-01/relatorio.md`](evidencias/navegacao/2026-12-03-rodada-01/relatorio.md#L11-L36).

---

## 4. Validação

### 4.1 O que foi efetivamente executado vs. o que permanece pendente

| Verificação | Estado real | Evidência observada | Pendência / Limite |
|---|---|---|---|
| **Navegação Web ponta a ponta** (`2026-12-03-rodada-01`, `c5dda48`, Chrome local, Expo Web `localhost:8081` + API `localhost:5080` + SQLite) | **Executado e aprovado (10/10)** | `CEN-01` a `CEN-10` passaram (0 falhas, 18 PNGs em `evidencias/navegacao/2026-12-03-rodada-01/imagens/`). Confirmou `Database.Migrate()` sem `PendingModelChangesWarning` (`REV-07` descartada), `dataHora` com sufixo `Z` convertido para BRT (`REV-08` OK), modal sem corte em `360×640` (`REV-10`), responsividade `< 720px` / `>= 720px` (`PRE-11`), barra inferior (`PRE-12`) e regressão de criação/recarga (`PRE-01`–`PRE-05`). | Cobre apenas Expo Web no Chrome Windows; não cobre Android/iOS nativo nem cenários HTTP fora da UI padrão. |
| **`dotnet build backend/CardPlay.sln`** | **Não confirmado** | Sem saída registrada. Apenas indício indireto de binários locais datados de `2026-11-30` (`08-validacao.md` §5) e subida da API na rodada Web (`dotnet run --no-restore`). | Rodar e registrar saída limpa (`0` erros/warnings). |
| **`dotnet test backend/CardPlay.sln`** | **Não confirmado** | 28 métodos (34 casos: 9 antigos + 19 novos) escritos em `CardPlay.Tests`, mas **0 execuções comprovadas** (sem `.trx`, `TestResults/` ou log). | Rodar e registrar aprovação integral (incluindo regressão dos 3 testes alterados em `CartaoServicoTestes` e `CompraPersistenciaTestes`). |
| **`cd mobile && npx tsc --noEmit`** | **Não confirmado** | Nenhuma saída registrada (`08-validacao.md` §5). | Rodar e registrar `0` erros TypeScript. |
| **Bateria HTTP direta / OpenAPI (Gate 4)** | **Parcial (apenas fluxos da UI)** | Na rodada Web, observaram-se `POST /compras` (`200` e `400` saldo insuficiente) e `GET /movimentacoes` (`200` com sufixo `Z`). | Faltam chamadas registradas para cartão inexistente (`404`), produto inexistente (`404`), produto indisponível (`400`), payload `{}` (`REV-05`) e `GET /openapi/v1.json`. |

### 4.2 Rastreabilidade aos critérios de aceite (`CAC-01` a `CAC-11`)

| Critério (`03`) | Evidência observada em execução | Cobertura automatizada escrita (`CardPlay.Tests`) | Estado consolidado | Pendência para fechamento |
|---|---|---|---|---|
| **CAC-01** · Compra com saldo suficiente (`R$ 50 → 30` / 1 registro) | **Observado** em `CEN-04` (`R$ 20,00 - R$ 8,50 = R$ 11,50`, 1 registro no histórico, `200 OK`) | Escrito (`CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`) — **não executado** | **Parcialmente comprovado** | Executar `dotnet test` (cobre também o exemplo `50 → 30`). |
| **CAC-02** · Conteúdo do registro (produto, qtd, valor, data/hora) | **Observado** em `CEN-04` e `CEN-06` (`Café especial`, `Compra · 1 un.`, `- R$ 8,50`, `dataHora` com `Z` → `03/12/2026, 23:23`) | Escrito (`CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`) — **não executado** | **Parcialmente comprovado** | Executar `dotnet test`; formalizar `P6`/`P10` (`D-00`). |
| **CAC-03** · Produto e valor visíveis antes da confirmação | **Observado** em `CEN-03` e `CEN-09` (modal exibe produto, `1 unidade`, valor e saldo; **Cancelar** não debita) | Sem teste automatizado (UI mobile) | **Observado na Web** | Validar `npx tsc --noEmit` e, se exigido, Android/iOS nativo. |
| **CAC-04** · 1 unidade de 1 produto pelo preço cadastrado | **Observado** em `CEN-04` (`POST` envia apenas `produtoId`; servidor debita preço cadastrado e grava `quantidade: 1`) | Escrito — **não executado** | **Parcialmente comprovado** | Executar `dotnet test`. |
| **CAC-05** · Saldo exatamente igual ao preço (`→ R$ 0,00`) | **Observado** em `CEN-06` (`Lanche da tarde`, `R$ 18,75 → R$ 0,00`, 4º registro no histórico) | Escrito em domínio/serviço (sem caso dedicado em SQLite) — **não executado** | **Parcialmente comprovado** | Executar `dotnet test`. |
| **CAC-06** · Saldo menor que o preço (saldo insuficiente) | **Observado** em `CEN-05` e `CEN-07` (`400 ProblemDetails`, mensagem em `coral`, saldo e histórico inalterados) | Escrito — **não executado** | **Parcialmente comprovado** | Executar `dotnet test`. |
| **CAC-07** · Cartão inexistente | **Apenas estado sem cartão na UI** (`CEN-01`); `POST /compras` com id inexistente (`404`) **não executado** | Escrito em `CartaoServicoTestes` — **não executado** | **Não comprovado para API** | Executar `dotnet test` + chamada HTTP `404` com cartão inexistente. |
| **CAC-08** · Produto inexistente (e indisponível por `D-06`) | **Não executado** na rodada Web (seed tem todos os 6 produtos disponíveis) | Escrito (`CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`) — **não executado** | **Não comprovado** | Executar `dotnet test` + chamada HTTP `404` (e `400` se simulado). |
| **CAC-09** · Falha ao efetivar débito ou registro (rollback + erro) | **Não executado** na rodada Web | Escrito em `CompraPersistenciaTestes` (trigger SQLite) — **não executado**; sem teste automatizado de `500` HTTP | **Não comprovado** | Executar `CompraPersistenciaTestes` e confirmar comportamento `500` seguro. |
| **CAC-10** · Débito e registro andam juntos | **Observado no caminho feliz e erros de saldo** (`CEN-03`–`CEN-08`, incluindo `F5`), mas **não em falha de persistência** | Escrito (incluindo rollback SQLite) — **não executado** | **Parcialmente comprovado** | Executar `CompraPersistenciaTestes` para comprovar rollback. |
| **CAC-11** · Saldo nunca fica negativo | **Observado em tentativas isoladas** (`CEN-05`–`CEN-07`) | Escrito para tentativas isoladas — **não executado**; concorrência (`P7`/`D-09`) fora do escopo | **Parcialmente comprovado (isolado)** | Executar `dotnet test`; manter limitação de concorrência (`REV-02`) documentada. |

### 4.3 O que não foi verificado na preparação desta entrega

- Por restrição explícita, **nenhum comando de build, teste ou execução foi rodado** durante a consolidação deste documento.
- Arquivos gerados/extensos ou de etapas anteriores não abertos integralmente nesta consolidação: `20261129002143_AdicionarCamposCompraMovimentacao.Designer.cs`, `relatorio.html`, os 18 arquivos PNG (verificados por presença no diff e referências em `relatorio.md`), `01-entendimento.md`, `04-exploracao-repositorio.md`, `05-analise-de-impacto.md`, `07.1-execucao.md` (integral), `CardPlay_Historia_de_Usuario_Visual.pdf` e o banco binário `cardplay.db`.

---

## 5. Riscos

| Prioridade | Ref. | Risco / Limitação conhecida | Impacto e estado atual |
|---|---|---|---|
| **Crítica** | `REV-01` | Ausência de execução registrada de `dotnet build`, `dotnet test` e `npx tsc --noEmit` | Impede comprovar ausência de regressão (inclusive nos 3 testes alterados de `CartaoServicoTestes`) e a aprovação de `CAC-07`, `CAC-08` e `CAC-09` (rollback SQLite). |
| **Alta** *(aceita por `D-09`)* | `REV-02` / `P7` | Sem controle de concorrência otimista em `Cartao.Saldo` (`CartaoConfiguracao.cs`) | Duas requisições `POST /compras` simultâneas no mesmo cartão podem sobrescrever `Saldo` e gerar duas movimentações para um único débito, violando `CAC-10`/`CAC-11`. Exige ciência explícita do decisor. |
| **Média** | `REV-03` | Janela sub-frame de duplo toque em `TelaCatalogo.tsx:L21, L69-L74` | `enviandoCompra` usa `useState` sem guarda síncrona (`useRef`); combinado à ausência de idempotência no servidor (`D-08`), duplo toque muito rápido pode disparar duas compras. |
| **Média** | `REV-04` | Falha isolada no `GET /movimentacoes` pós-compra deixa aba Histórico desatualizada | `CartaoContexto.comprar` suprime erro do `GET` (correto para `RSK-09`), mas `TelaMovimentacoes.tsx` não recarrega ao focar nem oferece atualização manual. |
| **Baixa** | `REV-05`, `REV-06`, `REV-09`, `REV-10`, `REV-12` | Limitações pontuais de API, teste e UX | Payload `{}` retorna `404` em vez de `400`; `"botão futuro"` residual em `docs/ui.md:L17`; possível flakiness por empate de `DateTime.UtcNow` em `CompraPersistenciaTestes.cs:L61-L77`; clique no backdrop não fecha o modal; seed sem item `Disponivel = false` dificulta teste manual de `D-06`. |
| **Limitação de validação** | — | Plataforma e governança | Evidência visual cobre apenas Expo Web (não Android/iOS nativo); falta registro nominal do aprovador `D-00`/`P0`. |

---

## 6. Próximos passos

Os itens abaixo estão **separados do que foi entregue** e não foram executados nesta preparação:

### Obrigatórios antes de declarar CP-001 concluída
1. Executar e registrar saídas de `dotnet build backend/CardPlay.sln`, `dotnet test backend/CardPlay.sln` (com log ou `--logger trx`) e `cd mobile && npx tsc --noEmit`.
2. Executar e registrar bateria HTTP direta em `http://localhost:5080` cobrindo `CAC-07` (`404` cartão inexistente), `CAC-08` (`404` produto inexistente e `400` indisponível, se simulado) e `GET /openapi/v1.json`.
3. Atualizar o checklist em [`07-plano-execucao.md`](07-plano-execucao.md#L374-L387) com links às evidências obtidas e registrar a decisão de governança sobre `D-00`/`P0` (e atualização de status de `02`/`03`).

### Decisões de ajuste pré-entrega (dependem do responsável humano)
4. Decidir se entram antes do merge: trava síncrona `useRef` contra duplo toque (`REV-03`), atualização/refresh em `TelaMovimentacoes` (`REV-04`), validação `400` para `ProdutoId == Guid.Empty` (`REV-05`), remoção de `"botão futuro"` em `docs/ui.md:L17` (`REV-06`), limpeza do trecho de FAQ colado em `evidencias/navegacao/2026-12-03-rodada-01/relatorio.md:L11-L36` e validação manual em Android/iOS nativo.

### Evoluções futuras (backlog, fora de CP-001)
5. Somente quando demandados com novos critérios: controle de concorrência otimista em `Cartao.Saldo` (`D-09`), chave de idempotência no servidor (`D-08`), totalizadores/filtros de gastos (`P8`/`D-11`), carrinho/múltiplas unidades, cancelamento/estorno e suíte automatizada no mobile.
