# CP-001 · Plano de implementação: compra de produto com saldo

**Status do documento:** rascunho de planejamento técnico para avaliação humana antes da autorização de código. **Entregar este plano não significa aprová-lo nem autorizar sua execução.** Nenhum código de produto, teste, migration ou documento normativo foi alterado, e nenhum comando de build, teste ou execução foi rodado.

**Fontes utilizadas:**
- `02` — `docs/demandas/CP-001-compra-com-saldo/02-historia-rica.md` (regras RN01–RN04, CA01–CA05, perguntas P0–P10, hipóteses H1–H3)
- `03` — `docs/demandas/CP-001-compra-com-saldo/03-criterios-de-aceite.md` (critérios CAC-01 a CAC-11)
- `04` — `docs/demandas/CP-001-compra-com-saldo/04-exploracao-repositorio.md` (arquitetura atual do repositório)
- `05` — `docs/demandas/CP-001-compra-com-saldo/05-analise-de-impacto.md` (impactos IMP-*, preservação PRE-01 a PRE-16, riscos RSK-01 a RSK-13, decisões pendentes D-00 a D-14)
- Documentos de referência do repositório: `AGENTS.md`, `README.md`, `docs/architecture.md`, `docs/ui.md`, além da conferência direta de arquivos-chave do backend e mobile listados na seção 9.

**Convenções usadas neste plano:**
- **`[Existente]`**: arquivo ou componente já presente na arquitetura atual (`04`).
- **`[Novo proposto]`**: arquivo ou componente que não existe hoje, proposto apenas quando necessário para atender à demanda, sempre acompanhado da justificativa. Nada foi criado.
- **`[Bloqueado por D-XX]`**: ponto cuja definição exata depende de decisão humana registrada em `05 §12`; este plano não resolve essas dúvidas por conta própria.

---

## 1. Escopo, limites e premissas

### 1.1 Dentro do escopo confirmado (`02 §4–§7`, `03`)
- Compra de **1 unidade** de **1 único produto** do catálogo pelo preço cadastrado (RN01; CAC-04).
- Identificação do cartão, seleção do produto, exibição do produto e do valor a debitar e **confirmação** pelo cliente antes de efetivar (RN02; CAC-01, CAC-03).
- Validação de cartão existente, produto existente e saldo maior ou igual ao preço, aceitando `saldo == preço` (saldo final `0,00`) e impedindo saldo negativo (RN03; CAC-01, CAC-05 a CAC-08, CAC-11).
- Efetivação conjunta do débito no saldo e do registro da compra no histórico (contendo produto, quantidade, valor, data e hora), garantindo que falha não deixe débito sem registro nem registro sem débito (RN04; CAC-02, CAC-09, CAC-10).
- Feedback ao cliente nos casos de saldo insuficiente, dado inválido e falha na conclusão (CA03–CA05; CAC-06 a CAC-09).

### 1.2 Fora do escopo confirmado (`02 §4`, `AGENTS.md`)
- Carrinho de compras, múltiplas unidades na mesma compra, cancelamento e estorno.
- Controle de estoque, checkout bancário, login/autenticação, PAN/CVV e integrações externas (`CardPlay.Services` permanece sem uso).
- Total acumulado, filtros ou relatórios de gastos (P8/H2 seguem sem regra confirmada; não entram no plano sem decisão em D-11).

### 1.3 Restrições arquiteturais e comportamentos a preservar (`AGENTS.md`, `05 §7`)
- **Direção de dependências:** `Api → Application, Repository, Services, Domain`; `Repository → Application, Domain`; `Application → Domain`; `Domain → (nenhuma)`; `Tests → Domain, Application, Repository` (PRE-09).
- **Responsabilidades:** regra de negócio no `Domain` (`Cartao.Saldo` com `private set`, PRE-07); orquestração na `Application` (nunca em controllers nem em `Services`); API devolvendo apenas DTOs (PRE-10); repositórios específicos (sem Generic Repository, MediatR ou CQRS).
- **Dados e convenções:** código em português, valores monetários em `decimal`, datas em UTC (PRE-08); preservação integral dos fluxos atuais de solicitação de cartão, consulta, recarga (`POST /api/cartoes/{id}/recargas`) e leitura das recargas já gravadas (PRE-01 a PRE-06, PRE-14).
- **Mobile:** HTTP apenas em `mobile/src/api/`, URL apenas em `mobile/src/config/ambiente.ts`, id do cartão no AsyncStorage, cores apenas em `mobile/src/tema/cores.ts` (azul = identidade/navegação, laranja = saldo/preço/ação, `coral` = apenas erro), barra inferior sem corte (`height: 78`), `usePaddingTela` e catálogo com 1 coluna `< 720px` e 2 colunas `>= 720px` (PRE-11 a PRE-13, PRE-15, PRE-16).

---

## 2. Lacunas e bloqueios antes do início do código

Conforme `02 §8`, `03 §5` e `05 §12`, **nenhuma das 15 decisões pendentes (D-00 a D-14) está aprovada**, e `AGENTS.md` ainda proíbe implementar a compra enquanto ela estiver apenas no backlog.

| Grupo de bloqueio | Decisões (`05 §12`) | Etapas bloqueadas | Por que impede avançar sem resposta |
|---|---|---|---|
| **Autorização e decisor** | **D-00** (P0), **D-14** | Todas (Etapas 1 a 8) | Define quem aprova história, critérios e plano, e autoriza suspender a restrição de `AGENTS.md` ("Não implemente compra"). |
| **Modelo de registro e histórico** | **D-01** (RN04/P10/H1), **D-06** (P4/P10), **D-12** (P6) | Etapas 1, 2, 3, 4, 5, 7 | Define se a compra amplia `MovimentacaoCartao` ou cria nova entidade/tabela, o que torna um produto comprável (`Disponivel`/preço `<= 0`) e o formato/fuso exibido no histórico. |
| **Regras de preço, contrato e erros** | **D-04** (P2), **D-05**, **D-07** (P5), **D-10** | Etapas 2, 4, 5, 6 | Define qual preço vale se mudar entre exibição e confirmação, rota/payload/resposta HTTP, status e textos de erro (incluindo se cartão inexistente segue 404 ou outro status/texto), e se o caso de uso fica em `CartaoServico` ou em novo serviço. |
| **Concorrência, repetição e teste de falha** | **D-08** (P3), **D-09** (P7), **D-13** | Etapas 2, 3, 4, 6 | Define se toque repetido/reenvio gera 1 ou 2 compras, qual garantia existe para compras simultâneas e como provocar/validar CAC-09 em banco real. |
| **Experiência no mobile** | **D-02** (P1/P9/H3), **D-03**, **D-11** (P8/H2) | Etapas 5, 6, 7 | Define identificação do cartão e fluxo "sem cartão", onde ocorre a confirmação (modal/tela/etapa), o que acontece na desistência e pós-compra, e se histórico basta para "acompanhar o valor gasto". |

---

## 3. Visão geral da ordem e dependências entre etapas

A decomposição segue a direção real das dependências do projeto (`Domain → Application → Repository → Api → Mobile (estado/API) → Mobile (UI compra) → Mobile (UI histórico) → Documentação`), permitindo validar cada camada antes de avançar para a seguinte.

```mermaid
flowchart TD
  E0["Etapa 0: Decisoes bloqueantes e autorizacao"]
  E1["Etapa 1: Dominio da compra e excecoes (CardPlay.Domain)"]
  E2["Etapa 2: Contratos, DTOs e caso de uso (CardPlay.Application)"]
  E3["Etapa 3: Persistencia, migration e testes SQLite (CardPlay.Repository)"]
  E4["Etapa 4: Endpoint HTTP e erros (CardPlay.Api)"]
  E5["Etapa 5: Tipos, cliente HTTP e estado (mobile/api e estado)"]
  E6["Etapa 6: Catalogo e confirmacao de compra (mobile UI)"]
  E7["Etapa 7: Exibicao da compra no historico (mobile UI)"]
  E8["Etapa 8: Alinhamento documental e validacao final"]

  E0 --> E1
  E1 --> E2
  E2 --> E3
  E3 --> E4
  E4 --> E5
  E5 --> E6
  E5 --> E7
  E6 --> E8
  E7 --> E8
```

---

## 4. Etapas detalhadas do plano

### Etapa 0 · Fechamento das decisões bloqueantes e autorização do plano
- **Objetivo:** Obter aprovação formal do decisor (D-00), fechar as decisões pendentes que condicionam modelo, contrato e UX, e autorizar explicitamente a implementação da demanda CP-001 (suspendendo a restrição de backlog em `AGENTS.md` conforme D-14).
- **Critérios de aceite atendidos:** Destrava a verificabilidade completa de CAC-02, CAC-03, CAC-04, CAC-06, CAC-07, CAC-08, CAC-09 e CAC-11 (`03 §5`).
- **Alteração prevista:** Nenhuma alteração de código. Registro das respostas aprovadas para D-00 a D-14 (ao menos o núcleo bloqueante D-00, D-01, D-02, D-04, D-05, D-06, D-07, D-10, D-13 e D-14 antes da Etapa 1; D-03, D-08, D-09, D-11 e D-12 antes das etapas que deles dependem).
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `docs/demandas/CP-001-compra-com-saldo/05-analise-de-impacto.md` (referência das decisões D-00 a D-14) e `06-plan.md`.
  - `[Novo proposto]` Nenhum obrigatório (opcionalmente registro de decisões aprovadas na pasta da demanda, se o revisor desejar).
- **Motivo da ordem:** Sem decisões fechadas, qualquer etapa de código assumiria regras não confirmadas (violando as restrições de `02`, `03` e `05`).
- **Validação e evidência esperada:** Lista D-00 a D-14 revisada pelo responsável de negócio/técnico com decisões explícitas registradas e autorização para iniciar a Etapa 1.
- **Ponto de parada para inspeção:** **Gate 0 (obrigatório)** — nenhum arquivo de código pode ser editado antes desta aprovação.

---

### Etapa 1 · Regras de domínio da compra e exceções (`CardPlay.Domain`)
- **Objetivo:** Implementar na camada de domínio o débito de saldo com proteção contra saldo negativo (`saldo >= valor`, aceitando igualdade com saldo final zero), a criação conjunta do registro da compra (produto, quantidade `1`, valor e data/hora UTC) e as exceções de domínio necessárias.
- **Critérios de aceite e preservação:**
  - Atende (nível domínio): **RN01** (CAC-04: 1 unidade, preço do produto), **RN03** (CAC-01, CAC-05, CAC-06, CAC-11 para tentativas isoladas), **RN04** (CAC-02 e CAC-10 em memória).
  - Preserva: **PRE-01**, **PRE-02**, **PRE-03**, **PRE-07** (`private set`), **PRE-08** (`decimal`, UTC).
- **Dependências de decisão:** `[Bloqueado por D-01]` (estrutura do registro da compra), `[Bloqueado por D-06]` (eventual regra de produto comprável/`Disponivel`/preço), `[Bloqueado por D-07]` (nomes/mensagens das exceções).
- **Alteração prevista:**
  - Adicionar método de compra/débito em `Cartao` que valide valor/produto conforme D-06, rejeite `Saldo < valor` antes de alterar estado (lançando exceção específica), reduza `Saldo` e gere o registro da compra em conjunto.
  - Ampliar `MovimentacaoCartao` **ou** introduzir nova entidade de registro de compra, estritamente conforme D-01, mantendo a criação de recargas intacta.
  - Criar exceções de domínio para saldo insuficiente e produto inexistente (e produto indisponível, se D-06 exigir).
  - Adicionar testes unitários de domínio cobrindo sucesso (`50,00 - 20,00 = 30,00`), fronteira (`saldo == preço → 0,00`), saldo insuficiente (estado inalterado), campos do registro e preservação de recarga.
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `backend/src/CardPlay.Domain/Entidades/Cartao.cs`
  - `[Existente]` `backend/src/CardPlay.Domain/Entidades/MovimentacaoCartao.cs` (se D-01 ampliar a entidade existente)
  - `[Existente]` `backend/src/CardPlay.Domain/Entidades/Produto.cs` (apenas se D-06 definir regra de domínio para produto comprável)
  - `[Existente]` `backend/tests/CardPlay.Tests/CartaoTestes.cs`
  - `[Novo proposto]` Exceções em `backend/src/CardPlay.Domain/Excecoes/` (ex.: `SaldoInsuficienteException.cs`, `ProdutoNaoEncontradoException.cs` e eventual exceção de produto indisponível) — *justificativa:* não existem exceções para esses cenários hoje (`04 §3.8`, `05 IMP-D-e/IMP-P06`) e reutilizar `RecargaInvalidaException` seria semanticamente incorreto.
  - `[Novo proposto]` Entidade dedicada de compra em `backend/src/CardPlay.Domain/Entidades/` — *justificativa condicional:* somente se D-01 decidir separar o registro de compra de `MovimentacaoCartao`.
- **Motivo da ordem:** `CardPlay.Domain` não referencia nenhum outro projeto; `Application`, `Repository` e `Api` dependem das entidades e exceções aqui definidas.
- **Validação e evidência esperada:**
  - `dotnet build backend/CardPlay.sln` sem erros.
  - `dotnet test backend/CardPlay.sln` exibindo todos os 6 testes existentes de `CartaoTestes` passando + novos testes de domínio aprovados para CAC-01, CAC-02 (em memória), CAC-04, CAC-05, CAC-06 e CAC-11 (isolado).
- **Ponto de parada para inspeção:** **Gate 1** — revisar o modelo de domínio (encapsulamento, invariantes, compatibilidade com recarga) antes de criar contratos e persistência.

---

### Etapa 2 · Contratos, DTOs e caso de uso de compra (`CardPlay.Application`)
- **Objetivo:** Definir os contratos necessários entre Application e Repository (`ObterPorIdAsync` em `IProdutoRepositorio` e eventual método em `ICartaoRepositorio`), criar os DTOs/mapeamentos da compra e orquestrar o caso de uso na camada `Application`.
- **Critérios de aceite e preservação:**
  - Atende (nível aplicação): **RN01** (CAC-04), **RN03** (CAC-01, CAC-05, CAC-06, CAC-07, CAC-08, CAC-11), **RN04** (CAC-02, CAC-10 via um único `SalvarAlteracoesAsync`).
  - Preserva: **PRE-02**, **PRE-05**, **PRE-06**, **PRE-09**, **PRE-10**.
- **Dependências de decisão:** `[Bloqueado por D-01]` (DTO de histórico/compra), `[Bloqueado por D-04]` (se o preço visto entra na requisição e é validado), `[Bloqueado por D-05]` (formato de entrada/saída), `[Bloqueado por D-08]` (idempotência, se exigida), `[Bloqueado por D-10]` (orquestração em `CartaoServico` vs. serviço dedicado).
- **Alteração prevista:**
  - Adicionar `ObterPorIdAsync(Guid id, CancellationToken)` em `IProdutoRepositorio`.
  - Criar DTOs de entrada e resposta da compra (e atualizar `MovimentacaoResposta` + `MapeadorCartao` se D-01 integrar a compra ao histórico atual).
  - Implementar o caso de uso de compra na `Application` seguindo o padrão da recarga (`CartaoServico.cs:L35-L45`): buscar cartão (lançar `CartaoNaoEncontradoException` se nulo), buscar produto (lançar exceção de produto inexistente se nulo), aplicar validações decididas (D-04/D-06), chamar o método de domínio, registrar a movimentação/compra no repositório e chamar `SalvarAlteracoesAsync` uma única vez.
  - Atualizar `CartaoRepositorioEmMemoria` em `CartaoServicoTestes.cs` caso `ICartaoRepositorio` receba novo membro (IMP-P05/RSK-03) e criar testes de unidade do caso de uso cobrindo sucesso, saldo igual, saldo insuficiente, cartão inexistente e produto inexistente.
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `backend/src/CardPlay.Application/Contratos/Repositorios/IProdutoRepositorio.cs`
  - `[Existente]` `backend/src/CardPlay.Application/Contratos/Repositorios/ICartaoRepositorio.cs` (se D-01 exigir método adicional)
  - `[Existente]` `backend/src/CardPlay.Application/Contratos/Servicos/ICartaoServico.cs` e `Servicos/CartaoServico.cs` (se D-10 mantiver o caso de uso em `CartaoServico`)
  - `[Existente]` `backend/src/CardPlay.Application/Dtos/MovimentacaoResposta.cs` e `Mapeamentos/MapeadorCartao.cs` (se D-01 ampliar o histórico existente)
  - `[Existente]` `backend/tests/CardPlay.Tests/CartaoServicoTestes.cs`
  - `[Novo proposto]` DTOs de compra em `backend/src/CardPlay.Application/Dtos/` (ex.: requisição e resposta da compra conforme D-05) — *justificativa:* a API não pode expor entidades do EF (PRE-10) e não existe DTO de compra hoje (`05 IMP-P04`).
  - `[Novo proposto]` Interface e serviço de compra em `backend/src/CardPlay.Application/Contratos/Servicos/` e `Servicos/` — *justificativa condicional:* somente se D-10 decidir separar a orquestração de compra de `CartaoServico`.
  - `[Novo proposto]` Repositório falso em memória de produto e testes de caso de uso em `backend/tests/CardPlay.Tests/` — *justificativa:* não há testes de produto nem do fluxo de compra (`05 IMP-T02`).
- **Motivo da ordem:** Depende das entidades e exceções da Etapa 1; define as interfaces que `CardPlay.Repository` (Etapa 3) precisará implementar e que `CardPlay.Api` (Etapa 4) consumirá.
- **Validação e evidência esperada:**
  - `dotnet build backend/CardPlay.sln` (pode exigir stub mínimo em `ProdutoRepositorio` apenas se compilado junto; preferencialmente validar junto com a Etapa 3 ou confirmar assinatura antes de seguir — registrar no gate se a build completa aguarda a implementação de `IProdutoRepositorio` na Etapa 3).
  - `dotnet test backend/CardPlay.sln` (após implementar o contrato na Etapa 3 ou isolando testes de Domain/Application) comprovando passagem dos 3 testes existentes de `CartaoServicoTestes` + novos testes para CAC-01, CAC-05, CAC-06, CAC-07 e CAC-08.
- **Ponto de parada para inspeção:** **Gate 2** — revisar assinaturas de contratos, DTOs, fluxo de orquestração e impacto em `CartaoRepositorioEmMemoria` antes de alterar banco/migrations.

---

### Etapa 3 · Persistência, migration e testes de integração com SQLite (`CardPlay.Repository`)
- **Objetivo:** Implementar a busca de produto por id no repositório, ajustar o mapeamento EF Core e gerar migration compatível com recargas existentes, e provar com banco SQLite real a atomicidade de débito + registro (CAC-10) e o rollback em falha (CAC-09).
- **Critérios de aceite e preservação:**
  - Atende (nível persistência): **RN04** (CAC-02, CAC-09, CAC-10 com banco real), **RN03** (CAC-01, CAC-05, CAC-08, CAC-11 e eventual concorrência de D-09).
  - Preserva: **PRE-02**, **PRE-05** (recargas antigas legíveis após migration), **PRE-08**, **PRE-14** (seed de 6 produtos e migration `20260917150057_Inicial` intocados).
- **Dependências de decisão:** `[Bloqueado por D-01]` (colunas/tabela e relação com `Produtos`), `[Bloqueado por D-09]` (token de concorrência ou estratégia de transação), `[Bloqueado por D-13]` (estratégia aceita para provocar e validar CAC-09 com banco real).
- **Alteração prevista:**
  - Implementar `ObterPorIdAsync` em `ProdutoRepositorio.cs`.
  - Ajustar `MovimentacaoCartaoConfiguracao.cs` (ou adicionar configuração de nova entidade conforme D-01) e `CartaoConfiguracao.cs` (se D-09 incluir controle de concorrência), respeitando o cuidado de rastreamento `Added`/`ValueGeneratedNever` observado em `CartaoRepositorio.cs:L29-L42` (`05 V-05`).
  - Gerar nova migration via `dotnet ef migrations add ... --project backend/src/CardPlay.Repository --startup-project backend/src/CardPlay.Api --output-dir Migrations` compatível com linhas de recarga já presentes no banco (colunas novas anuláveis ou com valor padrão seguro para recargas antigas — IMP-R03/RSK-13).
  - Criar testes de integração usando `CardPlayDbContext` + SQLite real (arquivo temporário ou conexão em memória persistida durante o teste) verificando: gravação conjunta de saldo + registro, leitura de recargas pré-existentes após migration, falha durante persistência mantendo saldo anterior e sem registro (CAC-09/CAC-10), e busca de produto por id.
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `backend/src/CardPlay.Repository/Repositorios/ProdutoRepositorio.cs`
  - `[Existente]` `backend/src/CardPlay.Repository/Repositorios/CartaoRepositorio.cs`
  - `[Existente]` `backend/src/CardPlay.Repository/Configuracoes/MovimentacaoCartaoConfiguracao.cs`
  - `[Existente]` `backend/src/CardPlay.Repository/Configuracoes/CartaoConfiguracao.cs` (se D-09 alterar concorrência)
  - `[Existente]` `backend/src/CardPlay.Repository/Contexto/CardPlayDbContext.cs` (se D-01 criar novo `DbSet`)
  - `[Novo proposto]` Nova migration e snapshot atualizado em `backend/src/CardPlay.Repository/Migrations/` — *justificativa:* a tabela `MovimentacoesCartao` atual não possui campos de produto/quantidade exigidos por RN04 (`05 IMP-R01`).
  - `[Novo proposto]` Eventual nova `*Configuracao.cs` em `backend/src/CardPlay.Repository/Configuracoes/` — *justificativa condicional:* somente se D-01 criar entidade separada.
  - `[Novo proposto]` Classe de testes de integração EF Core/SQLite em `backend/tests/CardPlay.Tests/` — *justificativa:* hoje nenhum teste usa `CardPlayDbContext` ou SQLite (`05 IMP-T01/RSK-04`), impossibilitando comprovar CAC-09 e CAC-10 em execução real (`CardPlay.Tests.csproj` já referencia `CardPlay.Repository`).
- **Motivo da ordem:** Depende dos contratos da Etapa 2 e do domínio da Etapa 1; precisa validar schema, migration e atomicidade em banco real antes de expor o endpoint HTTP na Etapa 4.
- **Validação e evidência esperada:**
  - Migration gerada e inspecionada (sem perda de dados em `Cartoes`, `MovimentacoesCartao` e `Produtos`).
  - `dotnet build backend/CardPlay.sln` e `dotnet test backend/CardPlay.sln` com todos os testes unitários + novos testes de integração SQLite passando (evidência de CAC-01, CAC-02, CAC-05, CAC-09, CAC-10 e PRE-05 em banco real).
- **Ponto de parada para inspeção:** **Gate 3** — inspecionar o código gerado da migration, a compatibilidade com `cardplay.db` existente (RSK-13) e os logs dos testes de integração SQLite antes de expor HTTP.

---

### Etapa 4 · Endpoint HTTP, tratamento de erros e composição (`CardPlay.Api`)
- **Objetivo:** Expor o endpoint de compra na API REST, mapear todas as novas exceções e falhas inesperadas para respostas `ProblemDetails` adequadas e registrar dependências no composition root.
- **Critérios de aceite e preservação:**
  - Atende (nível HTTP): **CAC-01**, **CAC-02**, **CAC-04**, **CAC-05**, **CAC-06**, **CAC-07**, **CAC-08**, **CAC-09**, **CAC-10** (via API).
  - Preserva: **PRE-04** (`POST /api/cartoes/{id}/recargas` intacto), **PRE-06** (cartão inexistente nos fluxos existentes), **PRE-09**, **PRE-10**.
- **Dependências de decisão:** `[Bloqueado por D-05]` (rota, verbo, payload e status de sucesso), `[Bloqueado por D-07]` (status HTTP e mensagens de saldo insuficiente, dado inválido e falha não concluída), `[Bloqueado por D-10]` (DI no `Program.cs`), `[Bloqueado por D-12]` (formato/fuso UTC de `DataHora` na serialização JSON — IMP-R07).
- **Alteração prevista:**
  - Adicionar ação de compra em `CartoesController.cs` (ou novo controller conforme D-05), fina (apenas recebe, delega à `Application`, devolve DTO e atributos `[ProducesResponseType]`).
  - Atualizar `TratadorExcecoes.cs` para mapear as novas exceções de domínio (saldo insuficiente, produto inexistente/indisponível) para os status e textos definidos em D-07, e garantir que falhas não mapeadas (500 / CAC-09) devolvam mensagem segura indicando que a compra não foi concluída, sem expor mensagem bruta interna de exceção (IMP-A04/RSK-08).
  - Registrar eventual novo serviço em `Program.cs` (se D-10 criar novo serviço).
  - Atualizar `CardPlay.Api.http` com exemplo de chamada de compra.
  - Adicionar testes automatizados do `TratadorExcecoes` e/ou testes de contrato HTTP para verificar status, `ProblemDetails`, `camelCase` e serialização de `DataHora` (IMP-T03, IMP-A06, IMP-R07).
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `backend/src/CardPlay.Api/Controllers/CartoesController.cs`
  - `[Existente]` `backend/src/CardPlay.Api/Tratamento/TratadorExcecoes.cs`
  - `[Existente]` `backend/src/CardPlay.Api/Program.cs`
  - `[Existente]` `backend/src/CardPlay.Api/CardPlay.Api.http`
  - `[Novo proposto]` Novo controller em `backend/src/CardPlay.Api/Controllers/` — *justificativa condicional:* somente se D-05 escolher rota fora de `api/cartoes`.
  - `[Novo proposto]` Testes de mapeamento de exceções/contrato HTTP em `backend/tests/CardPlay.Tests/` — *justificativa:* não existe cobertura de `TratadorExcecoes` nem de contrato HTTP hoje (`05 IMP-T03`).
- **Motivo da ordem:** Depende da camada de Application (Etapa 2) e da persistência/migration validadas (Etapa 3); entrega um backend completo e verificável antes de alterar o aplicativo mobile.
- **Validação e evidência esperada:**
  - `dotnet test backend/CardPlay.sln` com todos os testes (domínio, aplicação, integração SQLite e tratamento de erros/contrato) passando.
  - Execução local da API (`dotnet run --project backend/src/CardPlay.Api --urls http://localhost:5080`) com evidência de chamadas HTTP reais (logs/respostas JSON) cobrindo: compra válida (`50 → 30`), saldo igual ao preço (`→ 0`), saldo insuficiente, cartão inexistente, produto inexistente, listagem do histórico com a compra e consulta a `/openapi/v1.json`.
- **Ponto de parada para inspeção:** **Gate 4** — revisar contrato HTTP real, payloads JSON, códigos de status e mensagens de erro antes de espelhar o contrato no mobile.

---

### Etapa 5 · Tipos, cliente HTTP e estado do cartão no mobile (`mobile/src/tipos`, `api`, `estado`)
- **Objetivo:** Espelhar o contrato HTTP aprovado no mobile, isolar a chamada de compra na camada `api/` e expor a operação no `CartaoContexto` mantendo saldo e histórico sincronizados sem risco de falso erro.
- **Critérios de aceite e preservação:**
  - Prepara a camada de dados/estado no cliente para **CAC-01**, **CAC-02**, **CAC-06** a **CAC-10**.
  - Preserva: **PRE-15** (HTTP só em `mobile/src/api/`, URL só em `ambiente.ts`), **PRE-16** (AsyncStorage), fluxo atual de `solicitar` e `recarregar`.
- **Dependências de decisão:** `[Bloqueado por D-01]` (campos de `Movimentacao` ou novo tipo), `[Bloqueado por D-02]` (como o id do cartão chega à compra e comportamento sem cartão), `[Bloqueado por D-04]` (se envia preço visto), `[Bloqueado por D-05]` (rota e payload), `[Bloqueado por D-08]` (eventual chave de idempotência).
- **Alteração prevista:**
  - Atualizar `mobile/src/tipos/index.ts` para espelhar os DTOs de compra e o formato atualizado do histórico (conforme D-01/D-05).
  - Adicionar função de compra em `mobile/src/api/cartaoApi.ts` (ou novo módulo em `mobile/src/api/` se D-05 criar recurso separado) usando `clienteHttp`.
  - Expor função `comprar` em `mobile/src/estado/CartaoContexto.tsx` que atualize `cartao` e `movimentacoes` após sucesso, tratando explicitamente o risco **RSK-09/IMP-U07** (se o POST de compra concluir no servidor e o GET subsequente de atualização falhar, não reportar "compra não concluída" ao usuário).
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `mobile/src/tipos/index.ts`
  - `[Existente]` `mobile/src/api/cartaoApi.ts`
  - `[Existente]` `mobile/src/estado/CartaoContexto.tsx`
  - `[Novo proposto]` `mobile/src/api/compraApi.ts` — *justificativa condicional:* somente se D-05 definir rota de compra separada de `/api/cartoes`, preservando o isolamento de HTTP em `mobile/src/api/`.
- **Motivo da ordem:** Depende do contrato HTTP estabilizado na Etapa 4; separa a camada de integração e estado das telas de UI (Etapas 6 e 7), mantendo diffs menores e mais fáceis de revisar.
- **Validação e evidência esperada:**
  - `cd mobile && npx tsc --noEmit` sem erros.
  - Revisão de conformidade campo-a-campo entre os tipos TypeScript e os payloads JSON coletados no Gate 4, incluindo conferência do tratamento do cenário RSK-09 no `CartaoContexto`.
- **Ponto de parada para inspeção:** **Gate 5** — validar tipos, chamada HTTP e sincronização de estado antes de modificar componentes visuais.

---

### Etapa 6 · Catálogo e fluxo de confirmação de compra no mobile (`mobile/src/componentes`, `telas`, `navegacao`)
- **Objetivo:** Habilitar a compra a partir do catálogo e implementar a etapa de confirmação exibindo produto e valor a debitar antes do envio, com tratamento de desistência, bloqueio de toque repetido e feedback claro de sucesso/erro.
- **Critérios de aceite e preservação:**
  - Atende (nível UI de compra): **RN02** (CAC-03: produto e valor visíveis antes da confirmação), **CAC-01**, **CAC-05**, **CAC-06**, **CAC-07**, **CAC-08**, **CAC-09**.
  - Preserva: **PRE-11** (1 coluna `< 720px`, 2 colunas `>= 720px`), **PRE-12** (barra inferior `height: 78` com ícone e rótulo completos), **PRE-13** (paleta `cores.ts`: azul/laranja/`coral`), `usePaddingTela`.
- **Dependências de decisão:** `[Bloqueado por D-02]` (tratamento quando não há cartão), `[Bloqueado por D-03]` (formato da confirmação — modal/tela/etapa — desistência e tela pós-compra), `[Bloqueado por D-06]` (uso de `produto.disponivel` no catálogo/botão), `[Bloqueado por D-07]` (mensagens exibidas), `[Bloqueado por D-08]` (proteção contra duplo toque).
- **Alteração prevista:**
  - Habilitar o botão de compra em `CardProduto.tsx` (removendo o estado fixo `disabled` / "Em breve", respeitando `disponivel` se D-06 definir) e repassar callback a partir de `TelaCatalogo.tsx`, atualizando o texto de aviso que diz que a compra não está disponível (IMP-U02).
  - Criar a etapa de confirmação (modal ou tela conforme D-03) apresentando produto, quantidade (`1`), valor a debitar e saldo atual, com ação de confirmar (desabilitada durante envio) e ação de cancelar/voltar sem débito.
  - Exibir mensagens de erro em `cores.coral` (`docs/ui.md:L11`) e feedback pós-compra conforme D-03/D-07.
  - Ajustar `NavegacaoAbas.tsx` somente se D-03 exigir alteração de navegação, preservando a barra inferior intacta (PRE-12).
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `mobile/src/componentes/CardProduto.tsx`
  - `[Existente]` `mobile/src/telas/TelaCatalogo.tsx`
  - `[Existente]` `mobile/src/navegacao/NavegacaoAbas.tsx` (condicional a D-03)
  - `[Novo proposto]` Componente ou tela de confirmação de compra em `mobile/src/componentes/` ou `mobile/src/telas/` — *justificativa:* não existe nenhuma etapa de confirmação no app hoje (`05 IMP-U02`), e RN02/CAC-03 exigem mostrar produto e valor a debitar antes da confirmação.
- **Motivo da ordem:** Depende da função `comprar` e dos tipos da Etapa 5; fica separada da Etapa 7 (histórico) para evitar concentrar duas mudanças visuais independentes em um único diff.
- **Validação e evidência esperada:**
  - `cd mobile && npx tsc --noEmit` sem erros.
  - Teste manual guiado no app conectado à API local (Expo web/emulador/dispositivo) com evidências (capturas de tela ou logs) comprovando: catálogo em largura `< 720px` e `>= 720px` (PRE-11), barra inferior sem corte (PRE-12), exibição de produto e valor antes de confirmar (CAC-03), desistência sem alteração de saldo, compra concluída com atualização imediata do saldo (CAC-01/CAC-05), erro de saldo insuficiente em `coral` (CAC-06) e proteção contra duplo toque.
- **Ponto de parada para inspeção:** **Gate 6** — revisão visual/UX do catálogo e confirmação contra `docs/ui.md` e CAC-03 antes de alterar a tela de histórico.

---

### Etapa 7 · Exibição da compra no histórico (`mobile/src/telas`, `util`)
- **Objetivo:** Apresentar o registro da compra no histórico com produto, quantidade, valor e data/hora, diferenciando visualmente débitos de compra das recargas existentes (removendo o `+` fixo e os textos exclusivos de recarga).
- **Critérios de aceite e preservação:**
  - Atende (nível UI de histórico): **RN04** (**CAC-02**: produto, quantidade, valor, data e hora visíveis), **CAC-01** (1 registro novo exibido).
  - Preserva: **PRE-05** (recargas existentes continuam legíveis e ordenadas por `DataHora` decrescente), **PRE-12**, **PRE-13**, `usePaddingTela`.
- **Dependências de decisão:** `[Bloqueado por D-01]` e `[Bloqueado por D-06]` (mesma lista de movimentações vs. visão separada — P10/H1), `[Bloqueado por D-11]` (se há apenas lista ou algum totalizador), `[Bloqueado por D-12]` (formato e fuso de data/hora — IMP-R07/RSK-11).
- **Alteração prevista:**
  - Atualizar `TelaMovimentacoes.tsx` (ou criar nova visão apenas se D-06/P10 separar o histórico de compras) para:
    - ajustar subtítulo e textos vazios que hoje citam apenas "recargas" (`05 V-01`);
    - diferenciar recargas (`+`) e compras (`-` ou sinalização definida, sem usar vermelho `coral` para compra bem-sucedida, respeitando `docs/ui.md:L11`);
    - exibir produto comprado, quantidade (`1`), valor e data/hora formatada conforme D-12.
  - Ajustar `mobile/src/util/formatacao.ts` somente se D-12 exigir mudança de formato ou tratamento explícito de fuso UTC → local (RSK-11).
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `mobile/src/telas/TelaMovimentacoes.tsx`
  - `[Existente]` `mobile/src/util/formatacao.ts` (condicional a D-12)
  - `[Novo proposto]` Nova tela/componente de histórico de compras — *justificativa condicional:* somente se D-06/P10 decidir não usar `TelaMovimentacoes`.
- **Motivo da ordem:** Depende dos tipos/estado da Etapa 5 e pode ser validada em conjunto com compras reais criadas na Etapa 6, mantendo o diff de histórico isolado do diff do catálogo/confirmação.
- **Validação e evidência esperada:**
  - `cd mobile && npx tsc --noEmit` sem erros.
  - Validação manual no app com evidência visual comprovando: uma compra concluída exibe produto, quantidade (`1`), valor e data/hora correta no fuso definido (CAC-02); recargas anteriores continuam aparecendo corretamente com `+` (PRE-05, RSK-01 mitigado); nenhum débito aparece como crédito.
- **Ponto de parada para inspeção:** **Gate 7** — revisão ponta a ponta da experiência completa (recarga → catálogo → confirmação → saldo atualizado → histórico) antes de atualizar a documentação do repositório.

---

### Etapa 8 · Alinhamento documental e validação final ponta a ponta
- **Objetivo:** Atualizar a documentação normativa/descritiva do repositório que hoje proíbe a compra ou afirma que ela não existe, e consolidar a evidência final de todos os critérios de aceite e comportamentos preservados.
- **Critérios de aceite e preservação:**
  - Fecha **IMP-DOC01**, **IMP-DOC02**, **IMP-DOC03** e mitiga **RSK-12**.
  - Confirma **CAC-01 a CAC-11** e **PRE-01 a PRE-16** no estado final integrado.
- **Dependências de decisão:** `[Bloqueado por D-14]` (quais documentos atualizar e se `docs/exemplo-prompt-criacao.md` permanece histórico).
- **Alteração prevista:**
  - Atualizar, conforme escopo autorizado em D-14: `AGENTS.md`, `README.md`, `docs/ui.md`, `docs/product.md`, `docs/architecture.md` e `docs/backlog.md`.
  - Executar a bateria final de validação (build/testes backend, `tsc --noEmit` mobile e checklist de cenários ponta a ponta).
- **Arquivos/componentes envolvidos:**
  - `[Existente]` `AGENTS.md`, `README.md`, `docs/ui.md`, `docs/product.md`, `docs/architecture.md`, `docs/backlog.md` (conforme D-14).
  - `[Novo proposto]` Nenhum.
- **Motivo da ordem:** Documentos normativos só devem ser atualizados após o código e os testes estarem concluídos e inspecionados nos Gates 1 a 7, evitando divergência prematura.
- **Validação e evidência esperada:**
  - `dotnet build backend/CardPlay.sln` + `dotnet test backend/CardPlay.sln` + `cd mobile && npx tsc --noEmit` todos verdes no estado final.
  - Checklist final de CAC-01 a CAC-11 e PRE-01 a PRE-16 preenchido com evidências observáveis (saída de testes, chamadas HTTP e capturas/logs do app).
- **Ponto de parada para inspeção:** **Gate 8 (encerramento)** — revisão final para entrega/merge.

---

## 5. Verificação de cobertura e granularidade

### 5.1 Matriz de cobertura da demanda (RN01–RN04 e CAC-01–CAC-11)

| Critério / Regra | Completude em `03` | Etapas que implementam / validam | Decisões que condicionam fechamento |
|---|---|---|---|
| **CAC-01** (CA01; RN03, RN04) — R$ 50 → R$ 30, 1 registro | Completo | Etapas 1, 2, 3, 4, 5, 6, 7, 8 | D-01, D-05, D-10 (como implementar) |
| **CAC-02** (RN04) — produto, quantidade, valor, data/hora | Parcial | Etapas 1, 2, 3, 4, 5, 7, 8 | D-01, D-06 (P10), D-12 (P6) |
| **CAC-03** (RN02) — produto e valor visíveis antes de confirmar | Parcial | Etapas 6, 8 | D-03, D-04 (P2) |
| **CAC-04** (RN01) — 1 unidade, 1 produto, preço cadastrado | Parcial | Etapas 1, 2, 4, 6, 8 | D-04 (P2), D-06 (P4) |
| **CAC-05** (CA02; RN03) — saldo igual ao preço → saldo 0 | Completo | Etapas 1, 2, 3, 4, 6, 8 | D-01, D-05 |
| **CAC-06** (CA03; RN03) — saldo insuficiente | Parcial | Etapas 1, 2, 4, 5, 6, 8 | D-07 (P5) |
| **CAC-07** (CA04; RN03) — cartão inexistente | Parcial | Etapas 2, 4, 5, 6, 8 | D-02 (P1/P9), D-07 (P5) |
| **CAC-08** (CA04; RN03) — produto inexistente | Parcial | Etapas 1, 2, 3, 4, 5, 6, 8 | D-06 (P4), D-07 (P5) |
| **CAC-09** (CA05; RN04) — falha ao efetivar mantém saldo | Parcial | Etapas 3, 4, 5, 6, 8 | D-07 (P5), D-13 |
| **CAC-10** (RN04) — débito e registro andam juntos | Completo | Etapas 1, 2, 3, 4, 5, 8 | D-01, D-13 |
| **CAC-11** (RN03) — saldo nunca fica negativo | Parcial | Etapas 1, 2, 3, 8 | D-09 (P7, para concorrência) |

Todos os 11 critérios de `03` e as 4 regras confirmadas de `02` estão cobertos. Os itens declaradamente fora do escopo (carrinho, múltiplas unidades, cancelamento, estorno) não foram incluídos.

### 5.2 Checagem de granularidade
- Nenhuma etapa mistura mais de uma camada arquitetural de produção (cada uma concentra 1 camada + seus respectivos testes/validações).
- A parte mobile foi deliberadamente dividida em **3 etapas pequenas** (Etapa 5: tipos/API/estado; Etapa 6: catálogo e confirmação; Etapa 7: histórico), evitando juntar mudanças de contrato/estado com duas áreas distintas de UI num único diff.
- Caso D-09 (concorrência) ou D-08 (idempotência no servidor) exijam desenho próprio mais elaborado após a Etapa 0, recomenda-se desdobrá-los em subetapa dedicada dentro da Etapa 3/4 antes da execução, em vez de inflar essas etapas.

---

## 6. Resumo de componentes novos propostos (não existentes hoje)

Nenhum componente abaixo existe hoje na arquitetura (`04`) nem foi criado. Cada um só entra se o plano (e a respectiva decisão) for aprovado:

| Componente proposto | Etapa | Condição | Relação com a demanda |
|---|---|---|---|
| Exceções de domínio (`SaldoInsuficiente*`, `ProdutoNaoEncontrado*`, eventual indisponível) | 1 | Obrigatório | Sustenta RN03 e CAC-06/CAC-08 sem reutilizar `RecargaInvalidaException` (`05 IMP-D-e`). |
| Entidade dedicada de compra no `Domain` + configuração EF | 1 / 3 | Condicional a **D-01** | Só entra se D-01 separar compra de `MovimentacaoCartao`. |
| DTOs de entrada/saída da compra (`Application/Dtos/`) | 2 | Obrigatório | Garante PRE-10 (API não expõe entidades) e formaliza D-05. |
| Interface/serviço dedicado de compra (`Application`) | 2 | Condicional a **D-10** | Só entra se D-10 separar a compra de `CartaoServico`. |
| Falso de `IProdutoRepositorio` + testes de caso de uso (`Tests`) | 2 | Obrigatório | Cobre lacuna `05 IMP-T02` (hoje sem testes de produto/compra). |
| Nova migration EF Core (`Repository/Migrations/`) | 3 | Condicional a **D-01** / **D-09** | Necessária se o schema de `MovimentacoesCartao`/`Cartoes` mudar para RN04/D-09 (`05 IMP-R01`). |
| Testes de integração EF Core + SQLite (`Tests`) | 3 | Obrigatório | Única forma de comprovar CAC-09 e CAC-10 em banco real (`05 IMP-T01/RSK-04`). |
| Controller dedicado de compras (`Api/Controllers/`) | 4 | Condicional a **D-05** | Só entra se D-05 criar rota fora de `api/cartoes`. |
| Testes de `TratadorExcecoes`/contrato HTTP (`Tests`) | 4 | Obrigatório | Cobre lacuna `05 IMP-T03` e valida status/`ProblemDetails`/`camelCase`/UTC. |
| `mobile/src/api/compraApi.ts` | 5 | Condicional a **D-05** | Só entra se a rota for separada de `cartaoApi.ts`, mantendo PRE-15. |
| Componente ou tela de confirmação de compra (`mobile/src/`) | 6 | Obrigatório | Atende RN02/CAC-03 (hoje inexistente — `05 IMP-U02`). |
| Nova tela/componente de histórico de compras (`mobile/src/`) | 7 | Condicional a **D-06/P10** | Só entra se a compra não aparecer em `TelaMovimentacoes`. |

---

## 7. Riscos e tratamento previsto no plano

| Risco (`05 §9`) | Como o plano trata | Etapa responsável |
|---|---|---|
| **RSK-01** (débito exibido com `+` e texto de recarga) | Separação explícita de tipo/sinal e atualização de textos no histórico | Etapa 7 |
| **RSK-02 / RSK-13** (migration/modelo quebrar recargas existentes em `cardplay.db`) | Migration compatível com dados existentes + teste de integração lendo recargas antigas + Gate 3 | Etapa 3 |
| **RSK-03** (novo membro em `ICartaoRepositorio` quebrar falso de teste) | Atualização planejada de `CartaoRepositorioEmMemoria` junto com o contrato | Etapa 2 |
| **RSK-04** (falso em memória esconder erro de persistência/rastreamento EF) | Criação de testes de integração reais com `CardPlayDbContext` + SQLite | Etapa 3 |
| **RSK-05** (compras simultâneas gerando saldo negativo) | Depende de D-09; tratado na Etapa 3 após decisão (sem assumir mecanismo antes) | Etapas 0 e 3 |
| **RSK-06** (duplo toque / reenvio gerar duas compras) | Depende de D-08; proteção local na Etapa 6 e eventual idempotência nas Etapas 2/4/5 se D-08 exigir | Etapas 0, 2, 5, 6 |
| **RSK-07** (preço mudar entre exibição e confirmação) | Depende de D-04; regra de validação/prevalência de preço definida na Etapa 0 e aplicada nas Etapas 2/4/5/6 | Etapas 0, 2, 4, 5, 6 |
| **RSK-08** (500 devolver mensagem bruta de exceção ao cliente) | Mapeamento explícito e mensagem segura em `TratadorExcecoes.cs` + teste dedicado | Etapa 4 |
| **RSK-09** (mobile mostrar falha mesmo com POST gravado se GET falhar) | Tratamento explícito no fluxo `comprar` do `CartaoContexto.tsx` | Etapa 5 |
| **RSK-10** (produto com preço zero ou `Disponivel = false` aceito) | Depende de D-06; regra aplicada em domínio/aplicação e catálogo após decisão | Etapas 0, 1, 2, 6 |
| **RSK-11** (hora deslocada por serialização UTC sem indicador de fuso) | Verificação em teste de contrato HTTP (Etapa 4) e ajuste em `formatacao.ts` conforme D-12 (Etapa 7) | Etapas 4 e 7 |
| **RSK-12** (documentação contraditória após habilitar compra) | Etapa 8 dedicada ao alinhamento documental conforme D-14 | Etapa 8 |

---

## 8. Dúvidas em aberto para decisão na Etapa 0

Este plano **não resolve** nenhuma das decisões abaixo; elas precisam de resposta humana (com base em `05 §12`) antes da autorização de execução:

1. **Bloqueiam o início do backend (Etapas 1 a 4):** **D-00** (decisor), **D-01** (representação e persistência da compra vs. `MovimentacaoCartao`), **D-04** (regra para mudança de preço entre exibição e confirmação), **D-05** (rota, payload e resposta HTTP), **D-06** (critério de produto comprável e lista única vs. separada), **D-07** (status HTTP e textos de erro, inclusive cartão inexistente), **D-10** (onde mora o caso de uso na `Application`), **D-13** (estratégia de teste para CAC-09 com banco real) e **D-14** (autorização e escopo de atualização dos documentos que hoje proíbem a compra).
2. **Bloqueiam o mobile e requisitos complementares (Etapas 5 a 7):** **D-02** (identificação do cartão e fluxo sem cartão), **D-03** (formato da confirmação, desistência e pós-compra), **D-08** (comportamento em confirmações repetidas), **D-09** (garantia em compras simultâneas), **D-11** (se histórico basta para "acompanhar o valor gasto") e **D-12** (formato e fuso da data/hora exibida).

---

## 9. O que não foi verificado neste planejamento

- **Arquivos originais da demanda não abertos:** `CardPlay_Historia_de_Usuario_Visual.pdf` e `01-entendimento.md` não foram lidos diretamente; as regras e perguntas foram tomadas de `02`, `03` e `05`.
- **Nenhuma execução realizada:** `dotnet build`, `dotnet test`, `dotnet ef`, `npx tsc --noEmit`, API local e aplicativo Expo não foram executados, por restrição explícita desta etapa.
- **Arquivos conferidos diretamente nesta etapa:** `AGENTS.md`, `README.md`, `docs/architecture.md`, `docs/ui.md`, `02-historia-rica.md`, `03-criterios-de-aceite.md`, `04-exploracao-repositorio.md`, `05-analise-de-impacto.md`, `Cartao.cs`, `MovimentacaoCartao.cs`, `Produto.cs`, `CartaoServico.cs`, `ICartaoRepositorio.cs`, `IProdutoRepositorio.cs`, `CartoesController.cs`, `TratadorExcecoes.cs`, `Program.cs` e `CartaoContexto.tsx`.
- **Arquivos não relidos integralmente nesta etapa (referenciados via `04` e `05`):** demais telas/componentes do mobile (`CardProduto.tsx`, `TelaCatalogo.tsx`, `TelaMovimentacoes.tsx`, `NavegacaoAbas.tsx`, `formatacao.ts`, `cores.ts`, `usePaddingTela.ts`), configurações e migrations em `CardPlay.Repository/`, testes em `backend/tests/CardPlay.Tests/`, `cardplay.db` local e `mobile/.env`.
- **Estado do Git:** não foram inspecionados diffs locais nem histórico de commits nesta etapa.
