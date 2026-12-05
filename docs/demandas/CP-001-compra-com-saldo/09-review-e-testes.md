# CP-001 · Revisão pré-entrega e análise de testes: compra de produto com saldo

**Data da revisão:** 2026-12-03  
**Base analisada:** Diff consolidado `f6c6956..HEAD` (commits `f806726` e `c5dda48`), arquitetura de referência em `04-exploracao-repositorio.md`, critérios de aceite em `03-criterios-de-aceite.md`, plano em `06-plan.md` / `07-plano-execucao.md` e levantamento de evidências em `08-validacao.md`.  
**Natureza deste documento:** Revisão de código orientada a risco e análise de cobertura de testes, sem alteração de código, testes ou configurações e sem execução de comandos de build/teste. Nenhuma sugestão abaixo foi aplicada nem deve ser tratada como regra aprovada sem decisão humana.

---

## 1. Resumo executivo da revisão

- **Aderência arquitetural:** A implementação respeita a direção de dependências de `04-exploracao-repositorio.md` e `AGENTS.md` (`Api → Application/Repository/Domain`, `Domain` isolado, `CardPlay.Services` intacto, API devolvendo DTOs, HTTP isolado em `mobile/src/api/`, URL em `ambiente.ts`, paleta 100% em `cores.ts`). Em segurança, `TratadorExcecoes.cs` corrigiu o vazamento anterior de `exception.Message` em erros `500` (`RSK-08`).
- **Bloqueio principal antes da entrega:** Conforme registrado em `08-validacao.md`, **nenhum teste existente ou novo possui execução comprovada**, e não há evidência verificável de `dotnet build`, `dotnet test`, `npx tsc --noEmit`, bateria HTTP real ou validação visual no app. Assim, **não é possível afirmar que os 9 testes anteriores não sofreram regressão nem que a compra funciona em runtime**.
- **Distribuição dos achados:**
  - **6 problemas confirmados** (1 Crítico/bloqueante de entrega, 1 Alto condicionado à decisão `D-09`, 2 Médios, 2 Baixos);
  - **4 hipóteses a investigar** (1 Alta, 1 Média, 2 Baixas);
  - **2 melhorias opcionais** (não bloqueantes);
  - **2 falsos positivos descartados** após leitura integral dos arquivos envolvidos.

---

## 2. Achados da revisão

### 2.1 Problemas confirmados

#### REV-01 · Ausência de evidências de execução de build, testes e runtime frente à declaração de entrega
- **Classificação:** Problema confirmado (processo / validação pré-entrega)
- **Prioridade:** **Crítica** — impede confirmar ausência de regressão nos fluxos existentes (`PRE-01`–`PRE-16`) e bloqueia a comprovação de todos os critérios `CAC-01` a `CAC-11`.
- **Localização:** `docs/backlog.md:L5`, commit `c5dda48`, `docs/demandas/CP-001-compra-com-saldo/07-plano-execucao.md:L374-L387`, `07-execucao.md:L11-L17`, `08-validacao.md` (§1, §5, §6).
- **Evidência:** `docs/backlog.md` declara *"CP-001 — Implementada"* e o commit `c5dda48` declara *"Implementação completa"*, porém não há nenhum log de `dotnet build`, `dotnet test` (sem `.trx` ou `TestResults/`), `npx tsc --noEmit`, chamada HTTP ou captura do app. Os arquivos locais `backend/src/CardPlay.Api/cardplay.db` (`2026-11-21 12:51:37`) e `mobile/.expo/dev/logs/start.log` (`2026-11-21 12:46:42`) precedem CP-001. Os 3 testes anteriores de `CartaoServicoTestes.cs` tiveram o construtor alterado no diff (`L15, L28, L47`) e não há prova de que continuam passando.
- **Condição de ocorrência:** Entrega/merge no estado atual sem executar a bateria da Etapa 8.
- **Comportamento afetado e impacto:** Qualquer falha de compilação TypeScript, `PendingModelChangesWarning` no EF Core, erro de serialização HTTP ou regressão em recarga/histórico só seria descoberto após a entrega, violando explicitamente a seção **Validação** de `AGENTS.md`.
- **Forma de confirmação:** Executar e registrar as saídas de `dotnet build backend/CardPlay.sln`, `dotnet test backend/CardPlay.sln`, `cd mobile && npx tsc --noEmit`, bateria HTTP contra `http://localhost:5080` e validação manual no Expo.

---

#### REV-02 · Condição de corrida em compras simultâneas sobre o mesmo cartão
- **Classificação:** Problema confirmado (limitação estrutural conhecida — fora do escopo por `D-09`)
- **Prioridade:** **Alta** — sob requisições simultâneas, permite violar os invariantes `CAC-10` (débito e registro juntos) e `CAC-11` (saldo nunca negativo).
- **Localização:** `backend/src/CardPlay.Application/Servicos/CartaoServico.cs:L49-L65`, `backend/src/CardPlay.Repository/Repositorios/CartaoRepositorio.cs:L17-L22`, `backend/src/CardPlay.Repository/Configuracoes/CartaoConfiguracao.cs:L22-L25`.
- **Evidência:** `CartaoConfiguracao` não declara `IsConcurrencyToken()` em `Saldo` nem coluna de versão; `CartaoRepositorio.ObterPorIdAsync` lê o cartão sem bloqueio/transação explícita; `CartaoServico.ComprarAsync` faz leitura → validação em memória (`Saldo < produto.Preco`) → `Saldo -= produto.Preco` → `SaveChangesAsync`.
- **Condição de ocorrência:** Duas requisições `POST /api/cartoes/{id}/compras` simultâneas para o mesmo cartão (ex.: saldo R$ 20,00 e produto R$ 20,00) chegam antes do primeiro `SaveChangesAsync` concluir.
- **Comportamento afetado e impacto:** Ambas leem `Saldo = 20,00`, passam na validação, gravam `Saldo = 0,00` (último `UPDATE` sobrescreve o primeiro) e inserem **duas** movimentações de compra de R$ 20,00 — gerando R$ 40,00 em compras registradas para apenas R$ 20,00 debitados (ou saldo inconsistente com o somatório do histórico).
- **Forma de confirmação:** Disparo paralelo de duas requisições `POST /api/cartoes/{id}/compras` com saldo suficiente apenas para uma unidade, verificando saldo final e contagem de movimentações no SQLite.
- **Relação com decisões:** `07-plano-execucao.md` (§1 `D-09`) optou por deixar controle de concorrência fora deste ciclo simples. A entrega só deve prosseguir com ciência explícita do decisor sobre este limite.

---

#### REV-03 · Janela de duplo toque na confirmação de compra antes do re-render do React
- **Classificação:** Problema confirmado
- **Prioridade:** **Média** — compromete parcialmente a mitigação `D-08` (proteção contra duplo toque na UI) e, combinada com `REV-02` e ausência de idempotência no servidor, pode disparar duas compras com um duplo toque rápido.
- **Localização:** `mobile/src/telas/TelaCatalogo.tsx:L21, L69-L74`.
- **Evidência:**
  ```ts
  const [enviandoCompra, setEnviandoCompra] = useState(false);
  ...
  async function aoConfirmarCompra() {
    if (!produtoSelecionado || enviandoCompra) {
      return;
    }
    setEnviandoCompra(true);
  ```
  Como `enviandoCompra` é estado React (`useState`), a atualização só reflete no próximo ciclo de renderização; não há guarda síncrona via `useRef`.
- **Condição de ocorrência:** Usuário toca duas vezes em **"Confirmar compra"** em intervalo muito curto (no mesmo frame/tick, antes de o React aplicar `disabled={enviando}` no `Pressable`).
- **Comportamento afetado e impacto:** Ambas as chamadas leem `enviandoCompra === false` e disparam duas requisições `POST /api/cartoes/{id}/compras` em paralelo.
- **Forma de confirmação:** Inspecionar requisições de rede em teste de duplo clique rápido (ou teste unitário/automatizado disparando `onConfirmar` duas vezes sincronamente antes do `flush` de render).

---

#### REV-04 · Histórico sem recuperação na aba `TelaMovimentacoes` se o `GET /movimentacoes` falhar após a compra
- **Classificação:** Problema confirmado
- **Prioridade:** **Média** — afeta a consistência visual de `CAC-01` e `CAC-02` no app quando ocorre falha transitória de rede logo após o `POST`.
- **Localização:** `mobile/src/estado/CartaoContexto.tsx:L107-L113`, `mobile/src/telas/TelaMovimentacoes.tsx:L7-L59`.
- **Evidência:** `CartaoContexto.comprar` atualiza `setCartao(atualizado)` e envolve `cartaoApi.listarMovimentacoes(cartao.id)` em `try { ... } catch {}` vazio (corretamente mitigando `RSK-09` para não exibir erro de compra já efetivada). Porém, `TelaMovimentacoes.tsx` apenas lê `{ cartao, movimentacoes } = useCartao()`, não chama `atualizar()` ao montar/focar a aba e não oferece botão ou *pull-to-refresh* para recarregar o histórico.
- **Condição de ocorrência:** `POST /api/cartoes/{id}/compras` retorna `200 OK`, mas o `GET /api/cartoes/{id}/movimentacoes` imediatamente subsequente falha por oscilação de rede ou indisponibilidade momentânea.
- **Comportamento afetado e impacto:** O usuário vê `"Compra realizada com sucesso."` e o saldo reduzido, mas ao abrir a aba **Histórico** não encontra o registro da compra (nem há aviso de histórico desatualizado ou meio manual de atualizar sem fechar e reabrir o app ou fazer outra operação).
- **Forma de confirmação:** Simular falha apenas no `GET /api/cartoes/{id}/movimentacoes` após `200 OK` no `POST /compras` e navegar até a aba **Histórico**.

---

#### REV-05 · Requisição sem `produtoId` (`{}`) retorna `404 Not Found` após consulta ao banco em vez de `400 Bad Request`
- **Classificação:** Problema confirmado
- **Prioridade:** **Baixa** — comportamento semanticamente impreciso em clientes externos da API; não afeta o fluxo normal do app mobile (que sempre envia `produto.id`).
- **Localização:** `backend/src/CardPlay.Application/Dtos/CompraRequisicao.cs:L3-L6`, `backend/src/CardPlay.Api/Controllers/CartoesController.cs:L51-L62`, `backend/src/CardPlay.Application/Servicos/CartaoServico.cs:L55-L59`.
- **Evidência:** `CompraRequisicao` define `public Guid ProdutoId { get; init; }` sem restrição de não vazio (`Guid.Empty`). No ASP.NET Core, o corpo `{}` é desserializado com `ProdutoId = 00000000-0000-0000-0000-000000000000`, passa pelo controller, consulta `ObterPorIdAsync(Guid.Empty)` no SQLite e lança `ProdutoNaoEncontradoException` → `404`.
- **Condição de ocorrência:** Cliente HTTP envia `POST /api/cartoes/{id}/compras` com corpo `{}` ou `{"produtoId": "00000000-0000-0000-0000-000000000000"}`.
- **Comportamento afetado e impacto:** Resposta `404` em vez de `400` para payload incompleto, com consulta desnecessária ao banco. (Ainda assim, nenhum saldo é alterado e nenhum dado sensível vaza.)
- **Forma de confirmação:** Enviar `POST /api/cartoes/{id}/compras` com `{}` contra a API local e observar status `404` e `detail` com `00000000-0000-0000-0000-000000000000`.

---

#### REV-06 · Resquício documental contraditório em `docs/ui.md`
- **Classificação:** Problema confirmado (documentação)
- **Prioridade:** **Baixa** — sem impacto em runtime; apenas inconsistência interna na tabela de tokens.
- **Localização:** `docs/ui.md:L17` vs. `docs/ui.md:L36` e `mobile/src/componentes/CardProduto.tsx:L34-L39, L104-L110`.
- **Evidência:** `docs/ui.md:L17` descreve o token `azul` como `Aba ativa, “Olá!”, botão futuro`, enquanto `docs/ui.md:L36` já define o botão **Usar cartão** como ativo em `laranja` e **Indisponível** em `azulSuave`.
- **Condição de ocorrência:** Leitura da documentação de UI por novos desenvolvedores ou agentes.
- **Comportamento afetado e impacto:** Ruído menor de documentação.
- **Forma de confirmação:** Já confirmada por leitura direta de `docs/ui.md:L17, L36`.

---

### 2.2 Hipóteses a investigar (exigem execução para confirmar ou descartar)

#### REV-07 · Possível divergência modelo × snapshot (`PendingModelChangesWarning`) no EF Core 10
- **Classificação:** Hipótese a investigar
- **Prioridade:** **Alta** — se confirmada, impede a subida da API (`Program.cs:L41` executa `contexto.Database.Migrate()`) e quebra todos os testes de `CompraPersistenciaTestes.cs`.
- **Localização:** `backend/src/CardPlay.Repository/Configuracoes/MovimentacaoCartaoConfiguracao.cs:L25-L30`, `backend/src/CardPlay.Repository/Migrations/CardPlayDbContextModelSnapshot.cs:L73-L78`, `backend/src/CardPlay.Api/Program.cs:L41`.
- **Evidência:** Em `07.1-execucao.md` (`R2.5` / `R3-A`), foi registrado que `MovimentacaoCartaoConfiguracao.cs` foi editado 8 segundos após a geração da migration `20261129002143_AdicionarCamposCompraMovimentacao.cs` para incluir `.HasSentinel((TipoMovimentacao)0)`. O snapshot `CardPlayDbContextModelSnapshot.cs:L73-L78` não lista `HasSentinel`. Embora `HasSentinel` normalmente seja metadado de runtime e não altere o modelo relacional, no EF Core 10 `PendingModelChangesWarning` lança exceção por padrão em `Database.Migrate()`.
- **Condição de ocorrência:** Inicialização da API ou execução de `Database.Migrate()` nos testes de integração.
- **Comportamento afetado e impacto:** Falha imediata na inicialização da aplicação.
- **Forma de confirmação:** Executar `dotnet test backend/CardPlay.sln --filter "FullyQualifiedName~CompraPersistenciaTestes"` e subir `dotnet run --project backend/src/CardPlay.Api`.

---

#### REV-08 · Serialização JSON de `dataHora` em UTC com sufixo `Z` e exibição de fuso no mobile (`D-12` / `RSK-11`)
- **Classificação:** Hipótese a investigar
- **Prioridade:** **Média** — afeta diretamente `CAC-02` (data e hora corretas no histórico).
- **Localização:** `backend/src/CardPlay.Repository/Configuracoes/MovimentacaoCartaoConfiguracao.cs:L39-L42`, `mobile/src/util/formatacao.ts:L8-L13`, `mobile/src/telas/TelaMovimentacoes.tsx:L52`.
- **Evidência:** O conversor EF aplica `DateTime.SpecifyKind(valor, DateTimeKind.Utc)` na leitura do SQLite, e `formatarDataHora` faz `new Intl.DateTimeFormat('pt-BR', ...).format(new Date(iso))`. Em teoria, `System.Text.Json` serializa `DateTimeKind.Utc` com `Z` e `new Date("...Z")` converte para o fuso local. Porém, nenhuma resposta JSON real de `GET /api/cartoes/{id}/movimentacoes` foi observada em runtime.
- **Condição de ocorrência:** Se `dataHora` chegar sem sufixo `Z`, `new Date(iso)` interpreta como hora local e desloca o horário em 3h (em `UTC-3`).
- **Comportamento afetado e impacto:** Horário incorreto exibido no histórico do mobile.
- **Forma de confirmação:** Chamar `GET http://localhost:5080/api/cartoes/{id}/movimentacoes` após uma compra real, confirmar sufixo `Z` em `dataHora` e conferir o horário renderizado na aba **Histórico**.

---

#### REV-09 · Possível flakiness por empate de timestamp `DateTime.UtcNow` em teste de ordenação do histórico
- **Classificação:** Hipótese a investigar
- **Prioridade:** **Baixa** — risco restrito à estabilidade de um teste automatizado.
- **Localização:** `backend/tests/CardPlay.Tests/CompraPersistenciaTestes.cs:L61-L77`, `backend/src/CardPlay.Application/Servicos/CartaoServico.cs:L72-L75`.
- **Evidência:** `ListarMovimentacoes_AposMigration_ConviveComRecargaECompra` executa `RecarregarAsync` (em `PrepararCartaoComSaldoAsync`) e logo em seguida `ComprarAsync`, ambos gravando `DateTime.UtcNow`. `ListarMovimentacoesAsync` ordena apenas por `OrderByDescending(m => m.DataHora)` sem critério secundário. O teste afirma `Assert.Equal("Compra", movimentacoes.First().Tipo)`.
- **Condição de ocorrência:** Execução muito rápida em ambiente onde duas leituras consecutivas de `DateTime.UtcNow` retornem o mesmo timestamp (ex.: resolução de clock no Windows).
- **Comportamento afetado e impacto:** Falha intermitente do teste mesmo com código correto.
- **Forma de confirmação:** Executar `dotnet test --filter ListarMovimentacoes_AposMigration_ConviveComRecargaECompra` repetidamente.

---

#### REV-10 · Ergonomia e rolagem do `ModalConfirmacaoCompra` em telas muito estreitas / fontes ampliadas
- **Classificação:** Hipótese a investigar
- **Prioridade:** **Baixa** — impacto visual/usabilidade em dispositivos pequenos ou com acessibilidade de fonte aumentada.
- **Localização:** `mobile/src/componentes/ModalConfirmacaoCompra.tsx:L34-L89, L100-L117`.
- **Evidência:** O conteúdo do modal (`estilos.cartao`) está dentro de uma `View` simples sem `ScrollView`, e `fundoEscuro` não é clicável (fechamento só por **Cancelar** ou `onRequestClose`).
- **Condição de ocorrência:** Telas de altura reduzida, fonte do sistema aumentada ou descrição longa, ou usuário tentando fechar clicando fora do modal no Expo Web.
- **Comportamento afetado e impacto:** Possível corte dos botões de ação em telas muito pequenas ou fricção leve ao tentar dispensar clicando no fundo escuro.
- **Forma de confirmação:** Inspeção visual em viewport estreito (`< 360px` largura / altura reduzida) e no Expo Web.

---

### 2.3 Melhorias opcionais (não bloqueantes)

#### REV-11 · Banner de sucesso no catálogo sem botão de dispensar ou limpeza automática
- **Classificação:** Melhoria opcional
- **Prioridade:** **Baixa** — puramente de UX; não viola nenhum critério de aceite.
- **Localização:** `mobile/src/telas/TelaCatalogo.tsx:L55, L79, L108-L112`.
- **Evidência:** `mensagemSucesso` é limpa apenas quando o usuário toca em outro produto (`aoSelecionarProduto`), permanecendo fixa no topo do catálogo indefinidamente após a compra.
- **Impacto:** Nenhum funcional; apenas polimento de interface.

#### REV-12 · Ausência de produto indisponível no seed dificulta validação manual do fluxo de indisponibilidade
- **Classificação:** Melhoria opcional (testabilidade)
- **Prioridade:** **Baixa** — `PRE-14` preserva os 6 produtos atuais do seed (`ProdutoConfiguracao.cs:L34-L76`, todos com `disponivel: true`), portanto **não deve ser alterado sem aprovação**.
- **Localização:** `backend/src/CardPlay.Repository/Configuracoes/ProdutoConfiguracao.cs:L34-L76`.
- **Evidência:** Todos os 6 itens de seed têm `disponivel: true`. Logo, em execução local padrão, o botão `"Indisponível"` em `CardProduto.tsx` e o erro `400 ProdutoIndisponivelException` não são exercitáveis sem alterar um registro diretamente no SQLite.
- **Impacto:** Exige etapa manual extra (ex.: `UPDATE Produtos SET Disponivel = 0 ...` em banco de teste descartável) caso se queira validar visualmente `D-06` no app.

---

### 2.4 Falsos positivos descartados

#### FP-01 · Suposta ausência de `ValueGeneratedNever()` para `Cartao.Id` (`R3-B` em `07.1-execucao.md`)
- **Classificação:** Falso positivo
- **Localização:** `backend/src/CardPlay.Repository/Configuracoes/CartaoConfiguracao.cs:L30-L31`, `backend/src/CardPlay.Repository/Migrations/CardPlayDbContextModelSnapshot.cs:L22-L24`.
- **Evidência:** `07.1-execucao.md` (`R2.5` / `R3-B`) levantou dúvida afirmando que `CartaoConfiguracao.cs` não declarava `ValueGeneratedNever()`. A leitura integral de `CartaoConfiguracao.cs:L30-L31` confirma que `builder.Property(cartao => cartao.Id).ValueGeneratedNever();` **já estava configurado**, explicando corretamente a remoção de `.ValueGeneratedOnAdd()` no snapshot.

#### FP-02 · Suposto risco de overflow horizontal de nomes longos de produto em `TelaMovimentacoes.tsx` (`R7-B` em `07.1-execucao.md`)
- **Classificação:** Falso positivo (mitigado no código; conferência visual ainda recomendada)
- **Localização:** `mobile/src/telas/TelaMovimentacoes.tsx:L96-L106`.
- **Evidência:** `07.1-execucao.md` (`R6.5` / `R7-B`) não havia lido os estilos fora do hunk do diff. A leitura integral confirma que `itemTopo` usa `flexDirection: 'row'`, `justifyContent: 'space-between'` e `gap: 12`, e `descricao` possui `flex: 1`, permitindo quebra de linha do nome do produto sem empurrar o valor para fora da tela.

---

## 3. Estado dos testes: comprovados vs. apenas escritos vs. propostos

> [!IMPORTANT]
> Nenhuma correção nem execução de teste abaixo foi realizada ou comprovada. A tabela separa explicitamente o que **existe comprovado em execução**, o que **existe apenas escrito no diff** e o que **é apenas proposto** para decisão humana.

### 3.1 Inventário do estado atual (com base em `08-validacao.md`)

| Categoria | Quantidade / Itens | Estado comprovado | Evidência |
|---|---|---|---|
| **Testes executados e aprovados (comprovados)** | **0** | **Nenhum comprovado** | Não há `.trx`, `TestResults/` ou saída registrada de `dotnet test` em `docs/demandas/CP-001-compra-com-saldo/` (`08-validacao.md` §1, §5). |
| **Correções aplicadas e comprovadas após review** | **0** | **Nenhuma** | Nenhuma correção foi aplicada nesta etapa (restrição explícita). |
| **Testes anteriores à CP-001 (regressão)** | 9 métodos (13 casos): 6 em `CartaoTestes.cs` + 3 em `CartaoServicoTestes.cs` (construtor alterado no diff) | **Presentes no código; execução não confirmada** | `CartaoTestes.cs:L8-L76`, `CartaoServicoTestes.cs:L11-L56`. Não é possível presumir que continuam passando sem rodar `dotnet test`. |
| **Testes novos da CP-001 (escritos no diff `f806726`)** | 19 métodos (21 casos): 6 em `CartaoTestes.cs` (8 casos), 7 em `CartaoServicoTestes.cs`, 6 em `CompraPersistenciaTestes.cs` | **Presentes no código; execução não confirmada** | Leitura direta dos 3 arquivos em `backend/tests/CardPlay.Tests/`. |

### 3.2 Cobertura por camada e lacunas identificadas (propostas — não implementadas)

| Camada / Cenário | Cobertura escrita hoje | Lacuna identificada | Proposta de validação / teste (apenas sugerida) |
|---|---|---|---|
| **Domínio (`CartaoTestes`)** | `CAC-01`, `CAC-02` (em memória), `CAC-04`, `CAC-05`, `CAC-06`, `CAC-08` (indisponível/preço `<= 0`), `CAC-11` (isolado), `PRE-01`–`PRE-03`, limite 80/120 chars | Nenhuma lacuna crítica no escopo confirmado | Executar e registrar saída de `dotnet test`. |
| **Aplicação (`CartaoServicoTestes`)** | `CAC-01`, `CAC-05`, `CAC-06`, `CAC-07`, `CAC-08`, `PRE-05` (recarga sem dados de produto) | Repositório em memória tem `AdicionarMovimentacao` vazio (`L203-L205`), logo não testa persistência nem `ProdutoId == Guid.Empty` distinto de inexistente | Executar e registrar `dotnet test`; decidir sobre `REV-05` antes de adicionar teste de `Guid.Empty`. |
| **Persistência SQLite (`CompraPersistenciaTestes`)** | `CAC-01`, `CAC-02` (`Kind == Utc`), `CAC-04`, `CAC-06`, `CAC-08` (repositório), `CAC-09` (rollback via trigger), `CAC-10`, `PRE-05` (migration sobre recarga legada), `PRE-14` (seed 6 produtos) | Sem caso dedicado em SQLite real para `CAC-05` (`saldo == preço → 0.00`) nem para `CAC-07` (cartão inexistente no `DbContext`); possível flakiness em `REV-09` | Executar `CompraPersistenciaTestes` (confirma também `REV-07`); opcionalmente incluir caso de fronteira `saldo == preço` em SQLite real. |
| **Camada HTTP / API (`CartoesController`, `TratadorExcecoes`, OpenAPI)** | **0 testes automatizados** (`CardPlay.Tests` não referencia `CardPlay.Api` por `PRE-09`) | Sem comprovação automatizada ou manual de: rota `POST /api/cartoes/{id}/compras`, status `200`/`400`/`404`/`500`, `ProblemDetails` sem vazamento de `exception.Message` (`RSK-08`), `camelCase`, `dataHora` com sufixo `Z` (`REV-08`) e `/openapi/v1.json` | Executar e registrar bateria HTTP real da Gate 4 (obrigatório); opcionalmente avaliar se `PRE-09` permite projeto ou teste dedicado de API em ciclos futuros. |
| **Mobile (`tipos`, `api`, `estado`, `componentes`, `telas`)** | **0 testes automatizados** (sem script de teste em `mobile/package.json`) | Sem `npx tsc --noEmit` registrado e sem validação manual/visual de `CAC-01`, `CAC-02`, `CAC-03`, `CAC-05`, `CAC-06`, `PRE-11` (`< 720px` / `>= 720px`), `PRE-12` (barra inferior), `REV-03` (duplo toque rápido) e `REV-04` (falha no `GET /movimentacoes`) | Executar `cd mobile && npx tsc --noEmit` e realizar roteiro manual/visual completo conectado à API local; decidir se `REV-03` e `REV-04` entram antes da entrega. |
| **Concorrência (`CAC-11` / `P7`)** | **0 testes** | Não coberto (conforme `D-09`) | Manter registrado como limitação conhecida ou, se o decisor mudar `D-09`, implementar controle de concorrência + teste paralelo. |

---

## 4. Decisões pendentes para o responsável humano

Antes de aplicar correções ou aprovar a entrega, cabe decisão humana sobre:

1. **Governança e Gate 0 (`D-00` / `P0`):** Quem aprova formalmente as decisões `D-01`–`D-14` adotadas em `07-plano-execucao.md` e se `03-criterios-de-aceite.md` deve sair do status de rascunho.
2. **Aceitação de risco de concorrência (`REV-02` / `D-09`):** Confirmar que o risco de compras simultâneas permanece explicitamente aceito neste ciclo didático simples (ou priorizar controle otimista em `Cartao.Saldo`).
3. **Escopo de correções pré-entrega (`REV-03`, `REV-04`, `REV-05`, `REV-06`):**
   - Corrigir a trava síncrona de duplo toque com `useRef` em `TelaCatalogo.tsx` (`REV-03`) agora ou manter apenas `disabled={enviando}`?
   - Adicionar recuperação/atualização de histórico em `TelaMovimentacoes.tsx` (`REV-04`) agora ou aceitar o comportamento atual em caso de falha isolada do `GET`?
   - Rejeitar `ProdutoId == Guid.Empty` com `400` (`REV-05`) ou manter `404`?
   - Corrigir o texto `"botão futuro"` em `docs/ui.md:L17` (`REV-06`)?
4. **Arquivos `.zip` removidos:** Confirmar se a exclusão de `05-analise-de-impacto.zip` (`f806726`) e `07.1-execucao.zip` (`c5dda48`) foi intencional.

---

## 5. Melhorias fora do escopo (não implementar nesta demanda)

Itens observados na leitura que **não** pertencem a CP-001 (conforme `AGENTS.md`, `02-historia-rica.md` §4 e `07-plano-execucao.md` §1):

- Controle de concorrência otimista no servidor (`D-09`) e chave de idempotência HTTP no servidor (`D-08`).
- Revalidação de preço exibido vs. preço atual no servidor (`P2`, fechado em `D-04` a favor do preço cadastrado).
- Otimização de `CartaoRepositorio.ObterPorIdAsync` para não carregar `Include(c => c.Movimentacoes)` quando apenas `Saldo` precisa ser consultado/atualizado (padrão pré-existente).
- Totalizadores, filtros ou relatórios de gastos na aba Histórico (`P8` / `D-11`).
- Autenticação, autorização, carrinho, múltiplas unidades, estoque, cancelamento ou estorno.
- Introdução de suíte de testes automatizados (Jest/Testing Library) no projeto `mobile/`.

---

## 6. Limitações desta revisão

- **Sem execução de código ou comandos:** Por restrição explícita da tarefa, não foram executados `dotnet build`, `dotnet test`, `npx tsc --noEmit`, a API local nem o app Expo; portanto, toda hipótese dependente de runtime (`REV-07` a `REV-10`) permanece aberta até execução real.
- **Arquivos gerados e históricos não lidos integralmente:** `20261129002143_AdicionarCamposCompraMovimentacao.Designer.cs` não foi lido integralmente; `01-entendimento.md`, `02-historia-rica.md`, `05-analise-de-impacto.md` e o PDF original não foram abertos diretamente (as regras e decisões foram conferidas via `03-criterios-de-aceite.md`, `04-exploracao-repositorio.md`, `06-plan.md`, `07-plano-execucao.md` e `08-validacao.md`).
- **Arquivos inalterados fora do foco da compra:** `NavegacaoAbas.tsx`, `TelaCartao.tsx`, `TelaRecarga.tsx`, `usePaddingTela.ts`, `ambiente.ts`, `ProdutosController.cs` e `20260917150057_Inicial.cs` não foram relidos integralmente (verificou-se via `git diff` que não foram modificados em CP-001).
- **Ausência de garantia absoluta:** Mesmo nos pontos sem achados confirmados na leitura estática, a ausência de achado nesta revisão não substitui compilação, execução da suíte de testes e validação ponta a ponta.

---

## 7. Rodada de Validação por Navegação Web (`2026-12-03-rodada-01`)

> Registro adicionado após a revisão estática acima, preservando integralmente os achados anteriores.

- **Data / Horário:** `2026-12-03`, servidores iniciados às `22:17:38 -03:00`, navegação interativa no Google Chrome local visível de `23:16:40` a `23:42:09 -03:00`.
- **Base executada:** Branch `CP-001-compra-com-saldo` @ `c5dda48` · API ASP.NET Core (`http://localhost:5080`, SQLite local) + Expo Web (`http://localhost:8081/`).
- **Resultados:** **10 planejados · 10 executados · 10 passaram · 0 falharam · 0 bloqueados · 0 não executados** (`CEN-01` a `CEN-10`), com **18 screenshots PNG reais** capturados.
- **Impacto nas hipóteses desta revisão:**
  - **`REV-07` (Descartada em runtime):** `Database.Migrate()` aplicou `20261129002143_AdicionarCamposCompraMovimentacao` sobre `cardplay.db` sem `PendingModelChangesWarning` e a API subiu normalmente.
  - **`REV-08` (Comprovada OK em runtime):** `GET /api/cartoes/{id}/movimentacoes` retornou `dataHora` com sufixo `Z` (`"2026-12-04T02:23:21.336439Z"`), convertido corretamente para o horário local no Histórico (`03/12/2026, 23:23`).
  - **`REV-10` (Verificada em `360×640`):** `ModalConfirmacaoCompra` ficou totalmente visível e clicável sem corte ou overflow; confirmou-se que clicar no fundo escuro não fecha o modal (fechamento via botão **Cancelar**).
- **O que segue pendente:** `REV-01` (execução formal de `dotnet build`, `dotnet test` e `npx tsc --noEmit`), cenários fora da UI padrão (`CAC-07`/`CAC-08` inexistentes via API, `CAC-09` rollback SQLite, `REV-12` produto indisponível, `REV-02` concorrência), validação nativa Android/iOS e as decisões humanas da §4.
- **Artefatos da rodada:**
  - Relatório visual offline (HTML): [relatorio.html](evidencias/navegacao/2026-12-03-rodada-01/relatorio.html)
  - Relatório em Markdown: [relatorio.md](evidencias/navegacao/2026-12-03-rodada-01/relatorio.md)
  - Pasta de screenshots reais: [`evidencias/navegacao/2026-12-03-rodada-01/imagens/`](evidencias/navegacao/2026-12-03-rodada-01/imagens/)

