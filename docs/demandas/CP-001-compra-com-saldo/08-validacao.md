# CP-001 · Validação de evidências e cobertura: compra de produto com saldo

**Data do levantamento:** 2026-12-01  
**Escopo analisado:** Diff consolidado entre `f6c6956` (estado anterior à implementação de CP-001) e `HEAD` (`c5dda48`), incluindo os commits `f806726` (*"Implementaçãos das etapas 1, 2, 3 e 4."*) e `c5dda48` (*"Implementação completa de compra do produto com saldo"*), além dos documentos `03-criterios-de-aceite.md`, `06-plan.md`, `07-plano-execucao.md`, `07-execucao.md`, `07.1-execucao.md` e artefatos locais presentes no repositório.  
**Natureza deste registro:** Auditoria estática de evidências existentes. Conforme restrição do levantamento, **nenhum código, teste ou configuração foi alterado, nenhum teste foi gerado e nenhum comando de build, teste ou execução foi rodado.**

---

## 1. Resumo executivo

| Dimensão | Estado identificado | Síntese baseada em evidências |
|---|---|---|
| **Código presente** | **Presente nas 8 etapas** (39 arquivos alterados no diff `f6c6956..HEAD`) | Backend (`Domain`, `Application`, `Repository`, `Api`), testes (`CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`), mobile (`tipos`, `api`, `estado`, `componentes`, `telas`) e 6 documentos normativos estão no repositório. |
| **Compilação verificada** | **Não confirmada** (apenas indício parcial indireto no backend) | Não há log registrado de `dotnet build backend/CardPlay.sln` nem de `cd mobile && npx tsc --noEmit`. Existem binários locais (`CardPlay.Tests.dll` de `2026-11-30 23:45:57` e `CardPlay.Api.dll` de `2026-11-30 23:45:59`), que indicam que houve alguma compilação do backend nessa data, mas não comprovam saída limpa, warnings nem o estado de tipagem do mobile. |
| **Cenário testado (executado)** | **Não confirmado** | Existem 19 métodos novos de teste (21 casos contando os 3 `[InlineData]` do `[Theory]`) escritos em `CartaoTestes.cs`, `CartaoServicoTestes.cs` e `CompraPersistenciaTestes.cs`, mas **não há registro verificável da execução de `dotnet test`** (sem `.trx`, `TestResults/` ou log com totais de aprovados/reprovados). |
| **Comportamento observado (runtime)** | **Não confirmado** | Não há evidência de subida da API (`http://localhost:5080`), chamadas HTTP reais, `/openapi/v1.json` ou teste manual/visual no app Expo. Tanto `backend/src/CardPlay.Api/cardplay.db` (`2026-11-21 12:51:37`) quanto `mobile/.expo/dev/logs/start.log` (`2026-11-21 12:46:42`) precedem CP-001. |
| **Conclusão geral** | **Implementação em código concluída; validação não comprovada** | A declaração de *"Implementação completa"* (`c5dda48`) e *"CP-001 — Implementada"* (`docs/backlog.md`) **ultrapassa as evidências disponíveis**. Nenhum dos critérios `CAC-01` a `CAC-11` possui comportamento validado por execução registrada. |

---

## 2. Taxonomia de estados adotada

Para não confundir avanço declarado com comportamento validado, cada afirmação e critério é classificado em níveis distintos:

1. **Código presente:** implementação ou teste existe no diff/repositório e foi lido diretamente.
2. **Compilação verificada:** existe evidência verificável de saída de `dotnet build` e/ou `npx tsc --noEmit` no estado atual.
3. **Cenário testado (executado):** existe registro verificável de execução de teste automatizado cobrindo o cenário com resultado aprovado.
4. **Comportamento observado:** existe evidência verificável de execução real (resposta HTTP/JSON, log da API em execução, consulta ao banco real ou evidência visual/manual no app mobile) comparada ao resultado esperado.
5. **Não executado / Não confirmado:** não há evidência verificável de que a etapa ocorreu ou produziu o resultado esperado.

---

## 3. Auditoria por afirmação sobre a implementação

### AF-01 · Regras de domínio da compra, registro conjunto e exceções (`CardPlay.Domain`)
- **Afirmação verificada:** O domínio implementa `Cartao.Comprar(Produto)` validando disponibilidade, preço `> 0` e `Saldo >= produto.Preco` (nunca negativo), debitando o saldo e criando `MovimentacaoCartao` de tipo `Compra` com `ProdutoId`, `NomeProduto`, `Quantidade = 1` e `DataHora` em UTC no mesmo método, além das exceções dedicadas.
- **Critério relacionado:** `CAC-01`, `CAC-02`, `CAC-04`, `CAC-05`, `CAC-06`, `CAC-10`, `CAC-11` (tentativas isoladas); regras `RN01`, `RN03`, `RN04`; decisões `D-01`, `D-06`; preservação `PRE-01`, `PRE-02`, `PRE-03`, `PRE-07`, `PRE-08`.
- **Estado identificado:** **Código presente** | Compilação: **Não confirmada** (indício indireto por timestamp de DLL) | Cenário testado (executado): **Não confirmado** | Comportamento observado: **Não confirmado**.
- **Evidências localizáveis:**
  - Commit `f806726`: `backend/src/CardPlay.Domain/Entidades/Cartao.cs` (`L54-L72`, método `Comprar`, `Saldo` mantém `private set` em `L18`).
  - `backend/src/CardPlay.Domain/Entidades/MovimentacaoCartao.cs` (`L22-L33`, construtor privado de compra com `Tipo = TipoMovimentacao.Compra`, `Valor = produto.Preco`, `Quantidade = 1`, `DataHora = DateTime.UtcNow`, `Truncar` em 120 caracteres).
  - `backend/src/CardPlay.Domain/Entidades/TipoMovimentacao.cs` (`Recarga = 1`, `Compra = 2`).
  - `backend/src/CardPlay.Domain/Excecoes/SaldoInsuficienteException.cs`, `ProdutoNaoEncontradoException.cs`, `ProdutoIndisponivelException.cs`.
  - `07.1-execucao.md` (Revisão 1, `R1.2`–`R1.5`).
- **Resultado observado:** Por leitura do diff, todas as validações (`ArgumentNullException.ThrowIfNull`, `!produto.Disponivel || produto.Preco <= 0`, `Saldo < produto.Preco`) ocorrem antes da mutação de `Saldo -= produto.Preco` e da adição da movimentação; `Recarregar` permanece preservado com `Tipo = TipoMovimentacao.Recarga`. Não há resultado registrado de execução de build ou testes.
- **Limite do que foi comprovado:** Comprova-se apenas a **presença e coerência estática do código** em `CardPlay.Domain`. Não comprova compilação limpa nem execução das regras em runtime. Em relação a `CAC-11`, o domínio protege apenas chamadas isoladas; concorrência simultânea (`P7`/`D-09`) ficou explicitamente fora do escopo deste ciclo.
- **Pendências:** Executar e registrar saída de `dotnet build backend/CardPlay.sln` e `dotnet test backend/CardPlay.sln --filter "FullyQualifiedName~CartaoTestes"`.

---

### AF-02 · Contratos, DTOs e caso de uso na `CardPlay.Application`
- **Afirmação verificada:** A camada `Application` orquestra a compra em `CartaoServico.ComprarAsync` (buscando cartão e produto pelo servidor, delegando ao domínio, adicionando a movimentação e chamando `SalvarAlteracoesAsync` uma única vez), expõe `IProdutoRepositorio.ObterPorIdAsync`, `CompraRequisicao` e amplia `MovimentacaoResposta` + `MapeadorCartao`.
- **Critério relacionado:** `CAC-01`, `CAC-02`, `CAC-04`, `CAC-05`, `CAC-06`, `CAC-07`, `CAC-08`, `CAC-10`; decisões `D-01`, `D-04`, `D-05`, `D-10`; preservação `PRE-02`, `PRE-05`, `PRE-06`, `PRE-09`, `PRE-10`.
- **Estado identificado:** **Código presente** | Compilação: **Não confirmada** | Cenário testado (executado): **Não confirmado** | Comportamento observado: **Não confirmado**.
- **Evidências localizáveis:**
  - Commit `f806726`: `backend/src/CardPlay.Application/Contratos/Repositorios/IProdutoRepositorio.cs` (`ObterPorIdAsync`).
  - `backend/src/CardPlay.Application/Contratos/Servicos/ICartaoServico.cs` (`ComprarAsync`).
  - `backend/src/CardPlay.Application/Dtos/CompraRequisicao.cs` (`ProdutoId`), `MovimentacaoResposta.cs` (`Tipo`, `ProdutoId`, `NomeProduto`, `Quantidade`).
  - `backend/src/CardPlay.Application/Mapeamentos/MapeadorCartao.cs` (`L22-L33`).
  - `backend/src/CardPlay.Application/Servicos/CartaoServico.cs` (`L13-L19`, `L49-L65`).
  - `07.1-execucao.md` (Revisão 1, `R1.2`–`R1.6`).
- **Resultado observado:** Por leitura do diff, `ComprarAsync` busca o cartão (`CartaoNaoEncontradoException` se nulo), busca o produto (`ProdutoNaoEncontradoException` se nulo), chama `cartao.Comprar(produto)` (preço vindo do servidor, atendendo `D-04`), chama `_cartaoRepositorio.AdicionarMovimentacao(movimentacao)` e realiza um único `SalvarAlteracoesAsync`, devolvendo `CartaoResposta` (DTO). Não há resultado registrado de execução.
- **Limite do que foi comprovado:** Comprova-se apenas a estrutura de código e que `CardPlay.Services` não recebeu casos de uso. Os testes em `CartaoServicoTestes.cs` usam `CartaoRepositorioEmMemoria`, cujo `AdicionarMovimentacao` é vazio (`L203-L205`), portanto mesmo se executados não provam persistência nem rastreamento do EF Core (apenas orquestração em memória).
- **Pendências:** Executar e registrar `dotnet test backend/CardPlay.sln --filter "FullyQualifiedName~CartaoServicoTestes"` e validar persistência real na suíte de integração SQLite (`AF-04`).

---

### AF-03 · Persistência EF Core, migration compatível e UTC na leitura (`CardPlay.Repository`)
- **Afirmação verificada:** O repositório implementa `ProdutoRepositorio.ObterPorIdAsync`, configura os novos campos em `MovimentacaoCartaoConfiguracao` (incluindo `DateTimeKind.Utc` na leitura e default `Recarga` para `Tipo`) e adiciona a migration `20261129002143_AdicionarCamposCompraMovimentacao` preservando recargas anteriores e a migration inicial.
- **Critério relacionado:** `CAC-01`, `CAC-02`, `CAC-08`, `CAC-09`, `CAC-10`; decisões `D-01`, `D-12`; preservação `PRE-05`, `PRE-08`, `PRE-14`; riscos `RSK-02`, `RSK-11`, `RSK-13`.
- **Estado identificado:** **Código presente** | Compilação: **Não confirmada** | Aplicação da migration em banco real: **Não confirmada** | Comportamento observado: **Não confirmado**.
- **Evidências localizáveis:**
  - Commit `f806726`: `backend/src/CardPlay.Repository/Repositorios/ProdutoRepositorio.cs` (`L25-L30`).
  - `backend/src/CardPlay.Repository/Configuracoes/MovimentacaoCartaoConfiguracao.cs` (`L25-L43`).
  - `backend/src/CardPlay.Repository/Migrations/20261129002143_AdicionarCamposCompraMovimentacao.cs` (4 `AddColumn` em `Up`, `defaultValue: "Recarga"` para `Tipo`; 4 `DropColumn` em `Down`).
  - `backend/src/CardPlay.Repository/Migrations/CardPlayDbContextModelSnapshot.cs`.
  - Migration `20260917150057_Inicial.cs` ausente do diff `f6c6956..HEAD` (preservada).
  - `07.1-execucao.md` (Revisão 2, `R2.2`–`R2.5`, especialmente risco `R3-A`).
- **Resultado observado:** Por leitura do diff, a migration usa exclusivamente `AddColumn` com colunas de produto anuláveis e `Tipo` com default `"Recarga"`, sem recriar tabela nem apagar dados. Não há registro de execução de `dotnet tool restore`, `dotnet ef migrations add`, `dotnet ef database update` ou `Database.Migrate()`.
- **Limite do que foi comprovado:** Comprova-se apenas a estrutura da configuração EF e do arquivo de migration. **Não está comprovado** que `Database.Migrate()` executa sem `PendingModelChangesWarning` no EF Core 10 — ponto crítico porque `07.1-execucao.md` (`R2.5` / `R3-A`) registrou que `MovimentacaoCartaoConfiguracao.cs` foi editado 8 segundos após a geração da migration (para incluir `.HasSentinel((TipoMovimentacao)0)`). Também não foi comprovada a migração sobre um `cardplay.db` local legado (`backend/src/CardPlay.Api/cardplay.db` segue com `LastWriteTime` em `2026-11-21 12:51:37`).
- **Pendências:** Executar `dotnet test backend/CardPlay.sln --filter "FullyQualifiedName~CompraPersistenciaTestes"` e subir a API (`dotnet run --project backend/src/CardPlay.Api`) verificando nos logs que `Database.Migrate()` conclui sem exceção ou `PendingModelChangesWarning`.

---

### AF-04 · Suíte de testes automatizados do backend (`CardPlay.Tests`)
- **Afirmação verificada:** `README.md` (`L159`) e `AGENTS.md` (`L101-L103`) afirmam que os testes cobrem criação de cartão, recarga, regras de compra (saldo suficiente, saldo igual ao preço, insuficiente, cartão/produto inexistente e indisponível) e persistência atômica/rollback em SQLite.
- **Critério relacionado:** `CAC-01`, `CAC-02`, `CAC-04`, `CAC-05`, `CAC-06`, `CAC-07`, `CAC-08`, `CAC-09`, `CAC-10`, `CAC-11` (isolado); `D-13`; `PRE-05`, `PRE-14`.
- **Estado identificado:** **Código de teste presente** | Compilação dos testes: **Não confirmada** (apenas indício de DLL em `2026-11-30 23:45:57`) | **Execução e aprovação dos testes: Não confirmadas**.
- **Evidências localizáveis:**
  - `backend/tests/CardPlay.Tests/CartaoTestes.cs`: 6 testes anteriores + 6 novos métodos (`L78-L171`, sendo 1 `[Theory]` com 3 `[InlineData]` = 8 novos casos): recarga com `Tipo.Recarga`, compra 50→30, saldo igual ao preço→0, saldo insuficiente, produto indisponível/preço 0/preço -5, nome com 80 caracteres.
  - `backend/tests/CardPlay.Tests/CartaoServicoTestes.cs`: 3 testes anteriores (atualizados com `ProdutoRepositorioEmMemoria`) + 7 novos métodos (`L58-L148`): compra 50→30, saldo igual ao preço→0, saldo insuficiente sem salvar, cartão inexistente, produto inexistente, produto indisponível, listagem de recarga sem dados de produto.
  - `backend/tests/CardPlay.Tests/CompraPersistenciaTestes.cs`: 6 novos `[Fact]` com SQLite real em arquivo temporário (`L38-L180`): persistência conjunta em disco, convivência recarga+compra + `DateTimeKind.Utc`, migração sobre recarga legada (`Migration_PreservaRecargasGravadasAntesDaCompra`), rollback real via trigger SQLite `BEFORE INSERT ... RAISE(ABORT)` (`CAC-09`/`CAC-10`), saldo insuficiente sem gravação, `ProdutoRepositorio.ObterPorIdAsync` + 6 produtos do seed.
  - Busca por artefatos `.trx` / `TestResults` no repositório: **nenhum arquivo encontrado**.
  - `backend/tests/CardPlay.Tests/bin/Debug/net10.0/CardPlay.Tests.dll`: existe com `LastWriteTime = 2026-11-30 23:45:57`.
- **Resultado observado:** Contagem por leitura de código confirma 28 métodos de teste na suíte (9 anteriores + 19 novos, ou 34 casos expandindo `[Theory]`). **Nenhum resultado de execução (aprovados/reprovados/ignorados) foi encontrado em logs ou registros.**
- **Limite do que foi comprovado:** Código de teste presente não comprova que os testes passam nem que foram rodados. Além disso, por leitura do código de teste, identifica-se:
  - Não existe teste automatizado para `CartoesController`, `TratadorExcecoes` ou contrato HTTP/OpenAPI (`CardPlay.Tests` não referencia `CardPlay.Api`, conforme `PRE-09`).
  - Não existe teste em `CompraPersistenciaTestes.cs` para o cenário de fronteira `saldo == preço` em SQLite real (apenas em unitários de domínio e serviço).
  - Em `ListarMovimentacoes_AposMigration_ConviveComRecargaECompra` (`L61-L77`), há risco de empate de timestamp `DateTime.UtcNow` em execuções muito rápidas (`R3-C` em `07.1-execucao.md`).
- **Pendências:** Executar `dotnet test backend/CardPlay.sln` (preferencialmente com registro da saída ou `--logger trx`) e confirmar 100% de aprovação sem falhas ou warnings de modelo pendente.

---

### AF-05 · Endpoint HTTP `POST /api/cartoes/{id}/compras` e `ProblemDetails` (`CardPlay.Api`)
- **Afirmação verificada:** A API expõe `POST /api/cartoes/{id:guid}/compras` retornando `200 OK` (`CartaoResposta`), mapeia `SaldoInsuficienteException` e `ProdutoIndisponivelException` para `400`, `ProdutoNaoEncontradoException` e `CartaoNaoEncontradoException` para `404`, e erros inesperados para `500` com mensagem fixa segura (`"Não foi possível concluir a operação. Tente novamente."`) e `Type = "ErroInterno"`.
- **Critério relacionado:** `CAC-01`, `CAC-02`, `CAC-04`, `CAC-05`, `CAC-06`, `CAC-07`, `CAC-08`, `CAC-09`, `CAC-10`; decisões `D-05`, `D-07`, `D-12`; preservação `PRE-04`, `PRE-06`, `PRE-09`, `PRE-10`; risco `RSK-08`.
- **Estado identificado:** **Código presente** | Compilação: **Não confirmada** (indício indireto: `CardPlay.Api.dll` em `2026-11-30 23:45:59`) | Cenário testado: **Sem teste automatizado** | Comportamento observado (HTTP): **Não confirmado**.
- **Evidências localizáveis:**
  - Commit `f806726`: `backend/src/CardPlay.Api/Controllers/CartoesController.cs` (`L51-L62`, controller fino delegando a `_cartaoServico.ComprarAsync`).
  - `backend/src/CardPlay.Api/Tratamento/TratadorExcecoes.cs` (`L14-L33`).
  - `backend/src/CardPlay.Api/CardPlay.Api.http` (`L26-L33`).
  - `07.1-execucao.md` (Revisão 3, `R3.2`–`R3.6`).
- **Resultado observado:** Por leitura do diff, a rota, os atributos `[ProducesResponseType]` e o mapeamento no `TratadorExcecoes` correspondem ao contrato de `07-plano-execucao.md` §2, sem alterar `POST /api/cartoes/{id}/recargas` (`PRE-04`). Não há registro de subida da API, chamadas HTTP reais ou consulta a `/openapi/v1.json`.
- **Limite do que foi comprovado:** Comprova-se apenas o código-fonte. **Não estão comprovados em runtime:** roteamento real, serialização `camelCase`, presença do sufixo `Z` em `dataHora` no JSON (necessário para `D-12`/`RSK-11`), retorno real de `ProblemDetails` para `400`/`404`/`500`, comportamento para corpo vazio `{}` (`Guid.Empty` → esperado `404`, risco `R4-C`) e exposição no `/openapi/v1.json`.
- **Pendências:** Subir `dotnet run --project backend/src/CardPlay.Api --urls http://localhost:5080` e registrar requisições/respostas HTTP reais para: compra válida (`50 → 30`), `GET /movimentacoes` (conferindo `tipo: "Compra"`, `produtoId`, `nomeProduto`, `quantidade: 1`, `dataHora` com `Z`), saldo igual ao preço (`→ 0.00`), saldo insuficiente (`400`), cartão inexistente (`404`), produto inexistente (`404`), produto indisponível (`400`, se aplicável) e `GET /openapi/v1.json`.

---

### AF-06 · Tipos TypeScript, cliente HTTP e estado no mobile (`mobile/src/tipos`, `api`, `estado`)
- **Afirmação verificada:** O mobile espelha o contrato atualizado (`TipoMovimentacao`, campos opcionais em `Movimentacao`), isola `POST /api/cartoes/${id}/compras` em `cartaoApi.comprar` e expõe `comprar(produtoId)` em `CartaoContexto` atualizando `cartao` antes de recarregar `movimentacoes` em `try/catch` isolado (mitigação de `RSK-09`).
- **Critério relacionado:** `CAC-01`, `CAC-02`, `CAC-06`–`CAC-10`; decisões `D-01`, `D-02`, `D-04`, `D-05`; preservação `PRE-15`, `PRE-16`; risco `RSK-09`.
- **Estado identificado:** **Código presente** | Compilação / tipagem (`tsc --noEmit`): **Não confirmada** | Cenário testado: **Não aplicável (sem suíte automatizada no mobile)** | Comportamento observado: **Não confirmado**.
- **Evidências localizáveis:**
  - Commit `c5dda48`: `mobile/src/tipos/index.ts` (`L9-L19`).
  - `mobile/src/api/cartaoApi.ts` (`L17-L19`).
  - `mobile/src/estado/CartaoContexto.tsx` (`L14`, `L98-L118`).
  - `07.1-execucao.md` (Revisão 4, `R4.2`–`R4.6`).
- **Resultado observado:** Por leitura do diff, os nomes de campos batem com o contrato C# esperado (`produtoId`, `tipo`, `nomeProduto`, `quantidade`), HTTP permanece isolado em `mobile/src/api/` (`PRE-15`) e AsyncStorage preservado (`PRE-16`). `setCartao(atualizado)` ocorre antes do `try/catch` de `listarMovimentacoes`, evitando falso erro de compra caso apenas o `GET` falhe. Não há registro de execução de `npx tsc --noEmit`.
- **Limite do que foi comprovado:** Comprova-se apenas a escrita do código TypeScript. Sem `npx tsc --noEmit` executado e sem payloads reais da API (Gate 4), não há garantia de ausência de erro de tipagem nem de aderência em runtime ao JSON real do servidor.
- **Pendências:** Executar e registrar `cd mobile && npx tsc --noEmit` e validar o fluxo real integrado à API.

---

### AF-07 · Catálogo habilitado e modal de confirmação no mobile (`CardProduto`, `TelaCatalogo`, `ModalConfirmacaoCompra`)
- **Afirmação verificada:** O botão **Usar cartão** está habilitado em `laranja` para produtos disponíveis (quando há cartão ativo), desabilitado em `azulSuave` como **Indisponível** quando `disponivel === false`, e abre `ModalConfirmacaoCompra` exibindo produto, `1 unidade`, valor a debitar e saldo atual antes da confirmação, com trava contra duplo toque (`enviandoCompra`), botão **Cancelar** sem débito, feedback de sucesso no catálogo e erros em `cores.coral`.
- **Critério relacionado:** `CAC-01`, `CAC-03`, `CAC-04`, `CAC-05`, `CAC-06`–`CAC-09`; regra `RN02`; decisões `D-02`, `D-03`, `D-06`, `D-08`; preservação `PRE-11`, `PRE-12`, `PRE-13`.
- **Estado identificado:** **Código presente** | Compilação / tipagem (`tsc --noEmit`): **Não confirmada** | Cenário testado: **Não aplicável** | Comportamento observado (UI/runtime): **Não confirmado**.
- **Evidências localizáveis:**
  - Commit `c5dda48`: `mobile/src/componentes/CardProduto.tsx` (`L9-L41`, `L98-L122`).
  - `mobile/src/componentes/ModalConfirmacaoCompra.tsx` (`L1-L213`, integralmente lido: exibe `produto.icone`, `produto.nome`, `produto.descricaoCurta`, `"1 unidade"`, `formatarMoeda(produto.preco)`, `saldoAtual`, `erro` em `cores.coral`, botões **Cancelar** e **Confirmar compra** com `disabled={enviando}`).
  - `mobile/src/telas/TelaCatalogo.tsx` (`L13`, `L25-L26`, `L54-L137`: preserva `LARGURA_DUAS_COLUNAS = 720` e `usePaddingTela(18)`, exibe aviso sem cartão e saldo disponível em `cores.laranja`, guarda duplo toque em `L70`).
  - `07.1-execucao.md` (Revisão 5, `R5.2`–`R5.6`).
- **Resultado observado:** Por leitura do código, todos os elementos exigidos por `CAC-03` e `D-03` estão presentes nos componentes e usam exclusivamente tokens de `cores.ts`. Não há registro de `npx tsc --noEmit` nem evidência visual/manual no Expo.
- **Limite do que foi comprovado:** Código presente não comprova renderização correta em Web/Android/iOS, ausência de corte na barra inferior (`PRE-12`), responsividade real `< 720px` vs. `>= 720px` (`PRE-11`), comportamento do `Modal` em telas estreitas ou mensagens reais vindas da API.
- **Pendências:** Executar `cd mobile && npx tsc --noEmit` e realizar validação manual/visual no app conectado à API local registrando evidências de: catálogo `< 720px` e `>= 720px`, barra inferior visível, estado sem cartão, abertura do modal (`CAC-03`), **Cancelar** sem débito, compra `50 → 30` (`CAC-01`), saldo igual ao preço (`CAC-05`), saldo insuficiente exibido em `coral` (`CAC-06`) e trava contra duplo toque (`D-08`).

---

### AF-08 · Exibição da compra e preservação de recargas no histórico (`TelaMovimentacoes`)
- **Afirmação verificada:** A aba **Histórico** (`TelaMovimentacoes.tsx`) exibe compras com nome do produto, `Compra · {quantidade ?? 1} un.`, valor com sinal `-` em `cores.azul` (sem usar `cores.coral`) e data/hora formatada, mantendo recargas com `+` em `cores.laranja`.
- **Critério relacionado:** `CAC-01`, `CAC-02`; regra `RN04`; decisões `D-01`, `D-11`, `D-12`; preservação `PRE-05`, `PRE-12`, `PRE-13`; risco `RSK-01`.
- **Estado identificado:** **Código presente** | Compilação / tipagem (`tsc --noEmit`): **Não confirmada** | Comportamento observado (UI/runtime): **Não confirmado**.
- **Evidências localizáveis:**
  - Commit `c5dda48`: `mobile/src/telas/TelaMovimentacoes.tsx` (`L15-L56`, `L107-L120`).
  - `07.1-execucao.md` (Revisão 6, `R6.2`–`R6.6`).
- **Resultado observado:** Por leitura do diff, itens com `tipo === 'Compra'` exibem `nomeProduto ?? descricao`, `Compra · {quantidade ?? 1} un.`, `- {formatarMoeda(valor)}` em `cores.azul` e `formatarDataHora(dataHora)`; demais itens (recargas) mantêm `+` em `cores.laranja`. Nenhuma execução ou captura de tela foi registrada.
- **Limite do que foi comprovado:** Não comprova renderização real, conversão correta de fuso horário (`formatarDataHora` depende de `dataHora` vir com sufixo `Z` do backend, risco `R7-A`), nem comportamento de quebra de linha com nomes de produto longos (`R7-B`).
- **Pendências:** Executar `cd mobile && npx tsc --noEmit` e validar visualmente a aba **Histórico** após recarga e compra reais contra a API local, conferindo produto, quantidade (`1 un.`), sinal `-` (azul) vs. `+` (laranja), ordenação decrescente e fuso horário correto.

---

### AF-09 · Alinhamento documental e declaração de conclusão de CP-001
- **Afirmação verificada:** `AGENTS.md`, `README.md`, `docs/architecture.md`, `docs/backlog.md`, `docs/product.md` e `docs/ui.md` foram atualizados para descrever CP-001 como implementada (mantendo `docs/exemplo-prompt-criacao.md` intocado), e o commit `c5dda48` declara *"Implementação completa de compra do produto com saldo"*.
- **Critério relacionado:** `D-14`, `IMP-DOC01`–`IMP-DOC03`, `RSK-12`, regra de validação de `AGENTS.md`.
- **Estado identificado:** **Código/documentação presente — em contradição com a ausência de evidências de validação**.
- **Evidências localizáveis:**
  - Commit `c5dda48`: diffs em `AGENTS.md`, `README.md`, `docs/architecture.md`, `docs/backlog.md` (`L5`: *"Utilizar saldo em produtos (CP-001) — Implementada"*), `docs/product.md` e `docs/ui.md`.
  - `docs/exemplo-prompt-criacao.md` ausente do diff (preservado).
  - `07-execucao.md` (`L11-L17`) e `07.1-execucao.md` (`R7.3`–`R7.7`).
- **Resultado observado:** Os textos dos 6 documentos refletem o código escrito (exceto o resquício cosmético `"botão futuro"` em `docs/ui.md:L17`). Contudo, a declaração de funcionalidade implementada foi commitada **sem cumprir a validação final obrigatória** da Etapa 8 (`07-plano-execucao.md:L366-L370`) e em desacordo com `AGENTS.md` (*"Não afirme que 'está funcionando' só porque compilou. Mostre evidência: teste, chamada HTTP, tela ou log."*).
- **Limite do que foi comprovado:** Comprova apenas consistência textual entre documentação e código escrito; **não** comprova que a demanda está validada ou pronta para encerramento.
- **Pendências:** Executar integralmente a bateria de validação da Etapa 8, registrar as evidências (logs, respostas HTTP, verificação visual), preencher o checklist em `07-plano-execucao.md` §4 e, opcionalmente, corrigir `"botão futuro"` em `docs/ui.md:L17`.

---

### AF-10 · Validações de build, testes, HTTP e app previstas nos Gates 1 a 8
- **Afirmação verificada:** As etapas 1 a 8 do plano previam evidências verificáveis de `dotnet build`, `dotnet test`, `dotnet ef`, `npx tsc --noEmit`, chamadas HTTP reais em `http://localhost:5080`, `/openapi/v1.json` e testes manuais/visuais no app Expo.
- **Critério relacionado:** Todos (`CAC-01` a `CAC-11`, `PRE-01` a `PRE-16`).
- **Estado identificado:** **Não confirmado / Não executado (sem registro verificável)**.
- **Evidências localizáveis:**
  - `07-execucao.md` (`L11-L17`): todas as 7 revisões registram explicitamente ausência de evidência executável.
  - `07-plano-execucao.md` (`L374-L387`): todos os 12 itens do checklist permanecem desmarcados (`- [ ]`).
  - Busca no repositório: zero arquivos `.trx` ou `TestResults/`; `backend/src/CardPlay.Api/cardplay.db` datado de `2026-11-21 12:51:37`; `mobile/.expo/dev/logs/start.log` datado de `2026-11-21 12:46:42`.
  - Binários locais: `CardPlay.Tests.dll` (`2026-11-30 23:45:57`) e `CardPlay.Api.dll` (`2026-11-30 23:45:59`).
- **Resultado observado:** Nenhum comando possui saída registrada no repositório.
- **Limite do que foi comprovado:** O timestamp dos binários `.dll` em `2026-11-30 23:45:57–23:45:59` indica apenas que o backend foi compilado localmente nessa ocasião, mas não substitui saída registrada de `dotnet build`, não prova execução de `dotnet test` e não cobre o projeto `mobile/`.
- **Pendências:** Executar e registrar a bateria completa detalhada na Seção 7.

---

## 4. Matriz de cobertura dos critérios de aceite (`CAC-01` a `CAC-11`)

| Critério (`03-criterios-de-aceite.md`)                             | Completude em `03`         | Código presente (diff)                                                                                                                    | Compilação verificada | Cenário testado (escrito vs. executado)                                                                                                          | Comportamento observado (runtime) | Limite / Pendência principal                                                                                          |
| ------------------------------------------------------------------ | -------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- | --------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------ | --------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| **CAC-01** · Compra com saldo suficiente (50→30, 1 registro)       | Completo                   | Sim (`Cartao`, `CartaoServico`, `CartoesController`, `CartaoContexto`, `TelaCatalogo`, `TelaMovimentacoes`)                               | Não confirmada        | Escrito em `CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`; **execução não confirmada**                                        | Não confirmado                    | Rodar `dotnet test`, `POST /compras` + `GET /movimentacoes` real e fluxo no app.                                      |
| **CAC-02** · Conteúdo do registro (produto, qtd, valor, data/hora) | Parcial (`P6`, `P10`)      | Sim (`MovimentacaoCartao`, `MovimentacaoResposta`, `MovimentacaoCartaoConfiguracao`, `TelaMovimentacoes`)                                 | Não confirmada        | Escrito em `CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`; **execução não confirmada**                                        | Não confirmado                    | Confirmar `dataHora` com sufixo `Z` no JSON real e fuso local na aba Histórico (`R7-A`).                              |
| **CAC-03** · Produto e valor visíveis antes da confirmação         | Parcial (`P2`)             | Sim (`ModalConfirmacaoCompra`, `TelaCatalogo`)                                                                                            | Não confirmada        | Sem teste automatizado (camada UI mobile)                                                                                                        | Não confirmado                    | Rodar `npx tsc --noEmit` e validar visualmente o modal no Expo antes de confirmar.                                    |
| **CAC-04** · 1 unidade de 1 produto pelo preço cadastrado          | Parcial (`P2`, `P4`)       | Sim (`MovimentacaoCartao` fixa `Quantidade = 1` e `Valor = produto.Preco`; `CompraRequisicao` envia só `produtoId`)                       | Não confirmada        | Escrito em `CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`; **execução não confirmada**                                        | Não confirmado                    | Rodar `dotnet test` e confirmar payload real de compra.                                                               |
| **CAC-05** · Saldo exatamente igual ao preço (saldo final 0)       | Completo                   | Sim (`Saldo < produto.Preco` aceita igualdade)                                                                                            | Não confirmada        | Escrito em `CartaoTestes` e `CartaoServicoTestes` (não há caso dedicado em `CompraPersistenciaTestes`); **execução não confirmada**              | Não confirmado                    | Rodar `dotnet test`, testar via HTTP (`POST /compras` com `saldo == preço → 0.00`) e no app.                          |
| **CAC-06** · Saldo menor que o preço (saldo insuficiente)          | Parcial (`P5`)             | Sim (`Cartao.Comprar`, `SaldoInsuficienteException`, `TratadorExcecoes` `400`, erro em `cores.coral` no modal)                            | Não confirmada        | Escrito em `CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes` (sem teste automatizado do `400` HTTP); **execução não confirmada** | Não confirmado                    | Rodar `dotnet test`, validar `400 ProblemDetails` via HTTP e mensagem em `coral` no modal.                            |
| **CAC-07** · Cartão inexistente                                    | Parcial (`P1`, `P5`, `P9`) | Sim (`CartaoServico`, `TratadorExcecoes` `404`, aviso sem cartão em `TelaCatalogo` e guard em `CartaoContexto`)                           | Não confirmada        | Escrito em `CartaoServicoTestes` (sem teste SQLite nem HTTP automatizado); **execução não confirmada**                                           | Não confirmado                    | Rodar `dotnet test`, validar `404 ProblemDetails` via HTTP e estado sem cartão no app.                                |
| **CAC-08** · Produto inexistente (e indisponível por `D-06`)       | Parcial (`P4`, `P5`)       | Sim (`CartaoServico`, `ProdutoNaoEncontradoException` `404`, `ProdutoIndisponivelException` `400`, botão `Indisponível` em `CardProduto`) | Não confirmada        | Escrito em `CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`; **execução não confirmada**                                        | Não confirmado                    | Rodar `dotnet test`, validar `404` (inexistente) e `400` (indisponível) via HTTP e botão no app.                      |
| **CAC-09** · Falha ao efetivar débito ou registro                  | Parcial (`P5`)             | Sim (`SalvarAlteracoesAsync` único, `TratadorExcecoes` `500` com mensagem fixa segura)                                                    | Não confirmada        | Escrito em `CompraPersistenciaTestes` (trigger SQLite `BEFORE INSERT`); sem teste automatizado do `500` HTTP; **execução não confirmada**        | Não confirmado                    | Rodar `CompraPersistenciaTestes` para provar rollback real em SQLite e verificar mapeamento `500` (`ProblemDetails`). |
| **CAC-10** · Débito e registro andam juntos                        | Completo                   | Sim (criação conjunta no domínio + 1 `SaveChangesAsync`; mitigação `RSK-09` no mobile)                                                    | Não confirmada        | Escrito em `CartaoTestes`, `CartaoServicoTestes`, `CompraPersistenciaTestes`; **execução não confirmada**                                        | Não confirmado                    | Rodar `CompraPersistenciaTestes` (sucesso + rollback SQLite) e confirmar no fluxo HTTP/app.                           |
| **CAC-11** · Saldo nunca fica negativo                             | Parcial (`P7`)             | Sim para tentativas isoladas (`Saldo < produto.Preco`); **concorrência simultânea (`P7`/`D-09`) fora do escopo**                          | Não confirmada        | Escrito para tentativas isoladas; **execução não confirmada**                                                                                    | Não confirmado                    | Rodar `dotnet test` para tentativas isoladas. Cenário concorrente segue sem cobertura por decisão `D-09`.             |

---

## 5. Registro de comandos previstos vs. evidência de execução

Nenhum comando de validação possui saída registrada no repositório. A tabela abaixo registra estritamente o que pôde ou não ser verificado:

| Comando previsto no plano | Estado de execução | Evidência verificável encontrada | Limite da evidência |
|---|---|---|---|
| `dotnet tool restore --tool-manifest dotnet-tools.json` | **Não confirmado** | Nenhuma saída registrada. | Não há como comprovar execução a partir do repositório. |
| `dotnet ef migrations add AdicionarCamposCompraMovimentacao ...` | **Não confirmado** (artefato gerado existe) | Arquivos `20261129002143_AdicionarCamposCompraMovimentacao.cs`, `.Designer.cs` e snapshot existem no commit `f806726`. | A existência dos arquivos indica geração da migration, mas não comprova ausência de divergência após a edição posterior em `MovimentacaoCartaoConfiguracao.cs` (`R3-A`). |
| `dotnet build backend/CardPlay.sln` | **Não confirmado** (indício indireto parcial) | `CardPlay.Tests.dll` (`2026-11-30 23:45:57`) e `CardPlay.Api.dll` (`2026-11-30 23:45:59`) existem em `bin/Debug/net10.0/`. | Timestamps indicam compilação local anterior, mas não há saída registrada comprovando 0 erros/warnings no estado exato de `HEAD`. |
| `dotnet test backend/CardPlay.sln` | **Não confirmado** | Nenhum arquivo `.trx`, pasta `TestResults/` ou log com contagem de aprovados/reprovados. | Binário `CardPlay.Tests.dll` não comprova execução nem aprovação de nenhum teste. |
| `dotnet run --project backend/src/CardPlay.Api --urls http://localhost:5080` + bateria HTTP + `/openapi/v1.json` | **Não confirmado** | Nenhum log de execução ou payload HTTP registrado; `backend/src/CardPlay.Api/cardplay.db` tem `LastWriteTime` em `2026-11-21 12:51:37`. | Ausência total de evidência de comportamento HTTP real e de `Database.Migrate()` em runtime. |
| `cd mobile && npx tsc --noEmit` | **Não confirmado** | Nenhuma saída registrada (`--noEmit` não gera artefatos em disco). | Não há comprovação de ausência de erros TypeScript no mobile. |
| `cd mobile && npx expo start` + testes manuais/visuais (Gates 6, 7 e 8) | **Não confirmado** | Nenhuma captura de tela ou log de teste manual; `mobile/.expo/dev/logs/start.log` é de `2026-11-21 12:46:42`. | Nenhum comportamento visual ou de integração do app foi observado. |

---

## 6. Contradições encontradas

1. **Declaração de conclusão nos commits e na documentação vs. ausência de evidências executáveis (`AGENTS.md` / `RSK-12` invertido):**
   - O commit `c5dda48` afirma *"Implementação completa de compra do produto com saldo"* e `docs/backlog.md:L5` marca *"Utilizar saldo em produtos (CP-001) — Implementada"*, enquanto `README.md`, `AGENTS.md`, `docs/product.md`, `docs/architecture.md` e `docs/ui.md` já descrevem a compra como entregue.
   - Em contradição direta, o próprio `AGENTS.md` exige evidência executável (*"Não afirme que 'está funcionando' só porque compilou. Mostre evidência: teste, chamada HTTP, tela ou log."*), todas as 7 revisões em `07-execucao.md` e `07.1-execucao.md` recomendaram *"INVESTIGAR/VALIDAR antes de avançar/encerrar"*, e o checklist de `07-plano-execucao.md` §4 segue integralmente desmarcado (`- [ ]`).
2. **Gate 0 e decisões bloqueantes (`03` e `06`) vs. decisões assumidas como fechadas (`07-plano-execucao.md`):**
   - `03-criterios-de-aceite.md` permanece como *"rascunho para revisão de negócio"* sem decisor identificado (`P0`), e `06-plan.md` (§2 e §4 Etapa 0) definiu o **Gate 0 obrigatório** exigindo identificação de `D-00` e aprovação formal antes de editar código.
   - `07-plano-execucao.md` (§1) apresentou `D-01` a `D-14` como *"Decisões fechadas para esta execução"*, mas não há registro na pasta da demanda de quem aprovou `D-00`/`P0` nem atualização do status de `03-criterios-de-aceite.md`.
3. **Inconsistência pontual em `docs/ui.md`:**
   - `docs/ui.md:L36` descreve o botão **Usar cartão** como ativo em `laranja` (e **Indisponível** em `azulSuave`), mas a tabela de cores em `docs/ui.md:L17` ainda lista `"botão futuro"` para o token `azul`.
4. **Remoção/movimentação de arquivos `.zip` fora do escopo planejado:**
   - `docs/demandas/CP-001-compra-com-saldo/05-analise-de-impacto.zip` foi removido no commit `f806726`, e `07.1-execucao.zip` foi adicionado em `f806726` e removido em `c5dda48`, sem registro de justificativa na execução (pendência aberta desde a Revisão 1 de `07.1-execucao.md`).
5. **Edição pós-migration em `MovimentacaoCartaoConfiguracao.cs` sem validação de `Database.Migrate()`:**
   - Conforme registrado em `07.1-execucao.md` (`R2.5` / `R3-A`), `MovimentacaoCartaoConfiguracao.cs` foi modificado 8 segundos após a geração da migration `20261129002143_AdicionarCamposCompraMovimentacao.cs`. Sem execução registrada de `Database.Migrate()` / `CompraPersistenciaTestes`, permanece aberto o risco de `PendingModelChangesWarning` no EF Core 10.

---

## 7. Cenários sem validação e evidências necessárias para fechamento

Para que CP-001 possa ser considerada validada (e não apenas implementada em código), faltam as seguintes validações — **não executadas neste levantamento**:

1. **Compilação limpa do backend:**
   - Executar `dotnet build backend/CardPlay.sln` e registrar saída comprovando 0 erros.
2. **Suíte completa de testes automatizados do backend (`CAC-01`, `CAC-02`, `CAC-04`–`CAC-11` isolado, `PRE-05`, `PRE-14`):**
   - Executar `dotnet test backend/CardPlay.sln` (com registro de log ou `.trx`) comprovando aprovação de todos os testes em `CartaoTestes`, `CartaoServicoTestes` e `CompraPersistenciaTestes` — validando também `Database.Migrate()` sem `PendingModelChangesWarning` (`R3-A`), preservação de recarga legada (`PRE-05`) e rollback real com trigger SQLite (`CAC-09`/`CAC-10`).
3. **Validação HTTP real e contrato OpenAPI (Gate 4 — sem cobertura automatizada por `PRE-09`):**
   - Subir `dotnet run --project backend/src/CardPlay.Api --urls http://localhost:5080` e registrar requisições e respostas reais para:
     - compra válida `50,00 → 30,00` (`200 OK`) e `GET /api/cartoes/{id}/movimentacoes` (conferindo `tipo: "Compra"`, `produtoId`, `nomeProduto`, `quantidade: 1`, `dataHora` com sufixo `Z`);
     - compra com saldo exatamente igual ao preço (`200 OK`, saldo final `0.00`, `CAC-05`);
     - saldo insuficiente (`400 Bad Request` com `ProblemDetails`, saldo e histórico inalterados, `CAC-06`);
     - cartão inexistente (`404 Not Found` com `ProblemDetails`, `CAC-07`);
     - produto inexistente (`404 Not Found` com `ProblemDetails`, `CAC-08`);
     - produto indisponível (`400 Bad Request` com `ProblemDetails`, se reproduzível) e corpo `{}` (`Guid.Empty`, `R4-C`);
     - `GET http://localhost:5080/openapi/v1.json` confirmando exposição de `POST /api/cartoes/{id}/compras`.
4. **Verificação estática do mobile:**
   - Executar `cd mobile && npx tsc --noEmit` e registrar saída com 0 erros.
5. **Validação ponta a ponta no app mobile (Gates 6, 7 e 8):**
   - Executar o app conectado à API local (`npx expo start` / `--web`) e registrar evidências (capturas ou log de verificação) cobrindo:
     - catálogo em `< 720px` (1 coluna) e `>= 720px` (2 colunas) (`PRE-11`) e barra inferior completa sem corte (`PRE-12`);
     - comportamento sem cartão ativo (aviso + botões desabilitados, `D-02`);
     - clique em **Usar cartão** abrindo `ModalConfirmacaoCompra` com produto, `1 unidade`, valor e saldo atual (`CAC-03`);
     - clique em **Cancelar** fechando sem debitar nem registrar;
     - confirmação de compra concluída com atualização imediata do saldo e banner de sucesso (`CAC-01`, `CAC-05`) e trava contra duplo toque (`D-08`);
     - erro de saldo insuficiente exibido em `cores.coral` (`CAC-06`);
     - aba **Histórico** exibindo a compra com produto, `1 un.`, `- R$ ...` em azul e data/hora no fuso local correto, convivendo com recarga `+ R$ ...` em laranja (`CAC-02`, `PRE-05`, `RSK-01`, `R7-A`, `R7-B`).
6. **Fechamento documental e de governança:**
   - Preencher o checklist em `07-plano-execucao.md` §4 com referência às evidências obtidas, registrar a aprovação de `D-00` (se exigida pelo processo da disciplina/equipe) e, opcionalmente, remover `"botão futuro"` de `docs/ui.md:L17`.

---

## 8. O que não foi verificado neste levantamento

- **Nenhuma execução de comando de build, teste ou runtime:** por restrição explícita da tarefa, não foram rodados `dotnet build`, `dotnet test`, `dotnet ef`, `npx tsc --noEmit`, `dotnet run` nem `npx expo start`.
- **Arquivos gerados / extensos não lidos integralmente:** `20261129002143_AdicionarCamposCompraMovimentacao.Designer.cs` (arquivo gerado pelo EF Core) não foi lido integralmente; `01-entendimento.md`, `02-historia-rica.md`, `04-exploracao-repositorio.md`, `05-analise-de-impacto.md` e `CardPlay_Historia_de_Usuario_Visual.pdf` não foram abertos diretamente neste levantamento (as referências às regras e decisões vieram de `03-criterios-de-aceite.md`, `06-plan.md`, `07-plano-execucao.md` e `07.1-execucao.md`).
- **Arquivos fora do diff `f6c6956..HEAD`:** arquivos inalterados do mobile (`NavegacaoAbas.tsx`, `usePaddingTela.ts`, `clienteHttp.ts`, `formatacao.ts`, `cores.ts`, `ambiente.ts`) e do backend (`Program.cs`, `CartaoRepositorio.cs`, `ProdutoConfiguracao.cs`, `20260917150057_Inicial.cs`) não foram relidos integralmente neste levantamento — apenas confirmou-se via `git diff --stat` que não sofreram alteração em CP-001.
- **Conteúdo interno do banco local e de binários:** `backend/src/CardPlay.Api/cardplay.db` e os arquivos `.dll` foram inspecionados apenas por metadados (`Length` e `LastWriteTime`).
