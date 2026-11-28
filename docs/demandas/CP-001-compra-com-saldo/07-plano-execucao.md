# CP-001 · Plano detalhado de execução: compra de produto com saldo

**Status:** pronto para execução mediante autorização do usuário. **Nenhum código de produto ou teste foi alterado nesta etapa.**  
**Base documental:** `02-historia-rica.md`, `03-criterios-de-aceite.md`, `04-exploracao-repositorio.md`, `05-analise-de-impacto.md`, `06-plan.md`, `AGENTS.md`, `docs/architecture.md` e `docs/ui.md`.

---

## 1. Decisões fechadas para esta execução

| ID | Decisão adotada | Impacto direto no código |
|---|---|---|
| **D-01 / P10** | Ampliar `MovimentacaoCartao` e exibir na aba **Histórico** (`TelaMovimentacoes`) | Enum `TipoMovimentacao` (`Recarga`, `Compra`) + `ProdutoId` (`Guid?`), `NomeProduto` (`string?`), `Quantidade` (`int?`) em `MovimentacaoCartao` e nova migration compatível com recargas existentes. |
| **D-02** | Identificação pelo cartão salvo no AsyncStorage (`CartaoContexto`) | Se não houver cartão ativo no catálogo, exibir aviso orientando a solicitar um cartão na aba **Cartão** (sem quebrar o catálogo). |
| **D-03** | **Modal de confirmação** no Catálogo (`ModalConfirmacaoCompra`) | Exibe ícone, nome, descrição curta, quantidade (`1`), valor a debitar e saldo atual antes de confirmar. Botão **Cancelar** fecha sem débito; sucesso atualiza saldo, fecha modal e mostra feedback no catálogo. |
| **D-04** | Preço cadastrado no servidor (`produto.Preco`) | Requisição envia `{ "produtoId": "..." }`; o servidor busca o produto e debita `produto.Preco`. |
| **D-05 / D-10** | `POST /api/cartoes/{id:guid}/compras` em `CartoesController` + `CartaoServico` (injetando `IProdutoRepositorio`), retornando `200 OK` com `CartaoResposta` | Segue o mesmo padrão de `Recarregar` (`POST /api/cartoes/{id}/recargas`), sem criar controller nem serviço extra. |
| **D-06** | Produto comprável exige `Disponivel == true` e `Preco > 0` | Validado no domínio/serviço; no catálogo, produtos com `disponivel === false` mantêm botão desabilitado ("Indisponível"). |
| **D-07** | Status e mensagens via `TratadorExcecoes` (`ProblemDetails`) | `400`: saldo insuficiente / produto indisponível; `404`: cartão ou produto não encontrado; `500`: mensagem amigável fixa sem expor `exception.Message` interna (atende CAC-09 / RSK-08). |
| **D-08** | Proteção contra duplo toque na UI (`disabled={enviando}`) | Idempotência no servidor fica fora deste ciclo simples. |
| **D-09** | Fora deste ciclo simples (sem token de concorrência otimista) | Registrado como evolução futura; CAC-11 coberto para tentativas isoladas. |
| **D-11** | Histórico unificado atende o acompanhamento do valor gasto | Sem totalizador ou relatório extra neste ciclo. |
| **D-12** | Datas gravadas em UTC (`DateTime.UtcNow`) com `DateTimeKind.Utc` garantido na leitura do EF/SQLite | Evita deslocamento de fuso na serialização JSON (RSK-11); mobile mantém `formatarDataHora`. |
| **D-13** | Testes de integração com `CardPlayDbContext` + SQLite real (incluindo simulação de falha no `SaveChangesAsync` / transação) | Comprova CAC-09 e CAC-10 em banco real. |
| **D-14** | Atualizar documentos que hoje proíbem a compra na Etapa 8 (final) | `AGENTS.md`, `README.md`, `docs/ui.md`, `docs/product.md`, `docs/architecture.md`, `docs/backlog.md` (mantendo `docs/exemplo-prompt-criacao.md` como registro histórico). |

---

## 2. Contrato HTTP definido (API ↔ Mobile)

### 2.1 Novo endpoint de compra
- **Rota:** `POST /api/cartoes/{id:guid}/compras`
- **Requisição (`CompraRequisicao`):**
```json
{
  "produtoId": "11111111-1111-1111-1111-111111111111"
}
```
- **Sucesso (`200 OK` — `CartaoResposta`, inalterado):**
```json
{
  "id": "...",
  "nomeTitular": "Ana",
  "codigoAmigavel": "CP-ABC123",
  "saldo": 30.00,
  "dataCriacao": "2026-11-28T03:00:00Z"
}
```
- **Erros (`application/problem+json` — `ProblemDetails`):**
  - `400 Bad Request` (`SaldoInsuficienteException`): `"Saldo insuficiente para concluir a compra."`
  - `400 Bad Request` (`ProdutoIndisponivelException`): `"Este produto não está disponível para compra."`
  - `404 Not Found` (`CartaoNaoEncontradoException`): `"Cartão {id} não foi encontrado."` (preservado)
  - `404 Not Found` (`ProdutoNaoEncontradoException`): `"Produto {id} não foi encontrado."`
  - `500 Internal Server Error` (falha inesperada/persistência): `"Não foi possível concluir a operação. Tente novamente."`

### 2.2 Contrato atualizado do histórico (`GET /api/cartoes/{id:guid}/movimentacoes`)
- **Item (`MovimentacaoResposta`):**
```json
{
  "id": "...",
  "tipo": "Compra",
  "valor": 20.00,
  "descricao": "Compra: Fone Bluetooth",
  "dataHora": "2026-11-28T03:05:00Z",
  "produtoId": "11111111-1111-1111-1111-111111111111",
  "nomeProduto": "Fone Bluetooth",
  "quantidade": 1
}
```
- Para recargas existentes ou novas: `"tipo": "Recarga"`, `"produtoId": null`, `"nomeProduto": null`, `"quantidade": null`.

---

## 3. Etapas de execução detalhadas

### Etapa 1 · Camada de Domínio (`CardPlay.Domain`) + Testes Unitários

#### Arquivos novos a criar
1. `backend/src/CardPlay.Domain/Entidades/TipoMovimentacao.cs`
   - Enum público: `Recarga = 1`, `Compra = 2`.
2. `backend/src/CardPlay.Domain/Excecoes/SaldoInsuficienteException.cs`
   - Mensagem padrão: `"Saldo insuficiente para concluir a compra."`
3. `backend/src/CardPlay.Domain/Excecoes/ProdutoNaoEncontradoException.cs`
   - Construtor recebendo `Guid produtoId`, mensagem: `$"Produto {produtoId} não foi encontrado."`
4. `backend/src/CardPlay.Domain/Excecoes/ProdutoIndisponivelException.cs`
   - Mensagem padrão: `"Este produto não está disponível para compra."`

#### Arquivos existentes a alterar
1. `backend/src/CardPlay.Domain/Entidades/MovimentacaoCartao.cs`
   - Adicionar propriedades (`private set`):
     - `public TipoMovimentacao Tipo { get; private set; }`
     - `public Guid? ProdutoId { get; private set; }`
     - `public string? NomeProduto { get; private set; }`
     - `public int? Quantidade { get; private set; }`
   - Manter `internal static MovimentacaoCartao Criar(Guid cartaoId, decimal valor, string descricao)` definindo `Tipo = TipoMovimentacao.Recarga` (compatibilidade total com recargas).
   - Adicionar fábrica `internal static MovimentacaoCartao CriarCompra(Guid cartaoId, Produto produto)`:
     - `Tipo = TipoMovimentacao.Compra`
     - `Valor = produto.Preco`
     - `ProdutoId = produto.Id`
     - `NomeProduto = produto.Nome`
     - `Quantidade = 1`
     - `Descricao = Truncar($"Compra: {produto.Nome}", 120)` (respeitando limite de 120 chars de `MovimentacaoCartaoConfiguracao.cs:L23` — IMP-R08)
     - `DataHora = DateTime.UtcNow`
2. `backend/src/CardPlay.Domain/Entidades/Cartao.cs`
   - Adicionar método:
     ```csharp
     public MovimentacaoCartao Comprar(Produto produto)
     ```
   - Regras em ordem (antes de qualquer mutação de estado):
     1. Se `!produto.Disponivel || produto.Preco <= 0` → lança `ProdutoIndisponivelException`.
     2. Se `Saldo < produto.Preco` → lança `SaldoInsuficienteException`.
     3. Debita `Saldo -= produto.Preco;`
     4. Cria `var movimentacao = MovimentacaoCartao.CriarCompra(Id, produto);`
     5. Adiciona em `_movimentacoes.Add(movimentacao);` e retorna `movimentacao`.
   - Preservar `Solicitar` e `Recarregar` inalterados.
3. `backend/tests/CardPlay.Tests/CartaoTestes.cs`
   - Adicionar testes:
     - `Comprar_ComSaldoSuficiente_DebitaSaldoERegistraMovimentacaoDeCompra` (saldo `50m`, produto `20m` → saldo `30m`, 1 movimentação de compra com `ProdutoId`, `NomeProduto`, `Quantidade = 1`, `Valor = 20m`, `Tipo = Compra`, `DataHora` UTC) — **CAC-01, CAC-02, CAC-04, CAC-10**.
     - `Comprar_ComSaldoIgualAoPreco_ZeraSaldoERegistraCompra` — **CAC-05, CAC-11**.
     - `Comprar_ComSaldoInsuficiente_RejeitaSemAlterarSaldoNemHistorico` — **CAC-06, CAC-11**.
     - `Comprar_ComProdutoIndisponivelOuPrecoInvalido_RejeitaSemAlterarEstado` (`Disponivel = false` e `Preco = 0`) — **D-06**.

#### Validação da Etapa 1
- Comando: `dotnet test backend/CardPlay.sln --filter "FullyQualifiedName~CartaoTestes"`
- Critério de pronto: compilação limpa e todos os 6 testes existentes + 4 novos testes passando.

---

### Etapa 2 · Camada de Aplicação (`CardPlay.Application`) + Testes de Serviço

#### Arquivos novos a criar
1. `backend/src/CardPlay.Application/Dtos/CompraRequisicao.cs`
   - `public Guid ProdutoId { get; init; }`

#### Arquivos existentes a alterar
1. `backend/src/CardPlay.Application/Contratos/Repositorios/IProdutoRepositorio.cs`
   - Adicionar `Task<Produto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);`
2. `backend/src/CardPlay.Application/Contratos/Servicos/ICartaoServico.cs`
   - Adicionar `Task<CartaoResposta> ComprarAsync(Guid id, CompraRequisicao requisicao, CancellationToken cancellationToken = default);`
3. `backend/src/CardPlay.Application/Dtos/MovimentacaoResposta.cs`
   - Adicionar:
     - `public string Tipo { get; init; } = string.Empty;` (`"Recarga"` ou `"Compra"`)
     - `public Guid? ProdutoId { get; init; }`
     - `public string? NomeProduto { get; init; }`
     - `public int? Quantidade { get; init; }`
4. `backend/src/CardPlay.Application/Mapeamentos/MapeadorCartao.cs`
   - Atualizar `ParaResposta(MovimentacaoCartao movimentacao)` mapeando `Tipo = movimentacao.Tipo.ToString()`, `ProdutoId`, `NomeProduto` e `Quantidade`.
5. `backend/src/CardPlay.Application/Servicos/CartaoServico.cs`
   - Injetar `IProdutoRepositorio` no construtor junto com `ICartaoRepositorio`.
   - Implementar `ComprarAsync(Guid id, CompraRequisicao requisicao, CancellationToken cancellationToken)`:
     1. `var cartao = await ObterCartaoAsync(id, cancellationToken);` (lança `CartaoNaoEncontradoException` se nulo — **CAC-07**).
     2. `var produto = await _produtoRepositorio.ObterPorIdAsync(requisicao.ProdutoId, cancellationToken);`
     3. Se `produto is null` → `throw new ProdutoNaoEncontradoException(requisicao.ProdutoId);` (**CAC-08**).
     4. `var movimentacao = cartao.Comprar(produto);`
     5. `_cartaoRepositorio.AdicionarMovimentacao(movimentacao);`
     6. `await _cartaoRepositorio.SalvarAlteracoesAsync(cancellationToken);` (mesmo `SaveChanges` — **CAC-10**).
     7. `return MapeadorCartao.ParaResposta(cartao);`
6. `backend/src/CardPlay.Repository/Repositorios/ProdutoRepositorio.cs` *(implementação mínima do novo método de interface para manter a solution compilável)*
   - Implementar `ObterPorIdAsync(Guid id, CancellationToken)` com `AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken)`.
7. `backend/tests/CardPlay.Tests/CartaoServicoTestes.cs`
   - Adicionar `ProdutoRepositorioEmMemoria : IProdutoRepositorio` e passá-lo no construtor de `CartaoServico`.
   - Adicionar testes:
     - `ComprarAsync_SaldoSuficiente_DebitaSaldoERegistraMovimentacaoDeCompra` (**CAC-01, CAC-02, CAC-04, CAC-10**)
     - `ComprarAsync_SaldoIgualAoPreco_ZeraSaldo` (**CAC-05**)
     - `ComprarAsync_SaldoInsuficiente_NaoAlteraSaldoNemSalva` (**CAC-06**)
     - `ComprarAsync_CartaoInexistente_LancaCartaoNaoEncontrado` (**CAC-07**)
     - `ComprarAsync_ProdutoInexistente_LancaProdutoNaoEncontradoENaoAlteraSaldo` (**CAC-08**)
     - `ComprarAsync_ProdutoIndisponivel_RejeitaENaoAlteraSaldo` (**D-06**)

#### Validação da Etapa 2
- Comando: `dotnet test backend/CardPlay.sln`
- Critério de pronto: todos os testes de `CartaoTestes` e `CartaoServicoTestes` (antigos e novos) verdes.

---

### Etapa 3 · Persistência, Migration e Testes de Integração SQLite (`CardPlay.Repository` + `CardPlay.Tests`)

#### Arquivos existentes a alterar
1. `backend/src/CardPlay.Repository/Configuracoes/MovimentacaoCartaoConfiguracao.cs`
   - Configurar novas colunas:
     - `Tipo`: `HasConversion<string>()`, `HasMaxLength(20)`, `IsRequired()`, `HasDefaultValue(TipoMovimentacao.Recarga)` (garante compatibilidade com recargas já gravadas no `cardplay.db` — **PRE-05, RSK-13**).
     - `ProdutoId`: opcional (`Guid?`).
     - `NomeProduto`: opcional, `HasMaxLength(80)`.
     - `Quantidade`: opcional (`int?`).
     - `DataHora`: adicionar `HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc))` para garantir que a leitura do SQLite sempre retorne `DateTimeKind.Utc` (**RSK-11 / D-12**).

#### Arquivos novos a criar / gerar
1. Migration EF Core em `backend/src/CardPlay.Repository/Migrations/` gerada via:
   ```bash
   dotnet ef migrations add AdicionarCamposCompraMovimentacao --project backend/src/CardPlay.Repository --startup-project backend/src/CardPlay.Api --output-dir Migrations
   ```
   - Inspecionar o arquivo gerado para confirmar que não recria nem apaga dados de `Cartoes`, `Produtos` ou `MovimentacoesCartao` e que define default `"Recarga"` para `Tipo`.
2. `backend/tests/CardPlay.Tests/CompraPersistenciaTestes.cs` (testes de integração usando SQLite real com `CardPlayDbContext` e `Database.Migrate()` em arquivo temporário isolado por teste):
   - `ComprarAsync_ComSqliteReal_PersisteSaldoEMovimentacaoJuntos` (reabre um novo `CardPlayDbContext` para confirmar persistência real em disco — **CAC-01, CAC-02, CAC-10**).
   - `ListarMovimentacoes_AposMigration_ConviveComRecargaECompra` (grava recarga + compra, relê do banco em novo contexto, verifica ordenação decrescente, `Tipo` e `DataHora.Kind == DateTimeKind.Utc` — **PRE-05, RSK-11**).
   - `ComprarAsync_QuandoFalhaAoSalvar_MantemSaldoAnteriorESemRegistroDeCompra` (provoca falha de persistência via `DbContext` derivado ou restrição no `SaveChangesAsync`, relê em novo contexto e confirma saldo intacto e 0 registros de compra — **CAC-09, CAC-10, D-13**).
   - `ProdutoRepositorio_ObterPorIdAsync_RetornaProdutoDoSeedOuNulo` (**CAC-08, PRE-14**).

#### Validação da Etapa 3
- Comandos:
  1. `dotnet tool restore --tool-manifest dotnet-tools.json`
  2. `dotnet ef migrations add AdicionarCamposCompraMovimentacao --project backend/src/CardPlay.Repository --startup-project backend/src/CardPlay.Api --output-dir Migrations`
  3. `dotnet test backend/CardPlay.sln`
- Critério de pronto: migration limpa + todos os testes unitários e de integração SQLite passando.

---

### Etapa 4 · Camada HTTP e Tratamento de Erros (`CardPlay.Api` + Testes de Erro)

#### Arquivos existentes a alterar
1. `backend/src/CardPlay.Api/Controllers/CartoesController.cs`
   - Adicionar endpoint fino:
     ```csharp
     [HttpPost("{id:guid}/compras")]
     [ProducesResponseType(typeof(CartaoResposta), StatusCodes.Status200OK)]
     [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
     [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
     public async Task<ActionResult<CartaoResposta>> Comprar(
         Guid id,
         [FromBody] CompraRequisicao requisicao,
         CancellationToken cancellationToken)
     {
         var cartao = await _cartaoServico.ComprarAsync(id, requisicao, cancellationToken);
         return Ok(cartao);
     }
     ```
2. `backend/src/CardPlay.Api/Tratamento/TratadorExcecoes.cs`
   - Atualizar mapeamento:
     - `RecargaInvalidaException or NomeTitularInvalidoException or SaldoInsuficienteException or ProdutoIndisponivelException` → `(400, "Requisição inválida", exception.Message)`
     - `CartaoNaoEncontradoException or ProdutoNaoEncontradoException` → `(404, "Recurso não encontrado", exception.Message)`
     - `_` → `(500, "Erro interno", "Não foi possível concluir a operação. Tente novamente.")` (não expõe `exception.Message` interna — **CAC-09, RSK-08**).
3. `backend/src/CardPlay.Api/CardPlay.Api.http`
   - Adicionar exemplo de `POST {{baseUrl}}/api/cartoes/{{cartaoId}}/compras`.
   - *(Observação: `Program.cs` já registra `ICartaoRepositorio`, `IProdutoRepositorio` e `ICartaoServico`; o container DI resolverá automaticamente `IProdutoRepositorio` no construtor de `CartaoServico`.)*

#### Arquivos novos a criar
1. `backend/tests/CardPlay.Tests/TratadorExcecoesTestes.cs` *(referenciar `CardPlay.Api` em `CardPlay.Tests.csproj` ou testar via `DefaultHttpContext` se `CardPlay.Tests` adicionar referência à `CardPlay.Api` — checar impacto em `PRE-09` antes de adicionar referência; se preferir preservar o grafo exato `Tests → Domain, Application, Repository` de `AGENTS.md`, validar o HTTP diretamente subindo a API local e executando bateria de chamadas `curl`/PowerShell contra `http://localhost:5080`)*.
   - **Regra seguida:** para preservar estritamente `CardPlay.Tests → Domain, Application, Repository` (`AGENTS.md` / **PRE-09**), **não** adicionar referência de `CardPlay.Tests` para `CardPlay.Api`; validar `TratadorExcecoes` e todos os status HTTP por chamadas reais na API local em execução.

#### Validação da Etapa 4
- Comandos:
  1. `dotnet build backend/CardPlay.sln && dotnet test backend/CardPlay.sln`
  2. Subir API local (`dotnet run --project backend/src/CardPlay.Api --urls http://localhost:5080`) e executar bateria HTTP real validando:
     - Solicitar cartão → Recarregar R$ 50,00 → Comprar produto de R$ 20,00 (`200`, saldo `30.00`, `GET /movimentacoes` retorna 1 recarga + 1 compra com `tipo: "Compra"`, `produtoId`, `nomeProduto`, `quantidade: 1`, `dataHora` com `Z`).
     - Comprar com saldo igual ao preço (`200`, saldo `0.00`).
     - Comprar com saldo insuficiente (`400`, `detail: "Saldo insuficiente para concluir a compra."`, saldo inalterado).
     - Comprar com cartão inexistente (`404`).
     - Comprar com produto inexistente (`404`).
     - Verificar `/openapi/v1.json` expondo `POST /api/cartoes/{id}/compras`.

---

### Etapa 5 · Tipos, Cliente HTTP e Estado no Mobile (`mobile/src/tipos`, `api`, `estado`)

#### Arquivos existentes a alterar
1. `mobile/src/tipos/index.ts`
   - Adicionar `export type TipoMovimentacao = 'Recarga' | 'Compra';`
   - Ampliar `Movimentacao`:
     ```ts
     export type Movimentacao = {
       id: string;
       tipo: TipoMovimentacao;
       valor: number;
       descricao: string;
       dataHora: string;
       produtoId?: string | null;
       nomeProduto?: string | null;
       quantidade?: number | null;
     };
     ```
2. `mobile/src/api/cartaoApi.ts`
   - Adicionar:
     ```ts
     comprar(id: string, produtoId: string): Promise<Cartao> {
       return clienteHttp.post<Cartao>(`/api/cartoes/${id}/compras`, { produtoId });
     },
     ```
3. `mobile/src/estado/CartaoContexto.tsx`
   - Adicionar `comprar: (produtoId: string) => Promise<void>;` em `CartaoContextoValor`.
   - Implementar `comprar`:
     1. Se `!cartao`, lança `new Error('Solicite um cartão antes de comprar.')`.
     2. `setErro(null);`
     3. `const atualizado = await cartaoApi.comprar(cartao.id, produtoId);`
     4. `setCartao(atualizado);` *(atualiza saldo imediatamente após o POST confirmar)*
     5. Em `try/catch` isolado: `const historico = await cartaoApi.listarMovimentacoes(cartao.id); setMovimentacoes(historico);` — se apenas o GET falhar, **não** lança erro de compra não concluída (mitiga **RSK-09 / IMP-U07**).
   - Expor `comprar` no `useMemo` do provider.

#### Validação da Etapa 5
- Comando: `cd mobile && npx tsc --noEmit`
- Critério de pronto: zero erros TypeScript e alinhamento 1:1 com os payloads JSON da Etapa 4.

---

### Etapa 6 · Catálogo e Modal de Confirmação no Mobile (`mobile/src/componentes`, `telas`)

#### Arquivos novos a criar
1. `mobile/src/componentes/ModalConfirmacaoCompra.tsx`
   - Usa `Modal` nativo do React Native (sem bibliotecas pesadas — `docs/ui.md:L38`) e apenas tokens de `mobile/src/tema/cores.ts` (**PRE-13**).
   - Props: `produto: Produto | null`, `saldoAtual: number | null`, `enviando: boolean`, `erro: string | null`, `onConfirmar: () => void`, `onCancelar: () => void`.
   - Conteúdo exibido antes da confirmação (**RN02 / CAC-03**):
     - Ícone, nome e descrição curta do produto.
     - Quantidade: `1 unidade` (**RN01 / CAC-04**).
     - Valor a debitar em destaque (`cores.laranja`): `formatarMoeda(produto.preco)`.
     - Saldo atual do cartão (`formatarMoeda(saldoAtual)`).
     - Se `erro`: texto em `cores.coral` (**PRE-13, CAC-06 a CAC-09**).
     - Botões: **Cancelar** (secundário, fecha modal sem débito) e **Confirmar compra** (`cores.laranja`, `disabled={enviando}`, mostra indicador/texto `"Confirmando..."` durante envio — **D-08 / RSK-06**).

#### Arquivos existentes a alterar
1. `mobile/src/componentes/CardProduto.tsx`
   - Adicionar prop opcional `onComprar?: (produto: Produto) => void` e `desabilitado?: boolean`.
   - Quando `produto.disponivel` for `true` e houver `onComprar`:
     - Botão **Usar cartão** habilitado com fundo `cores.laranja` e texto `cores.noDestaque` (alinhado a `docs/ui.md:L9, L20`), sem o rótulo `"Em breve"`.
   - Quando `!produto.disponivel`:
     - Mantém botão desabilitado (`cores.azulSuave`) com texto `"Indisponível"`.
2. `mobile/src/telas/TelaCatalogo.tsx`
   - Consumir `useCartao()` (`cartao`, `comprar`).
   - Atualizar subtítulo de `"Produtos da plataforma. A compra ainda não está disponível nesta versão."` para `"Escolha um produto e use o saldo do seu cartão."`.
   - Se `!cartao`, exibir aviso informativo no topo (sem impedir a visualização do catálogo) indicando que é necessário solicitar um cartão na aba **Cartão** para comprar (**D-02**).
   - Ao tocar em **Usar cartão**, definir `produtoSelecionado`, limpar erro do modal e abrir `ModalConfirmacaoCompra`.
   - Ao confirmar no modal: chamar `await comprar(produtoSelecionado.id)`, fechar modal e exibir banner de sucesso (`"Compra realizada com sucesso."`); em caso de `ErroApi`, exibir `falha.message` em `cores.coral` dentro do modal para o usuário ver claramente o motivo (**CAC-06 a CAC-09**).
   - Preservar integralmente `LARGURA_DUAS_COLUNAS = 720` (**PRE-11**), `usePaddingTela(18)` e a barra inferior (`NavegacaoAbas.tsx` não precisa de alteração — **PRE-12**).

#### Validação da Etapa 6
- Comando: `cd mobile && npx tsc --noEmit`
- Validação manual no app (Expo web ou emulador conectado à API local):
  - Catálogo em `< 720px` (1 coluna) e `>= 720px` (2 colunas).
  - Abrir modal e conferir produto, quantidade (`1`), preço e saldo antes de confirmar (**CAC-03**).
  - Testar **Cancelar** → saldo inalterado.
  - Testar compra com saldo suficiente (`R$ 50 → R$ 30`) → saldo atualizado e feedback exibido (**CAC-01**).
  - Testar compra com saldo insuficiente → mensagem em vermelho (`coral`), saldo inalterado (**CAC-06**).

---

### Etapa 7 · Exibição da Compra no Histórico (`mobile/src/telas/TelaMovimentacoes.tsx`)

#### Arquivos existentes a alterar
1. `mobile/src/telas/TelaMovimentacoes.tsx`
   - Atualizar textos que hoje citam apenas "recargas" (`05 V-01`):
     - Sem cartão: `"Quando houver um cartão, suas recargas e compras aparecerão aqui."`
     - Subtítulo: `"Histórico de recargas e compras deste cartão."`
     - Lista vazia: `"Nenhuma movimentação ainda."`
   - Para cada item em `movimentacoes`:
     - Se `movimentacao.tipo === 'Compra'`:
       - Título principal: `movimentacao.nomeProduto ?? movimentacao.descricao`
       - Detalhe secundário: `Compra · ${movimentacao.quantidade ?? 1} un.`
       - Valor exibido com prefixo `- ${formatarMoeda(movimentacao.valor)}` em `cores.azul` (ou `cores.tinta`, **nunca** `cores.coral`, pois vermelho é exclusivo para erro por `docs/ui.md:L11`).
     - Se `movimentacao.tipo === 'Recarga'` (ou ausência de tipo em fallback defensivo):
       - Mantém `movimentacao.descricao` e `+ ${formatarMoeda(movimentacao.valor)}` em `cores.laranja` (**PRE-05**).
     - Exibir `formatarDataHora(movimentacao.dataHora)` em ambos os casos (**CAC-02**).

#### Validação da Etapa 7
- Comando: `cd mobile && npx tsc --noEmit`
- Validação manual no app:
  - Conferir na aba **Histórico** que a compra concluída mostra nome do produto, `1 un.`, `- R$ 20,00` e data/hora correta, convivendo com as recargas `+ R$ 50,00` ordenadas da mais recente para a mais antiga (**CAC-02, PRE-05, RSK-01**).

---

### Etapa 8 · Alinhamento Documental e Validação Final Ponta a Ponta

#### Arquivos existentes a alterar (D-14)
- `AGENTS.md`: atualizar menções de que compra está apenas no backlog e que o botão "Usar cartão" deve permanecer desabilitado.
- `README.md`: incluir compra com saldo em "O que existe nesta versão" e `POST /api/cartoes/{id}/compras` na tabela de endpoints.
- `docs/ui.md`: atualizar linha 36 (botão "Usar cartão" ativo com modal de confirmação).
- `docs/product.md`, `docs/architecture.md` (atualizar descrição de `MovimentacaoCartao` e fluxo de compra) e `docs/backlog.md` (marcar CP-001 como implementada).
- *(Não alterar `docs/exemplo-prompt-criacao.md`, mantendo-o como registro histórico do estado inicial.)*

#### Validação final obrigatória
1. `dotnet build backend/CardPlay.sln`
2. `dotnet test backend/CardPlay.sln`
3. `cd mobile && npx tsc --noEmit`
4. Conferência final do checklist `CAC-01` a `CAC-11` e `PRE-01` a `PRE-16` com evidências reais (logs de teste, chamadas HTTP e validação visual).

---

## 4. Checklist de aceitação final (rastreabilidade)

- [ ] **CAC-01:** Saldo R$ 50,00 + produto R$ 20,00 → saldo R$ 30,00 e 1 registro de compra no histórico.
- [ ] **CAC-02:** Registro exibe produto, quantidade (`1`), valor e data/hora.
- [ ] **CAC-03:** Produto e valor a debitar visíveis no modal antes da confirmação.
- [ ] **CAC-04:** Sempre 1 unidade de 1 produto pelo preço cadastrado no servidor.
- [ ] **CAC-05:** Saldo igual ao preço → compra concluída e saldo final `R$ 0,00`.
- [ ] **CAC-06:** Saldo menor que o preço → `400` + mensagem `"Saldo insuficiente..."` em `coral`, saldo e histórico inalterados.
- [ ] **CAC-07:** Cartão inexistente → `404`, sem débito e sem registro.
- [ ] **CAC-08:** Produto inexistente → `404`, saldo e histórico inalterados.
- [ ] **CAC-09:** Falha de persistência → `500` com mensagem amigável, saldo anterior mantido e sem registro de compra (provado em teste SQLite).
- [ ] **CAC-10:** Débito e registro persistem juntos no mesmo `SaveChangesAsync` (provado em teste SQLite).
- [ ] **CAC-11:** Saldo nunca fica negativo em nenhum cenário testado.
- [ ] **PRE-01 a PRE-16:** Solicitação, recarga, histórico antigo, arquitetura de dependências, DTOs, layout `< 720px / >= 720px`, barra inferior e paleta `cores.ts` preservados.
