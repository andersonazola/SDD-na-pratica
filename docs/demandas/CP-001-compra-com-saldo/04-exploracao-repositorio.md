# Arquitetura atual do CardPlay

**Finalidade:** mapa de consulta da arquitetura **que existe hoje**, para as próximas etapas da demanda CP-001 (compra com saldo). Este documento não define nem planeja a compra.

**Como ler**
- **[Fato]** foi conferido no código ou na configuração, com o caminho indicado.
- **[Doc]** vem só da documentação (README, `AGENTS.md`, `docs/`), sem conferência própria.
- **[Hipótese]** é leitura minha, sem prova no código.
- **[Lacuna]** é o que não foi encontrado ou não foi verificado.
- Linhas citadas (`arquivo:L10-L20`) valem para o estado do repositório em 2026-11-25. Nenhum teste, build ou execução foi feito para escrever este documento.
- Segredos: `mobile/.env` existe localmente, mas não foi aberto. O arquivo versionado `mobile/.env.example` mostra só URLs locais.

---

## 1. Visão geral do sistema

O CardPlay é um monorepositório didático (um repositório com várias partes) com duas aplicações que conversam por HTTP:

- **`mobile/`**: o aplicativo do cliente (React Native com Expo).
- **`backend/`**: uma API em ASP.NET Core, dividida em projetos por responsabilidade, com banco SQLite.

**O que o produto faz hoje** [Doc `README.md` "O que existe nesta versão", `docs/product.md`; confirmado pelos endpoints no código, ver seção 3]:
- solicitar um cartão virtual informando o nome;
- ver titular, código amigável e saldo;
- recarregar saldo (valor maior que zero);
- consultar o histórico de recargas;
- listar um catálogo de produtos cadastrado por seed (carga inicial de dados).

**O que não existe hoje** [Fato]: endpoint de compra, login/autenticação, estoque, carrinho, chamadas a serviços externos. A única marca da compra é um botão desabilitado "Usar cartão / Em breve" (`mobile/src/componentes/CardProduto.tsx:L21-L24`).

```mermaid
flowchart TB
  Cliente["Cliente"] --> Mobile["mobile (React Native + Expo)"]
  Mobile -->|"HTTP + JSON (fetch)"| Api["CardPlay.Api (controllers)"]
  Api --> App["CardPlay.Application (casos de uso, DTOs, contratos)"]
  App --> Dom["CardPlay.Domain (entidades e regras)"]
  Api -. "registra as implementações" .-> Repo["CardPlay.Repository (EF Core)"]
  Repo -. "implementa os contratos da Application" .-> App
  Repo --> Db[("SQLite: cardplay.db")]
  Srv["CardPlay.Services (vazio)"] -. "sem uso hoje" .-> Ext["APIs externas (inexistentes)"]
```

Setas contínuas mostram o caminho de uma chamada. Setas tracejadas mostram ligação de compilação ou ponto sem uso.

**Termos usados neste documento**
- **DTO:** objeto simples que carrega dados pela fronteira da API (nome vem de *Data Transfer Object*). Aqui são as classes `*Resposta` e `*Requisicao`.
- **Entidade:** objeto do domínio com identidade e regras (`Cartao`, `MovimentacaoCartao`, `Produto`).
- **Repositório:** classe que sabe ler e gravar entidades no banco, escondendo o EF Core.
- **EF Core:** biblioteca que liga objetos C# às tabelas do banco. **Migration** é o script versionado que cria ou altera as tabelas.
- **Composition root:** o lugar onde se escolhe qual classe concreta atende cada interface (`Program.cs`).

---

## 2. Partes, tecnologias e responsabilidades

### 2.1 Tecnologias confirmadas

| Área | Tecnologia e versão | Evidência |
|---|---|---|
| Backend | .NET `net10.0`; SDK fixado em `10.0.100` (`rollForward: latestFeature`) | `backend/src/*/*.csproj`, `global.json` |
| API | ASP.NET Core com controllers, OpenAPI e Scalar `2.17.4` | `backend/src/CardPlay.Api/CardPlay.Api.csproj`, `Program.cs:L12-L15` |
| Persistência | EF Core `10.0.12` com provedor SQLite | `CardPlay.Repository.csproj` |
| Ferramenta EF | `dotnet-ef` `10.0.12` | `dotnet-tools.json` |
| Testes do backend | xUnit `2.9.3`, `Microsoft.NET.Test.Sdk 17.14.1`, coverlet | `backend/tests/CardPlay.Tests/CardPlay.Tests.csproj` |
| Mobile | Expo `~57.0.23`, React Native `0.86.3`, React `19.2.3`, TypeScript `~6.0.3` | `mobile/package.json` |
| Navegação e estado local | React Navigation (abas), React Context, AsyncStorage | `mobile/package.json`, `mobile/src/navegacao/`, `mobile/src/estado/` |
| Banco | SQLite em arquivo, `Data Source=cardplay.db` | `backend/src/CardPlay.Api/appsettings.json:L3` |

### 2.2 Projetos do backend

| Projeto | Responsabilidade (o que o código faz) | Evidência |
|---|---|---|
| `CardPlay.Domain` | Entidades e regras: `Cartao`, `MovimentacaoCartao`, `Produto` e exceções de domínio. Não referencia nenhum outro projeto. | `Domain/Entidades/*.cs`, `Domain/Excecoes/*.cs`, `CardPlay.Domain.csproj` |
| `CardPlay.Application` | Contratos (`ICartaoServico`, `IProdutoServico`, `ICartaoRepositorio`, `IProdutoRepositorio`), DTOs, mapeadores e os casos de uso (`CartaoServico`, `ProdutoServico`). Referencia só o Domain. | `Application/Contratos/`, `Dtos/`, `Mapeamentos/`, `Servicos/` |
| `CardPlay.Repository` | `CardPlayDbContext`, configuração das tabelas, migration inicial, seed de produtos e os repositórios concretos. | `Repository/Contexto/`, `Configuracoes/`, `Migrations/`, `Repositorios/` |
| `CardPlay.Services` | Reservado para clientes de APIs externas. Hoje só tem `.csproj` e `README.md`, sem nenhuma classe. | `Services/README.md`; listagem da pasta |
| `CardPlay.Api` | Controllers HTTP, tratamento de erros, configuração, composition root e execução das migrations. | `Api/Program.cs`, `Controllers/`, `Tratamento/TratadorExcecoes.cs` |
| `CardPlay.Tests` | Testes xUnit do Domain e da Application. | `backend/tests/CardPlay.Tests/` |

**Referências de compilação** [Fato, conferidas nos `.csproj`]:

```text
Api         → Application, Domain, Services, Repository
Repository  → Application, Domain
Services    → Application, Domain
Application → Domain
Domain      → (nenhum)
Tests       → Domain, Application, Repository
```

Batem com `docs/architecture.md` ("Dependências reais entre projetos") e com `AGENTS.md`.

### 2.3 Partes do mobile (`mobile/`)

| Parte | Responsabilidade | Evidência |
|---|---|---|
| `App.tsx` | Monta, de fora para dentro: área segura, `CartaoProvider` (estado do cartão), navegação em abas. | `mobile/App.tsx:L23-L34` |
| `src/navegacao/NavegacaoAbas.tsx` | Quatro abas: `Cartao`, `Recarga`, `Movimentacoes` (rótulo "Histórico"), `Catalogo`. | `NavegacaoAbas.tsx:L10-L15` |
| `src/telas/` | `TelaCartao`, `TelaRecarga`, `TelaMovimentacoes`, `TelaCatalogo`. | `mobile/src/telas/` |
| `src/estado/CartaoContexto.tsx` | Guarda `cartao` e `movimentacoes` em memória; expõe `solicitar`, `recarregar`, `atualizar`. | `CartaoContexto.tsx:L7-L15, L85-L95` |
| `src/api/` | **Único** ponto que faz HTTP: `clienteHttp` (fetch), `cartaoApi`, `produtoApi`. | `mobile/src/api/*.ts` |
| `src/config/ambiente.ts` | Define `URL_API` (variável `EXPO_PUBLIC_API_URL` ou padrão por plataforma). | `ambiente.ts:L3-L16` |
| `src/armazenamento/cartaoSelecionado.ts` | Grava e lê o id do cartão no AsyncStorage (chave `@cardplay/cartaoId`). | `cartaoSelecionado.ts:L3-L11` |
| `src/tipos/index.ts` | Tipos `Cartao`, `Movimentacao`, `Produto`, espelhando os DTOs. | `tipos/index.ts` |
| `src/tema/cores.ts` | Paleta de cores. (Só localizado; o conteúdo vem de `docs/ui.md`.) | `docs/ui.md` |

### 2.4 Componentes pedidos: nomes reais

| Assunto | Domain | Application | Repository / banco | API | Mobile |
|---|---|---|---|---|---|
| **Cartão** | `Cartao` | `ICartaoServico` / `CartaoServico`, `CartaoResposta`, `SolicitarCartaoRequisicao`, `MapeadorCartao` | `CartaoRepositorio`, `CartaoConfiguracao`, tabela `Cartoes` | `CartoesController` (`api/cartoes`) | `cartaoApi`, `CartaoContexto`, `TelaCartao`, `CartaoVirtual` |
| **Saldo** | `Cartao.Saldo` (`decimal`, `private set`) | `CartaoResposta.Saldo` | coluna `Cartoes.Saldo` (`TEXT`, precisão 18,2) | devolvido em `CartaoResposta` | `cartao.saldo` (`TelaRecarga`, `CartaoVirtual`) |
| **Movimentações** | `MovimentacaoCartao`, `Cartao.Movimentacoes` | `MovimentacaoResposta`, `CartaoServico.ListarMovimentacoesAsync` | tabela `MovimentacoesCartao`, `MovimentacaoCartaoConfiguracao` | `GET api/cartoes/{id}/movimentacoes` | `Movimentacao`, `TelaMovimentacoes` (aba "Histórico") |
| **Catálogo** | `Produto` (inclui `Preco` e `Disponivel`) | `IProdutoServico` / `ProdutoServico`, `ProdutoResposta`, `MapeadorProduto` | `ProdutoRepositorio`, `ProdutoConfiguracao` (seed), tabela `Produtos` | `ProdutosController` (`api/produtos`) | `produtoApi`, `TelaCatalogo`, `CardProduto` |

### 2.5 Modelo de dados atual [Fato]

- **`Cartao`:** `Id` (Guid), `NomeTitular`, `CodigoAmigavel` (`CP-` mais 6 caracteres), `Saldo`, `DataCriacao` (UTC), coleção `Movimentacoes` (`Cartao.cs:L15-L20`).
- **`MovimentacaoCartao`:** `Id`, `CartaoId`, `Valor`, `Descricao`, `DataHora` (UTC) (`MovimentacaoCartao.cs:L19-L23`). **Não há** campo de tipo, produto ou quantidade.
- **`Produto`:** `Id`, `Nome`, `DescricaoCurta`, `Preco`, `Icone`, `Disponivel` (`Produto.cs:L28-L33`). É só dados, sem comportamento.
- **Relação:** um `Cartao` tem várias `MovimentacaoCartao` (`CartaoConfiguracao.cs:L33-L40`). `Produto` não se liga a nenhuma outra tabela.
- **Seed:** seis produtos fixos, todos com `Disponivel = true` (`ProdutoConfiguracao.cs:L34-L76`). Uma migration, `20260917150057_Inicial`, cria as três tabelas e insere o seed.

---

## 3. Conexões e fluxos existentes

### 3.1 Regra de ligação entre as camadas [Fato]

1. A tela chama o contexto (`useCartao`) ou a API do mobile (`produtoApi`).
2. `clienteHttp` monta a URL com `URL_API` e chama `fetch` (`clienteHttp.ts:L30-L41`).
3. O controller recebe o HTTP e chama **uma interface** da Application. Não tem regra de negócio (`CartoesController.cs`).
4. O serviço da Application busca a entidade pelo repositório, chama o método do domínio e manda salvar (`CartaoServico.cs`).
5. O repositório usa o `CardPlayDbContext` para ler e gravar no SQLite (`CartaoRepositorio.cs`).
6. Quem escolhe as classes concretas é o `Program.cs:L17-L23`: `AddDbContext` com SQLite, e quatro `AddScoped` (interface → classe) para os dois repositórios e os dois serviços.

Ao subir, a API aplica as migrations (`Program.cs:L38-L42`, `Database.Migrate()`). CORS aberto (qualquer origem) existe **só em Development** (`Program.cs:L25-L34`). Não há registro de autenticação no `Program.cs`.

### 3.2 Endpoints existentes [Fato, `Controllers/`]

| Método e rota | Controller → método | Respostas declaradas |
|---|---|---|
| `POST api/cartoes` | `CartoesController.Solicitar` | 201, 400 |
| `GET api/cartoes/{id:guid}` | `Obter` | 200, 404 |
| `POST api/cartoes/{id:guid}/recargas` | `Recarregar` | 200 (devolve `CartaoResposta`), 400, 404 |
| `GET api/cartoes/{id:guid}/movimentacoes` | `ListarMovimentacoes` | 200, 404 |
| `GET api/produtos` | `ProdutosController.Listar` | 200 |

Coincide com a tabela de endpoints do `README.md`. Não existe endpoint de compra nem de produto por id.

### 3.3 Fluxo A — abrir o aplicativo e carregar o cartão

1. `CartaoProvider` lê o id salvo no AsyncStorage (`obterCartaoIdSalvo`) ao iniciar (`CartaoContexto.tsx:L43-L67`).
2. Se houver id, chama em paralelo `GET /api/cartoes/{id}` e `GET /api/cartoes/{id}/movimentacoes` (`carregarPorId`, `L25-L32`).
3. `CartaoServico.ObterAsync` busca o cartão. Se não achar, lança `CartaoNaoEncontradoException` (`CartaoServico.cs:L58-L67`).
4. A resposta preenche `cartao` e `movimentacoes` no contexto. As telas Cartão, Recarga e Histórico leem desse estado.

**Identificação do cartão hoje:** o app guarda **um** id de cartão no aparelho. A API aceita vários cartões, mas não há login nem seleção [Doc `docs/product.md`; coerente com o código: nenhuma tela escolhe entre cartões].

### 3.4 Fluxo B — solicitar cartão

`TelaCartao` → `CartaoContexto.solicitar` → `POST /api/cartoes` → `CartaoServico.SolicitarAsync` → `Cartao.Solicitar(nome)` (nome com 2 a 80 caracteres depois do `Trim`, senão `NomeTitularInvalidoException`; saldo inicial 0) → `AdicionarAsync` + `SalvarAlteracoesAsync` → o mobile guarda o id no AsyncStorage (`CartaoContexto.tsx:L69-L83`, `Cartao.cs:L22-L38`, `CartaoServico.cs:L19-L27`).

### 3.5 Fluxo C — recarga (o fluxo mais próximo da compra)

Este é o único fluxo existente que **altera saldo e cria movimentação**. Há um passo a passo mais detalhado em `docs/fluxo-recarga.md` [Doc]; abaixo estão os pontos conferidos no código.

| Passo | O que acontece | Evidência |
|---|---|---|
| 1 | A tela converte o texto em número e chama `recarregar(numero, descricao)`. Não valida valor antes de enviar. | `TelaRecarga.tsx:L18-L26` |
| 2 | O contexto chama `POST /api/cartoes/{id}/recargas`, depois `GET .../movimentacoes`, e troca `cartao` e `movimentacoes` no estado. | `CartaoContexto.tsx:L85-L95` |
| 3 | O controller só delega a `RecarregarAsync`. | `CartoesController.cs:L38-L49` |
| 4 | O serviço busca o cartão, chama `cartao.Recarregar(...)`, registra a movimentação no repositório e salva **uma vez**. | `CartaoServico.cs:L35-L45` |
| 5 | O domínio rejeita `valor <= 0` com `RecargaInvalidaException` **antes** de mexer no estado. Com valor válido, soma o saldo e cria a movimentação juntos. | `Cartao.cs:L40-L52` |
| 6 | `MovimentacaoCartao.Criar` gera `Id`, guarda `CartaoId`, `Valor`, `Descricao` e `DateTime.UtcNow`. | `MovimentacaoCartao.cs:L10-L28` |
| 7 | O repositório marca a movimentação como `Added` e faz um único `SaveChangesAsync`. | `CartaoRepositorio.cs:L29-L47` |

**Padrão que o fluxo C mostra** [Fato]: a regra de negócio está na entidade (`Cartao.Recarregar`); o serviço coordena (buscar, chamar a regra, registrar, salvar); o repositório só grava; o saldo e a movimentação mudam no mesmo `SaveChanges`.

### 3.6 Fluxo D — consultar histórico

`TelaMovimentacoes` lê `movimentacoes` do contexto. No servidor, `ListarMovimentacoesAsync` carrega o cartão **com todas as movimentações** (`Include`) e ordena por `DataHora` decrescente **em memória** (`CartaoServico.cs:L47-L56`, `CartaoRepositorio.cs:L17-L22`). A tela mostra cada item com o prefixo fixo `+` antes do valor (`TelaMovimentacoes.tsx:L34`), coerente com um histórico que hoje só tem recargas.

### 3.7 Fluxo E — catálogo

`TelaCatalogo` → `produtoApi.listar` → `GET /api/produtos` → `ProdutoServico.ListarAsync` → `ProdutoRepositorio.ListarAsync` (`AsNoTracking`, ordem por `Nome`) → `MapeadorProduto` → `ProdutoResposta` (`ProdutoRepositorio.cs:L17-L23`). A tela usa duas colunas a partir de 720 px (`LARGURA_DUAS_COLUNAS = 720`, `TelaCatalogo.tsx:L9, L17`). Ela e o `CardProduto` **não leem** o campo `disponivel` (busca no texto dos dois arquivos, sem ocorrência).

### 3.8 Erros: de onde vêm e como chegam à tela

| Origem | Exceção | HTTP | Evidência |
|---|---|---|---|
| Valor de recarga `<= 0` | `RecargaInvalidaException` | 400 | `TratadorExcecoes.cs:L14-L19` |
| Nome de titular inválido | `NomeTitularInvalidoException` | 400 | idem |
| Cartão inexistente | `CartaoNaoEncontradoException` | 404 | idem |
| Qualquer outra exceção | (não mapeada) | 500, título "Erro interno" | idem |

- O corpo do erro é `ProblemDetails` com `Detail = exception.Message` e `Type = nome da exceção` (`TratadorExcecoes.cs:L21-L27`). Isso vale também para o 500 [Fato].
- O mobile lê `detail` ou `title` do corpo e lança `ErroApi` (`clienteHttp.ts:L13-L28`). A mensagem de sucesso da recarga ("Recarga registrada com sucesso.") é um texto fixo da tela, não vem da API (`TelaRecarga.tsx:L24`).
- **Não existe** exceção para produto não encontrado nem para saldo insuficiente [Fato: busca nas pastas `Domain/Excecoes` e `Application`].

### 3.9 Persistência

- `CardPlayDbContext` expõe `Cartoes`, `Movimentacoes`, `Produtos` e carrega as configurações por `ApplyConfigurationsFromAssembly` (`CardPlayDbContext.cs:L13-L20`).
- Valores monetários são `decimal`, mapeados como `TEXT` com precisão (18,2) (`CartaoConfiguracao.cs:L22-L25`, `MovimentacaoCartaoConfiguracao.cs:L16-L19`, `ProdutoConfiguracao.cs:L22-L25`).
- `MovimentacaoCartao.Descricao` tem limite de 120 caracteres no banco (`MovimentacaoCartaoConfiguracao.cs:L21-L23`); o domínio não limita.
- Não há transação explícita nem controle de concorrência em `Cartao` (nenhuma configuração desse tipo em `CartaoConfiguracao.cs`). O que o código faz é um único `SaveChangesAsync` por operação.
- O arquivo `backend/src/CardPlay.Api/cardplay.db` existe na pasta e está no `.gitignore`. Seu conteúdo não foi aberto.

---

## 4. Arquivos, contratos e testes de referência

### 4.1 Arquivos para começar

| Para entender... | Abra |
|---|---|
| A regra do saldo e da movimentação | `backend/src/CardPlay.Domain/Entidades/Cartao.cs`, `MovimentacaoCartao.cs` |
| O caso de uso de referência | `backend/src/CardPlay.Application/Servicos/CartaoServico.cs` |
| Os contratos entre camadas | `Application/Contratos/Servicos/ICartaoServico.cs`, `Contratos/Repositorios/ICartaoRepositorio.cs`, `IProdutoRepositorio.cs` |
| Como se grava | `backend/src/CardPlay.Repository/Repositorios/CartaoRepositorio.cs`, `Configuracoes/*.cs`, `Migrations/` |
| A porta de entrada HTTP | `backend/src/CardPlay.Api/Controllers/*.cs`, `Tratamento/TratadorExcecoes.cs`, `Program.cs` |
| O lado do aplicativo | `mobile/src/api/`, `mobile/src/estado/CartaoContexto.tsx`, `mobile/src/telas/` |
| Dados de teste manual da API | `backend/src/CardPlay.Api/CardPlay.Api.http` (lista os cinco endpoints existentes; não foi executado) |

### 4.2 Contratos (interfaces e DTOs) [Fato]

```text
ICartaoServico:     SolicitarAsync, ObterAsync, RecarregarAsync, ListarMovimentacoesAsync
IProdutoServico:    ListarAsync
ICartaoRepositorio: ObterPorIdAsync, AdicionarAsync, AdicionarMovimentacao, SalvarAlteracoesAsync
IProdutoRepositorio: ListarAsync
```

| DTO | Campos |
|---|---|
| `CartaoResposta` | `Id`, `NomeTitular`, `CodigoAmigavel`, `Saldo`, `DataCriacao` |
| `MovimentacaoResposta` | `Id`, `Valor`, `Descricao`, `DataHora` |
| `ProdutoResposta` | `Id`, `Nome`, `DescricaoCurta`, `Preco`, `Icone`, `Disponivel` |
| `RecargaRequisicao`, `SolicitarCartaoRequisicao` | corpos de entrada (`Valor`/`Descricao` e `NomeTitular`; conteúdo não reaberto, inferido do uso em `CartaoServico.cs` e `cartaoApi.ts`) |

O contrato HTTP do lado do mobile está escrito à mão em `mobile/src/tipos/index.ts` e `mobile/src/api/*.ts`, em `camelCase`. O contrato do servidor está nos DTOs e nos atributos `[ProducesResponseType]`.

### 4.3 Padrões de código observados [Fato]

- Nomes em português; `CardPlay` só no nome do produto e dos projetos.
- Entidades com `private set` e construtor privado para o EF; mudanças só por métodos do domínio.
- `CancellationToken` e `async/await` nos serviços e repositórios.
- Mapeamento entidade → DTO em classes estáticas (`MapeadorCartao`, `MapeadorProduto`); a API não devolve entidades.
- Repositórios específicos por assunto (`ICartaoRepositorio`, `IProdutoRepositorio`), sem repositório genérico.
- Erros de regra por exceção de domínio, convertidos em HTTP por um único `IExceptionHandler`.
- Mobile: HTTP só em `src/api/`, URL só em `src/config/ambiente.ts`, cores em `src/tema/cores.ts` [Doc `AGENTS.md`/`docs/ui.md`; conferido para HTTP e URL nos arquivos lidos].

### 4.4 Testes existentes (apenas localizados, não executados)

**Backend** (`backend/tests/CardPlay.Tests/`, xUnit):

| Arquivo | Testes | Nível |
|---|---|---|
| `CartaoTestes.cs` | `Solicitar_ComNomeValido_CriaCartaoComSaldoZero`; `Solicitar_ComNomeInvalido_Rejeita` (`""`, `" "`, `"A"`); `Recarregar_ValorIgualOuInferiorAZero_Rejeita` (0, -1, -15,5); `Recarregar_ValorValido_AtualizaSaldo`; `Recarregar_ValorValido_RegistraMovimentacao`; `Recarregar_SemDescricao_UsaDescricaoPadrao` | Domínio, sem banco |
| `CartaoServicoTestes.cs` | `SolicitarAsync_PersisteCartaoComSaldoZero`; `RecarregarAsync_ValorValido_AtualizaSaldoERegistraMovimentacao`; `RecarregarAsync_ValorInvalido_NaoAlteraSaldo` | Application, com repositório falso em memória (`CartaoRepositorioEmMemoria`, `AdicionarMovimentacao` vazio) |

**O que não há** [Fato, busca em `backend/tests/` e `mobile/`]:
- teste que use `CardPlayDbContext`, EF Core ou SQLite, embora o `.csproj` de testes referencie `CardPlay.Repository`;
- teste de controller, de contrato HTTP ou de `TratadorExcecoes`;
- teste de `ProdutoServico` ou de `Produto`;
- teste automatizado no mobile (nenhum arquivo `*.test.*` ou `*.spec.*` e nenhum script de teste em `mobile/package.json`).

Os comandos de build e teste constam em `AGENTS.md` e no `README.md`. Não foram executados aqui.

---

## 5. Relação com os artefatos 01, 02 e 03

Este quadro só **localiza** onde cada assunto toca a arquitetura atual. Não decide como a compra será feita, nem resolve nenhuma pergunta aberta.

| Assunto da demanda | O que existe hoje [Fato] | Ponto de atenção |
|---|---|---|
| **Saldo** (RN03; CAC-01, 05, 06, 11) | `Cartao.Saldo`, alterado só por `Cartao.Recarregar` (aumenta). Nenhum método reduz saldo. Nenhuma regra de saldo mínimo ou negativo existe. | Hoje o saldo só sobe, então a regra "não pode ficar negativo" não tem código correspondente. |
| **Histórico / movimentações** (RN04; CAC-02, 10; P10, H1) | Há **um** histórico no código: `MovimentacaoCartao`, exposto em `GET .../movimentacoes` e na aba "Histórico". | `MovimentacaoCartao` não tem produto nem quantidade (RN04 pede ambos). Se o "histórico" do PDF é esta lista é o que P10 pergunta; o código só mostra que esta é a lista que existe. |
| **Débito e registro juntos** (RN04; CAC-09, 10) | Para a recarga, saldo e movimentação saem no mesmo `SaveChanges`. | Não há teste com banco real (lacuna 6.3). |
| **Catálogo e preço** (RN01; CAC-04; P2, P4) | `Produto.Preco` e `Produto.Disponivel` na tabela `Produtos`; `GET /api/produtos`. A tela mostra o preço vindo dessa listagem. | `Disponivel` é gravado no seed e repassado no `ProdutoResposta` (`MapeadorProduto`), mas nenhuma regra nem tela do mobile o lê. A Application não tem contrato para buscar produto por id. O que torna um produto comprável (P4) segue sem regra. |
| **Cartão inexistente** (CAC-07; P1, P9) | `CartaoNaoEncontradoException` → 404 em consulta, recarga e histórico. | Cobre só `Cartao`, não produto. |
| **Produto inexistente** (CAC-08) | Nenhum código trata. | Não existe exceção nem busca por id. |
| **Mensagens de erro** (CAC-06 a 09; P5) | O erro chega ao cliente como `ProblemDetails.Detail`; o mobile mostra `detail` ou `title`. | Não existe mensagem de "saldo insuficiente", "dado inválido" ou "compra não concluída". |
| **Data e hora do registro** (CAC-02; P6) | `DateTime.UtcNow` em `DataHora`; o mobile formata com `formatarDataHora` (`mobile/src/util/formatacao.ts`, não aberto). | Fuso da exibição não verificado. |
| **Compras simultâneas** (CAC-11; P7) | Sem token de concorrência em `Cartao` e sem transação explícita. | Hoje não há mecanismo declarado; o comportamento em concorrência não foi testado. |
| **Cartão do cliente** (P1, P9; H3) | Um id guardado no AsyncStorage; sem login. | Não há seleção entre cartões nem tratamento "sem cartão" além da tela de solicitar. |
| **Confirmação com produto e valor visíveis** (RN02; CAC-03) | `CardProduto` mostra nome e preço; o botão "Usar cartão" está desabilitado e marcado "Em breve". | Não há tela nem estado de confirmação. |
| **Fora do escopo** (carrinho, múltiplas unidades, cancelamento, estorno) | Nenhum desses existe no código. | — |

---

## 6. Lacunas e pontos a confirmar

### 6.1 Divergências entre documentação e código

1. **`COMECEPORAQUI.md` fora do lugar citado.** `README.md`, `AGENTS.md` e `docs/architecture.md` (`../COMECEPORAQUI.md`) apontam para a raiz do repositório. O arquivo existe em `docs/COMECEPORAQUI.md`; na raiz, não [Fato: `Test-Path COMECEPORAQUI.md` falso; `git ls-files` lista só `docs/COMECEPORAQUI.md`].
2. **Modelo descrito de forma resumida.** `docs/architecture.md` ("Modelo") diz que `MovimentacaoCartao` tem "valor, descrição e data/hora". O código também tem `Id` e `CartaoId`. Não é erro, só o resumo é menor que a classe.
3. **`docs/fluxo-recarga.md` não está citado** na lista de documentos do `README.md`. É um documento extra que descreve o fluxo C; o conteúdo confere com o código lido, no que foi comparado na seção 3.5.
4. **Estado do Git.** `git status` mostra os arquivos `README.md`, `docs/*.md` e `mobile/package-lock.json` como modificados e `docs/demandas/` como não versionada. Não foi investigado o que mudou; as afirmações [Doc] acima foram lidas do disco, não do último commit.

### 6.2 Documentado, mas só parcialmente conferido [Doc]

- **Paleta e regras visuais** (`docs/ui.md`): `mobile/src/tema/cores.ts` e `usePaddingTela.ts` só foram localizados, não lidos. Conferi apenas o limite de 720 px do catálogo, o botão desabilitado "Em breve" e o nome das quatro abas.
- **Altura e rótulo da barra de abas** (`docs/ui.md` pede ícone e rótulo completos acima da área segura): o código define `height: 78`, mas não foi verificado em dispositivo.
- **`README.md` diz que os testes cobrem** criação válida, recarga inválida, saldo atualizado e movimentação: confere com os nomes dos testes na seção 4.4. A execução não foi feita.

### 6.3 Pontos que o código lido não permite afirmar

1. Que saldo e movimentação chegam **juntos** ao `cardplay.db` em execução. O código chama um `SaveChangesAsync`, e a atomicidade é a prática padrão do EF Core para um save [conhecimento geral, não confirmado neste repositório]. Nenhum teste usa banco.
2. Como o JSON é nomeado na API. `Program.cs` não define política; o mobile usa `camelCase`. A correspondência depende do padrão do ASP.NET Core e não tem teste de contrato [Hipótese].
3. O que a API faz com corpo inválido (`NaN`, texto fora do limite de 120 caracteres da descrição). Não há teste.
4. Se o `ErroApi` e as mensagens aparecem corretamente em todas as telas. Só `TelaRecarga`, `TelaCartao` e `TelaCatalogo` foram lidas, e parcialmente (busca por padrões; `TelaMovimentacoes` só em trechos).
5. O conteúdo de `CartaoVirtual.tsx`, `usePaddingTela.ts`, `formatacao.ts`, `RecargaRequisicao.cs`, `SolicitarCartaoRequisicao.cs`, `MapeadorCartao.cs` (parte inicial), as migrations e o snapshot do EF. Foram localizados, não lidos por inteiro.
6. O conteúdo do banco `cardplay.db` local e do `mobile/.env`. Não foram abertos de propósito.
7. Se o comportamento em tempo de execução bate com o código (a API e o app não foram iniciados).

### 6.4 Pontos sem evidência para a próxima etapa

Estas são perguntas de arquitetura que surgem do mapa. Não são decisões.

- Quais dos itens do artefato 03 (P0 a P10) o negócio responderá. O mapa mostra que P1, P2, P4, P7 e P9 tocam partes hoje sem regra no código.
- Se o "histórico" da compra será o mesmo `MovimentacaoCartao` (P10/H1). O código atual só confirma que ele é o único histórico existente.
- A existência de `Produto.Disponivel` sem regra associada: não se sabe se ele já foi pensado para algum fim; a documentação não o explica além de "disponibilidade" (`docs/architecture.md`, "Modelo").
- Se há convenção para novas migrations e seed além do comando do `README.md` (`dotnet ef migrations add ...`); só existe a migration `Inicial`.
