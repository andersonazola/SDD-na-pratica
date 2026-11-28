# CP-001 · Análise de impacto: compra de produto com saldo

**Status:** análise para revisão humana. Não é plano, não é desenho de solução e não aprova nenhuma decisão. Nenhum código, teste, configuração ou outro documento foi alterado. Nada foi executado (sem build, testes, API ou app).

**Data da análise:** 2026-11-25. As linhas citadas (`arquivo:Lx-Ly`) valem para o estado do disco nessa data. O Git mostra `README.md`, `docs/*.md` e `mobile/package-lock.json` modificados e `docs/demandas/` não versionada. O que mudou nesses arquivos não foi investigado.

## 0. Como ler

**Siglas das fontes**

| Sigla | Arquivo (pasta `docs/demandas/CP-001-compra-com-saldo/`) |
|---|---|
| **02** | `02-historia-rica.md`: regras RN01–RN04, critérios CA01–CA05 do PDF, perguntas P0–P10, hipóteses H1–H3 |
| **03** | `03-criterios-de-aceite.md`: critérios CAC-01 a CAC-11 |
| **04** | `04-exploracao-repositorio.md`: mapa da arquitetura atual |

**Grau de confirmação (usado em toda tabela)**

| Grau | Significado |
|---|---|
| **Confirmado** | O fato foi lido no código ou na configuração nesta análise (caminho e linha na evidência). A **consequência** descrita é a que decorre diretamente do fato, e não uma solução. |
| **Hipótese** | Consequência provável, mas que depende de comportamento não executado, de biblioteca não verificada ou de uma escolha ainda não feita. Não vale como requisito. |
| **Decisão pendente** | Exige resposta do negócio ou escolha de arquitetura. Esta análise não escolhe. Aponta o que está em jogo e quais itens de 02/03 dependem disso. |

**Convenção de caminhos:** `Domain/`, `Application/`, `Repository/`, `Api/`, `Tests/` = `backend/src/CardPlay.<Projeto>/` (testes em `backend/tests/CardPlay.Tests/`). `mobile/` = `mobile/src/` salvo indicação.

--- 

## 1. Resumo

1. **Nenhum ponto do código implementa qualquer parte da compra.** Não há endpoint, método de domínio que reduza saldo, exceção de saldo insuficiente ou de produto inexistente, busca de produto por id, nem tela de confirmação. A única marca é o botão desabilitado "Usar cartão / Em breve" (`mobile/componentes/CardProduto.tsx:L21-L24`). Confirmado.
2. **O ponto mais sensível é RN04** ("produto, quantidade, valor, data e hora" + débito e registro juntos). `MovimentacaoCartao` hoje guarda só `Id`, `CartaoId`, `Valor`, `Descricao`, `DataHora` (`Domain/Entidades/MovimentacaoCartao.cs:L19-L23`) e não tem produto nem quantidade. Como representar a compra é uma **decisão pendente** que atravessa Domain, Repository (migration), DTO, contrato HTTP, tipo do mobile e tela de histórico.
3. **A regra "saldo não pode ficar negativo" (RN03) não tem código nem teste** e o saldo hoje só sobe (`Domain/Entidades/Cartao.cs:L48`). A concorrência (P7) não tem mecanismo: o `Cartao` não tem token de concorrência e o serviço não abre transação explícita.
4. **A falha de CAC-09 hoje chegaria ao cliente como "Erro interno" 500 com a mensagem bruta da exceção** (`Api/Tratamento/TratadorExcecoes.cs:L18, L25`). O mobile mostra esse texto (`mobile/api/clienteHttp.ts:L13-L20`). Confirmado como comportamento atual para exceções não mapeadas.
5. **Os testes existentes não cobrem persistência real.** O repositório falso deixa `AdicionarMovimentacao` vazio (`Tests/CartaoServicoTestes.cs:L76-L78`). Nada em `backend/tests/` usa EF Core ou SQLite. As garantias de RN04 e CAC-10 não são verificáveis hoje por teste.
6. **As regras do repositório e a documentação proíbem a compra "até ser explicitamente implementada"** (`AGENTS.md`, `README.md:L171`, `docs/ui.md:L36`, `docs/product.md`). Se o CP-001 vier a ser implementado, esses textos passam a divergir do sistema. Isso é impacto documental, não de comportamento (seção 9).
7. **Há 15 decisões pendentes (D-00 a D-14, seção 12)** e nenhuma delas tem responsável nomeado (P0 do 02).

---

## 2. Conferência dos registros 02, 03 e 04 contra o código

### 2.1 O que do 04 foi reconferido e bate com o código

| Afirmação do 04                                                         | Onde conferi                                                                                                                 | Resultado  |
| ----------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- | ---------- |
| Só `Cartao.Recarregar` altera o saldo (aumenta); nenhum método o reduz  | `Domain/Entidades/Cartao.cs:L40-L52`, `L18` (`private set`)                                                                  | Confirmado |
| `MovimentacaoCartao` sem tipo, produto ou quantidade                    | `MovimentacaoCartao.cs:L19-L23`                                                                                              | Confirmado |
| Fluxo da recarga: serviço busca, chama domínio, registra, salva uma vez | `Application/Servicos/CartaoServico.cs:L35-L45`                                                                              | Confirmado |
| `ListarMovimentacoesAsync` ordena por `DataHora` decrescente em memória | `CartaoServico.cs:L47-L56`; `Repository/Repositorios/CartaoRepositorio.cs:L17-L22` (`Include`)                               | Confirmado |
| Sem exceção de produto não encontrado ou saldo insuficiente             | `Domain/Excecoes/` (apenas `CartaoNaoEncontrado`, `NomeTitularInvalido`, `RecargaInvalida`)                                  | Confirmado |
| `IProdutoRepositorio` só tem `ListarAsync`                              | `Application/Contratos/Repositorios/IProdutoRepositorio.cs:L7`                                                               | Confirmado |
| Exceção não mapeada → 500 com `Detail = exception.Message`              | `Api/Tratamento/TratadorExcecoes.cs:L14-L27`                                                                                 | Confirmado |
| Sem concorrência/transação explícita                                    | `Repository/Configuracoes/CartaoConfiguracao.cs` (sem `IsConcurrencyToken`/`RowVersion`); `CartaoServico.cs` (sem transação) | Confirmado |
| Catálogo não lê `disponivel`                                            | `mobile/telas/TelaCatalogo.tsx`, `mobile/componentes/CardProduto.tsx` (sem ocorrência)                                       | Confirmado |
| Botão desabilitado "Usar cartão / Em breve"                             | `CardProduto.tsx:L21-L24`                                                                                                    | Confirmado |
| `Movimentacao` mostrada com prefixo fixo `+`                            | `mobile/telas/TelaMovimentacoes.tsx:L34`                                                                                     | Confirmado |
| `IExceptionHandler` único, DI de 4 `AddScoped`                          | `Api/Program.cs:L15, L20-L23`                                                                                                | Confirmado |

### 2.2 Divergências, omissões e entradas ausentes

| # | Tipo | Descrição | Evidência | Efeito na análise |
|---|---|---|---|---|
| V-01 | Omissão no 04 | O 04 cita o `+` fixo (`L34`), mas não registra que a tela de histórico está redigida só para recargas: título "Movimentações", subtítulo "Histórico simples das **recargas** deste cartão", estado vazio "Nenhuma **recarga** ainda", e texto sem cartão "as recargas aparecerão aqui". | `mobile/telas/TelaMovimentacoes.tsx:L14-L15, L22-L23, L27, L34` | Amplia o impacto de H1/P10 sobre a interface (IMP-U05). Confirmado. |
| V-02 | Omissão no 04 | O 04 não lista os textos "A compra ainda não está disponível nesta versão" (catálogo) e "Recarga simulada. Nada é cobrado de verdade." | `TelaCatalogo.tsx:L48-L50`; `TelaRecarga.tsx:L44-L46` | Textos que deixam de valer se a compra existir (IMP-U02, IMP-DOC01). Confirmado. |
| V-03 | Termo duplo na UI | A aba se chama **"Histórico"** (`title`), a tela se chama **"Movimentações"**, e o tipo/rota é `Movimentacao(es)`. O 02/03 usam "histórico" e a pergunta P10 pergunta se é a mesma lista. O código usa os dois nomes para a mesma tela. | `mobile/navegacao/NavegacaoAbas.tsx:L13, L60-L66`; `TelaMovimentacoes.tsx:L14` | Reforça, sem resolver, P10. Confirmado. |
| V-04 | Omissão no 04 | `CartaoContexto.atualizar` está exposto no contexto mas **nenhuma tela o chama** (só definido e repassado). O 04 cita `atualizar` como parte do contexto sem dizer que está sem uso. | `mobile/estado/CartaoContexto.tsx:L14, L34-L41, L98-L99`; busca em `mobile/src/*/*.tsx` e `App.tsx` | Hoje o saldo na tela só muda por recarga/solicitação/carga inicial. Relevante para P2 e P7 (IMP-U07). Confirmado. |
| V-05 | Nuance não registrada no 04 | `CartaoRepositorio.AdicionarMovimentacao` força o estado `Added` quando a entidade já é rastreada. Isso existe porque `MovimentacaoCartao` tem chave `ValueGeneratedNever` e já nasce dentro da coleção do `Cartao` carregado. O 04 diz apenas "marca como `Added`". `docs/fluxo-recarga.md:L73, L84` descreve o desvio, mas 04 não. | `CartaoRepositorio.cs:L29-L42`; `MovimentacaoCartaoConfiguracao.cs:L13-L14` | Qualquer novo registro de compra que passe pela coleção do cartão precisa respeitar o mesmo cuidado. Hipótese quanto ao motivo exato (comportamento do EF não executado), Confirmado quanto ao código. |
| V-06 | Termos distintos 02 × 03 | O 02 numera os critérios do PDF como **CA01–CA05**; o 03 os renumera como **CAC-01 a CAC-11** e acrescenta critérios sem CA correspondente (CAC-02, CAC-03, CAC-04, CAC-10, CAC-11, derivados de RN01–RN04) e divide CA04 em CAC-07 e CAC-08. | `02 §7`; `03 §4` | Rastreabilidade mantida aqui pelo ID do 03, com o CA/RN de origem citado. Não verifiquei o PDF. |
| V-07 | Lacuna de cobertura entre 02/03 | P3 (confirmação repetida), P7 (concorrência) e P8 (acompanhar o valor gasto) não têm critério de aceite associado; o 03 já admite isso (§5). | `03 §5` | Nesta análise aparecem como impactos "decisão pendente", sem critério verificável. |
| V-08 | Não reconferido | `COMECEPORAQUI.md`: o 04 diz que `README.md`/`AGENTS.md` o apontam na raiz mas o arquivo está em `docs/`. Conferi que **não existe na raiz** (`Test-Path COMECEPORAQUI.md` = falso). Não segui a divergência: não afeta a compra. | `04 §6.1` | Apenas registrado. |

Nenhuma divergência entre as regras RN01–RN04 e o código atual contradiz o 04. Todas as lacunas acima são omissões ou nuances.

---

## 3. Mapa de rastreabilidade: regra/critério → componentes

Legenda: **●** = o componente precisa ser alterado ou ampliado **se** a regra for implementada (consequência do que o código hoje não tem); **○** = componente lido ou exercitado, a preservar; **?** = depende de decisão pendente; **—** = sem relação.

| Regra / critério | Interface (mobile) | API e contrato | Application | Domain | Repository / banco | Testes |
|---|---|---|---|---|---|---|
| **RN01** / CAC-04 (1 unidade, preço cadastrado) | ● `CardProduto`, `TelaCatalogo`; ○ `produtoApi.listar` | ? corpo da requisição de compra (D-05) | ● obter produto por id (não existe); ○ `ProdutoServico` | ○ `Produto.Preco` | ● `IProdutoRepositorio` só lista; ○ `ProdutoConfiguracao` | ● nenhum teste de `Produto`/`ProdutoServico` |
| **RN02** / CAC-01, CAC-03 (identificar, ver produto e valor, confirmar) | ● nova etapa de confirmação (não existe); ○ `CartaoContexto`, AsyncStorage | ? identificação do cartão (D-02), confirmação no servidor (D-04) | ? | — | — | ● mobile sem testes |
| **RN03** / CAC-01, 05–08, 11 (cartão e produto existem, saldo ≥ valor, saldo ≥ 0) | ● exibição do erro | ● mapeamento HTTP de exceções novas; ○ 404 de cartão | ● orquestração, validação de produto | ● método que reduza saldo (não existe) | ● leitura e gravação de `Cartao.Saldo`; ? concorrência (D-09) | ● ver seção 8 |
| **RN04** / CAC-02, 09, 10 (débito + registro juntos, com produto, quantidade, valor, data/hora) | ● `TelaMovimentacoes`, `tipos/index.ts` | ● `MovimentacaoResposta` / novo contrato (D-01) | ● `CartaoServico` ou novo caso de uso | ● `MovimentacaoCartao` / entidade nova (D-01) | ● migration, configuração de tabela | ● integração com banco (ausente) |
| **CA01** / CAC-01 (R$ 50 − R$ 20 = R$ 30, 1 registro) | ○ `CartaoVirtual` (saldo) | ○ `CartaoResposta.Saldo` | ● | ● | ● | ● |
| **CA02** / CAC-05 (saldo = preço → 0) | — | — | ● | ● comparação `>=` | ○ `decimal` (18,2) | ● |
| **CA03** / CAC-06 (saldo insuficiente) | ● mensagem | ● status e corpo (D-07) | ● | ● exceção nova | — | ● |
| **CA04** / CAC-07 (cartão inexistente) | ● mensagem | ○ `CartaoNaoEncontradoException` → 404 | ○ `ObterCartaoAsync` | ○ | — | ● |
| **CA04** / CAC-08 (produto inexistente) | ● mensagem | ● status e corpo (D-07) | ● | ● exceção nova | ● | ● |
| **CA05** / CAC-09 (falha ao efetivar) | ● mensagem; ○ fluxo POST + GET em `recarregar` | ● hoje cai em 500 com mensagem bruta | ○ | — | ○ `SaveChangesAsync` | ● ausente |
| **Fora do escopo** (carrinho, múltiplas unidades, cancelamento, estorno) | — | — | — | — | — | — |

---

## 4. Impactos por camada

Cada linha: **ID** · regra/critério · evidência · consequência prevista · grau. "Consequência" descreve o que **deixa de funcionar, falta ou muda de significado**, não a solução.

### 4.1 Interface (mobile)

| ID | Regra / critério | Evidência | Consequência prevista | Grau |
|---|---|---|---|---|
| IMP-U01 | RN02, CAC-01, CAC-03 | `mobile/componentes/CardProduto.tsx:L21-L24`: `<Pressable disabled>` + rótulos "Usar cartão" e "Em breve" | O ponto de entrada visual da compra existe, mas está desabilitado de propósito. Habilitá-lo muda um comportamento que as regras do repositório mandam preservar até a demanda ser explícita (ver IMP-DOC01). | Confirmado |
| IMP-U02 | RN02, CAC-03 | `mobile/telas/TelaCatalogo.tsx:L48-L50`: "A compra ainda não está disponível nesta versão."; `L56-L58` renderiza `CardProduto` sem callback | O texto fica falso se a compra existir. Não há estado, rota ou componente de confirmação em nenhuma tela (`NavegacaoAbas.tsx:L10-L15` lista só 4 abas). A etapa "ver produto e valor a debitar e confirmar" não tem onde viver hoje. | Confirmado |
| IMP-U03 | RN02 | `mobile/navegacao/NavegacaoAbas.tsx:L10-L15` (`AbasParamList` com 4 telas sem parâmetros) | Onde a confirmação aparece (nova aba, modal, tela empilhada, dentro do catálogo) altera a navegação e a barra inferior. `docs/ui.md` exige barra com ícone e rótulo completos. | Decisão pendente (D-03) |
| IMP-U04 | RN02, P1, P9 | `mobile/armazenamento/cartaoSelecionado.ts:L3-L11` (um único id); `mobile/estado/CartaoContexto.tsx:L43-L67` | O "cartão identificado" na compra é, hoje, o único cartão guardado no aparelho. Não há seleção entre cartões, login, nem estado "cliente sem cartão" na compra. As telas Recarga e Histórico mostram textos de "solicite um cartão" (`TelaRecarga.tsx:L36`; `TelaMovimentacoes.tsx:L15`). | Confirmado (fato); Decisão pendente (D-02) |
| IMP-U05 | RN04, CAC-02, H1/P10 | `mobile/telas/TelaMovimentacoes.tsx:L15, L23, L27, L34` (textos de "recarga" e `+ {formatarMoeda(valor)}`); `mobile/tipos/index.ts:L9-L14` (`Movimentacao` sem tipo/produto/quantidade) | Se a compra aparecer nesta lista, o prefixo `+` fixo apresentaria um débito como crédito e os textos "recarga" ficariam imprecisos. Se aparecer em outro lugar, é uma nova tela. Em ambos os casos o tipo `Movimentacao` do mobile precisa refletir o contrato escolhido. | Confirmado (fato); consequência é Hipótese enquanto D-01 e D-06 estiverem abertas |
| IMP-U06 | CAC-06 a CAC-09, P5 | `mobile/api/clienteHttp.ts:L13-L20` (lê `detail` ou `title`); `TelaRecarga.tsx:L24-L26` (mensagem fixa de sucesso; erro = `falha.message`) | O mobile repassa o texto do servidor tal qual. A mensagem de "saldo insuficiente", "dado inválido" e "compra não concluída" vai aparecer como o servidor definir. Cor de erro deve ser vermelho (`coral`) por `docs/ui.md:L11`. | Confirmado (mecanismo); conteúdo é Decisão pendente (D-07) |
| IMP-U07 | CAC-09, CAC-10, P2, P7 | `mobile/estado/CartaoContexto.tsx:L85-L95` (`recarregar`: POST, depois GET de movimentações, depois `setCartao`/`setMovimentacoes`) | **Padrão de referência a preservar e ponto de risco:** se o POST concluir e o GET seguinte falhar, a função lança erro e a tela mostra falha, embora a operação tenha sido gravada. Numa compra isso seria "compra não concluída" exibido com débito feito, o que contraria CAC-10. Hipótese de que a compra reutilize o mesmo padrão. | Confirmado (estrutura do código); consequência é Hipótese |
| IMP-U08 | P2 | `mobile/telas/TelaCatalogo.tsx:L19-L43` (`useEffect` com `[]`, uma carga); `CardProduto.tsx:L20` (preço de `produto.preco` do estado local) | O preço visto vem da listagem carregada uma vez. Se a tela ficar montada, o valor exibido pode ficar defasado em relação ao banco. Se as telas das abas permanecem montadas é comportamento do React Navigation, não verificado aqui. | Hipótese |
| IMP-U09 | P2, P7 | `CartaoContexto.tsx:L34-L41` (`atualizar` sem uso); sem nova leitura de saldo fora de recarga | O saldo exibido pode ficar defasado frente a outro dispositivo ou ao servidor. Impacta o que o cliente vê antes de confirmar (RN02). | Hipótese |
| IMP-U10 | P3 | `TelaRecarga.tsx:L74-L77` (`disabled={enviando}`) | Hoje a única proteção contra toque repetido na recarga é estado local da tela. Não há chave de idempotência em nenhuma camada. | Confirmado (estado atual); resultado esperado para a compra é Decisão pendente (D-08) |
| IMP-U11 | RN01 | `mobile/api/produtoApi.ts:L5-L7`; `mobile/tipos/index.ts:L16-L23` (`disponivel: boolean`) | O tipo `Produto` já carrega `disponivel`, mas nenhuma tela o usa. Se `disponivel` for regra (P4), o catálogo e o botão são afetados. | Confirmado (fato); Decisão pendente (D-06) |

### 4.2 API e contratos HTTP

| ID | Regra / critério | Evidência | Consequência prevista | Grau |
|---|---|---|---|---|
| IMP-A01 | RN01–RN04 | `Api/Controllers/CartoesController.cs:L18-L60` (4 ações: `Solicitar`, `Obter`, `Recargas`, `Movimentacoes`); `Api/Controllers/ProdutosController.cs:L18-L24` (só `Listar`); `Api/CardPlay.Api.http` (5 chamadas) | Não existe endpoint de compra. Rota, verbo, corpo, respostas e onde ele mora (`CartoesController` ou outro) são escolhas em aberto. Controllers devem continuar só recebendo, delegando e devolvendo (`AGENTS.md`). | Confirmado (ausência); Decisão pendente (D-05) |
| IMP-A02 | CAC-06, CAC-07, CAC-08, CAC-09, P5 | `Api/Tratamento/TratadorExcecoes.cs:L14-L19` (400 para `RecargaInvalida`/`NomeTitularInvalido`; 404 para `CartaoNaoEncontrado`; qualquer outro → 500 "Erro interno") | Exceções novas de saldo insuficiente e produto inexistente, se existirem, **caem em 500** até serem mapeadas. O 02/03 pede "informa saldo insuficiente" e "informa dado inválido": o código atual não tem status nem texto para elas. | Confirmado (comportamento atual); status e textos são Decisão pendente (D-07) |
| IMP-A03 | CAC-07 | `TratadorExcecoes.cs:L17`; `CartaoServico.cs:L58-L67` | **Possível tensão de vocabulário:** CA04/CAC-07 dizem "dado inválido"; hoje cartão inexistente devolve 404 "Recurso não encontrado" com "Cartão {id} não foi encontrado." (`Domain/Excecoes/CartaoNaoEncontradoException.cs:L5-L6`). Se "dado inválido" significa um status/corpo diferente, a compra divergiria do comportamento da recarga para o mesmo erro. | Decisão pendente (D-07) |
| IMP-A04 | CAC-09, P5 | `TratadorExcecoes.cs:L21-L27` (`Detail = exception.Message`, `Type = nome da exceção`, inclusive para 500) | Uma falha de persistência na compra (por exemplo, exceção de banco) devolveria ao cliente a mensagem interna da exceção no `detail`, que o mobile exibe. Isso não atende "informa que a compra não foi concluída" sem tratamento próprio. | Confirmado (mecanismo); impacto na compra é Hipótese |
| IMP-A05 | RN02, P2 | `Api/Controllers/ProdutosController.cs`; `Application/Dtos/ProdutoResposta.cs` (inferido pelo mapeador, `MapeadorProduto.cs:L10-L17`) | O contrato atual de produto não tem GET por id. O mobile envia/lê os dados de produto da listagem. Se a requisição de compra carregar o preço visto pelo cliente (P2), é um campo novo no contrato. Se carregar só o id, o servidor decide o valor. | Decisão pendente (D-04, D-05) |
| IMP-A06 | CAC-02, P6 | `Application/Dtos/MovimentacaoResposta.cs:L5-L8` (`Id`, `Valor`, `Descricao`, `DataHora`); `mobile/tipos/index.ts:L9-L14` | Contrato espelhado à mão entre servidor e mobile. Acrescentar campos de compra exige alterar os dois lados. `Program.cs` não define política de nomes JSON; a correspondência PascalCase→camelCase depende do padrão do ASP.NET Core, sem teste de contrato. | Confirmado (contrato atual); consequência é Hipótese |
| IMP-A07 | RN03 | `Api/Program.cs:L12-L15, L20-L23` | Se surgir um novo serviço ou repositório, ele precisa de `AddScoped` no composition root. Se o caso de uso entrar em `CartaoServico`, nenhum registro novo. Depende de D-10. | Hipótese |

### 4.3 Application (casos de uso, DTOs, contratos)

| ID | Regra / critério | Evidência | Consequência prevista | Grau |
|---|---|---|---|---|
| IMP-P01 | RN03, CAC-08 | `Application/Contratos/Repositorios/IProdutoRepositorio.cs:L7` (apenas `ListarAsync`); `Application/Servicos/ProdutoServico.cs:L17-L21` | Não há como buscar **um** produto pelo id. A compra precisa do produto (preço, existência, talvez disponibilidade). Sem esse contrato, o caso de uso não consegue validar RN01/RN03. | Confirmado (lacuna) |
| IMP-P02 | RN03, RN04 | `Application/Servicos/CartaoServico.cs:L14-L17` (construtor recebe **só** `ICartaoRepositorio`) | O serviço que orquestra recarga não conhece produtos. Onde o caso de uso mora (`CartaoServico` com `IProdutoRepositorio` injetado, ou novo serviço) muda construtor, DI e testes. `AGENTS.md`: orquestração na Application; `Services` só para integrações externas. | Decisão pendente (D-10) |
| IMP-P03 | RN04, CAC-10 | `CartaoServico.cs:L35-L45` (padrão: obter, chamar regra do domínio, `AdicionarMovimentacao`, `SalvarAlteracoesAsync`, mapear) | **Padrão a preservar:** a regra de negócio fica na entidade; o serviço coordena; um único `SaveChanges`. A compra seguiria o mesmo desenho para manter saldo e registro juntos. Hipótese de que esse desenho se aplique à compra. | Confirmado (padrão); aplicação à compra é Hipótese |
| IMP-P04 | CAC-01 | `Application/Mapeamentos/MapeadorCartao.cs:L8-L28`; `Application/Dtos/CartaoResposta.cs` | O resultado da compra precisa devolver algo (O 02 §6 diz que "o que o cliente vê depois" não foi definido). Se devolver `CartaoResposta`, o saldo novo chega por ele. Se devolver o registro da compra, é DTO novo. | Decisão pendente (D-05) |
| IMP-P05 | CAC-02, CAC-10 | `ICartaoRepositorio.cs:L7-L10`; `ICartaoServico.cs:L7-L10` | **Efeito colateral de compilação:** o `CartaoRepositorioEmMemoria` de teste implementa `ICartaoRepositorio` por inteiro (`Tests/CartaoServicoTestes.cs:L58-L85`). Qualquer membro novo na interface quebra a compilação do teste até ser implementado no falso. Confirmado por construção. | Confirmado |
| IMP-P06 | CAC-06, CAC-08 | `Domain/Excecoes/`; `CartaoServico.cs:L58-L67` (`ObterCartaoAsync` lança só `CartaoNaoEncontradoException`) | Não há equivalente para produto. Sem ele, "produto inexistente" não tem representação nem status. | Confirmado (lacuna) |

### 4.4 Domain

| ID | Regra / critério | Evidência | Consequência prevista | Grau |
|---|---|---|---|---|
| IMP-D-a | RN03, CAC-05, CAC-06, CAC-11 | `Domain/Entidades/Cartao.cs:L18` (`Saldo { get; private set; }`), `L40-L52` (`Recarregar` é o único que muda `Saldo`, com `+=`) | O saldo só pode ser alterado por métodos do `Cartao`. Não há operação de débito nem regra de saldo mínimo. Qualquer débito entra pela entidade, e não por fora dela, para respeitar `private set`. A regra `saldo >= valor` (CAC-05 aceita igualdade) precisa de um ponto no domínio. | Confirmado (estado atual); desenho é Hipótese |
| IMP-D-b | RN04 | `Domain/Entidades/MovimentacaoCartao.cs:L19-L23`; `L25-L28` (`Criar` é `internal`) | A entidade de registro hoje não tem produto, quantidade nem tipo. Para RN04 ela é ampliada, ou outra entidade é criada, ou a informação se limita a `Descricao`. Cada caminho tem custo diferente em dados, contrato e histórico das recargas já gravadas. | Decisão pendente (D-01) |
| IMP-D-c | RN04, CAC-02 | `MovimentacaoCartao.cs:L16` (`DataHora = DateTime.UtcNow`) | Já é UTC, conforme `AGENTS.md`. O formato e o fuso **exibidos** são do mobile (`formatacao.ts:L8-L13`). | Confirmado (UTC); formato é Decisão pendente (D-12) |
| IMP-D-d | RN01 | `Domain/Entidades/Produto.cs:L28-L33` (só dados; sem comportamento; `Preco` e `Disponivel`) | `Produto` não tem regra de "comprável". Se `Disponivel` ou preço > 0 passarem a valer (P4), é uma regra nova de domínio. Hoje o seed só tem preços de 4,00 a 79,00 e todos `Disponivel = true` (`ProdutoConfiguracao.cs:L34-L76`), então nenhum caso limite aparece nos dados atuais. | Confirmado (estado); decisão é Pendente (D-06) |
| IMP-D-e | CAC-06, CAC-08 | `Domain/Excecoes/RecargaInvalidaException.cs` (mensagem "A recarga deve ter valor maior que zero.") | O nome e a mensagem da exceção existente são específicos de recarga. Reaproveitá-la para compra seria enganoso. Decisão de nomes e mensagens fica para o negócio (P5). | Hipótese |

### 4.5 Persistência (EF Core / SQLite)

| ID | Regra / critério | Evidência | Consequência prevista | Grau |
|---|---|---|---|---|
| IMP-R01 | RN04 | `Repository/Configuracoes/MovimentacaoCartaoConfiguracao.cs:L11-L26` (colunas `Valor` TEXT(18,2), `Descricao` ≤ 120, `DataHora`; sem coluna de produto/quantidade) | Se produto e quantidade viram colunas (ou tabela nova), é necessário uma **migration nova**. Só existe `20260917150057_Inicial` e o snapshot (`Repository/Migrations/`). A API aplica migrations na subida (`Program.cs:L38-L42`). O `cardplay.db` local existente já tem recargas gravadas. | Confirmado (estado); necessidade de migration é Hipótese (depende de D-01) |
| IMP-R02 | RN04 | `Repository/Configuracoes/CartaoConfiguracao.cs:L33-L40` (1 Cartão → N Movimentações, FK `CartaoId`, cascade) | `Produto` não tem relação com nenhuma tabela (04 §2.5; `ProdutoConfiguracao.cs`). Ligar o registro da compra ao produto cria a primeira FK para `Produtos`, ou guarda cópia dos dados. Escolha afeta o que acontece se o preço ou o nome do produto mudarem depois. | Decisão pendente (D-01) |
| IMP-R03 | RN04 (linhas antigas) | `MovimentacaoCartaoConfiguracao.cs`; todas as linhas existentes são recargas | Registros antigos não têm produto nem quantidade. Qualquer coluna nova precisa conviver com eles, e a tela de histórico precisa saber distinguir os dois tipos. | Hipótese |
| IMP-R04 | RN04, CAC-10, CAC-09 | `Repository/Repositorios/CartaoRepositorio.cs:L44-L47` (`SaveChangesAsync` único); `L29-L42` (`AdicionarMovimentacao` força `Added`) | Saldo e movimentação saem do mesmo `SaveChangesAsync`. A atomicidade é a garantia padrão do EF Core por chamada, **não confirmada neste repositório** (sem teste com banco). A compra herdaria essa mesma garantia não testada. | Confirmado (código); atomicidade em execução é Hipótese |
| IMP-R05 | RN03, CAC-11, P7 | `CartaoConfiguracao.cs:L22-L25` (`Saldo` sem token de concorrência); `CartaoRepositorio.cs:L17-L22` (lê entidade rastreada com `Include`) | O fluxo é ler o cartão, alterar o saldo em memória e gravar. Duas compras simultâneas sobre o mesmo cartão podem ler o mesmo saldo. Se o SQLite/EF impedem isso aqui, não foi verificado. | Hipótese |
| IMP-R06 | RN03 | `CartaoConfiguracao.cs:L22-L25` (decimal como `TEXT`, precisão 18,2) | Saldo e preço são texto no SQLite. Qualquer verificação de saldo feita **no banco** (e não em memória) ou agregação sobre `decimal` pode ter limitações do provedor SQLite do EF Core. Hoje todo o cálculo de saldo é em memória (`Cartao.cs:L48`). Limitação do provedor não verificada nesta análise. | Hipótese |
| IMP-R07 | CAC-02, P6 | `MovimentacaoCartaoConfiguracao.cs:L25-L26` (`DataHora` sem conversão de `Kind`); `mobile/util/formatacao.ts:L8-L13` (`new Date(iso)`) | Se o provedor SQLite devolver `DateTime` com `Kind` não especificado, a serialização JSON pode sair sem o indicador `Z` e o `new Date(iso)` do mobile interpretaria como horário local. Isso mudaria a hora exibida no registro da compra. Não executado. | Hipótese |
| IMP-R08 | RN04 | `MovimentacaoCartaoConfiguracao.cs:L21-L23` (`Descricao` ≤ 120); `ProdutoConfiguracao.cs:L14-L16` (`Nome` ≤ 80) | Se o nome do produto for gravado na `Descricao`, o limite de 120 e o nome de até 80 caracteres são relevantes. O domínio não limita o tamanho (`Cartao.cs:L47`). | Hipótese |

### 4.6 Testes

Detalhe por critério na seção 8. Impactos de estrutura:

| ID | Regra / critério | Evidência | Consequência prevista | Grau |
|---|---|---|---|---|
| IMP-T01 | RN04, CAC-09, CAC-10 | `Tests/CartaoServicoTestes.cs:L76-L78` (`AdicionarMovimentacao` vazio no falso); `L40` (`VezesSalvo == 2`); nenhum teste usa `CardPlayDbContext`/SQLite | Os testes do serviço **não exercitam** a gravação conjunta nem o desvio de `AdicionarMovimentacao`. O próprio `docs/fluxo-recarga.md:L78` registra que o histórico do teste só enxerga a movimentação porque ela já está na coleção do mesmo objeto. Para a compra, atomicidade e CAC-09 não ficam verificáveis com o falso atual. | Confirmado |
| IMP-T02 | RN03, CAC-08 | busca em `backend/tests/`: sem `ProdutoServico`/`Produto` | Não há teste de produto nem de `ProdutoServico`. | Confirmado |
| IMP-T03 | CAC-06 a CAC-09, P5 | Nenhum teste de controller, `TratadorExcecoes` ou contrato HTTP (04 §4.4; `backend/tests/` contém só `CartaoServicoTestes.cs` e `CartaoTestes.cs`) | O mapeamento exceção→HTTP e as mensagens não têm teste. | Confirmado |
| IMP-T04 | Todos | `mobile/package.json` sem script de teste; nenhum `*.test.*` (04 §4.4, não reverificado) | Sem teste automático da confirmação, do fluxo de erro e do histórico no mobile. | Confirmado por 04; não reverificado |
| IMP-T05 | Preservação | `Tests/CartaoTestes.cs`: `Recarregar_ValorIgualOuInferiorAZero_Rejeita`, `Recarregar_ValorValido_AtualizaSaldo`, `Recarregar_ValorValido_RegistraMovimentacao`, `Recarregar_SemDescricao_UsaDescricaoPadrao`; `CartaoServicoTestes.cs`: 3 testes | Os testes de recarga são a rede de segurança dos comportamentos a preservar (seção 7). Mudanças em `MovimentacaoCartao` ou `Cartao` os exercitam. | Confirmado |

### 4.7 Documentação (impacto documental, fora da escrita desta análise)

| ID | Regra / critério | Evidência | Consequência prevista | Grau |
|---|---|---|---|---|
| IMP-DOC01 | Geral | `AGENTS.md` ("Não implemente compra"; "O botão ... deve permanecer visível e desabilitado até a demanda ser explicitamente implementada"); `README.md:L7, L22-L24, L171`; `docs/ui.md:L36`; `docs/product.md:L12, L16, L31`; `docs/COMECEPORAQUI.md:L41, L44, L239`; `docs/backlog.md` | Esses textos declaram que a compra não existe e que não deve ser implementada. Se o CP-001 for aprovado e implementado, eles ficam desatualizados. Decidir se e quando atualizá-los é do humano. Não alterei nenhum. | Confirmado (textos); necessidade de atualizar é Hipótese |
| IMP-DOC02 | RN04 | `docs/architecture.md:L78` ("MovimentacaoCartao: ... Nesta versão, só recargas."); `L81` | Descrição do modelo e do fluxo seria afetada se `MovimentacaoCartao` passar a registrar compras. | Confirmado (texto); Hipótese (afeta) |
| IMP-DOC03 | Geral | `docs/exemplo-prompt-criacao.md` (L47, L174, L192, L222-L224) | Documento de exemplo didático que proíbe antecipar regras de compra. Não está claro se continua válido para o CP-001. | Decisão pendente (D-14) |

---

## 5. Dados lidos e alterados por cenário

Base: fluxo da recarga existente (`CartaoServico.cs:L35-L45`) como referência de padrão. O que a compra leria ou gravaria é **consequência das regras**, e não a descrição de uma implementação escolhida.

| Cenário (03) | Dados lidos | Dados alterados | Saída esperada pelo 03 | O que o código atual oferece |
|---|---|---|---|---|
| CAC-01 compra concluída | `Cartoes` (id, saldo); `Produtos` (id, preço); (talvez `Disponivel`, D-06) | `Cartoes.Saldo` (−preço); um novo registro de compra | Saldo 30,00; 1 registro | Cartão: `ObterPorIdAsync`. Produto por id: **não existe**. Débito: **não existe**. Registro de compra: **não existe**. |
| CAC-02 conteúdo do registro | `MovimentacoesCartao` | — | produto, quantidade, valor, data/hora | Só `Valor`, `Descricao`, `DataHora` |
| CAC-03 antes de confirmar | `Produtos` (nome, preço); saldo exibido | — | produto e valor visíveis | `CardProduto` mostra nome e preço; sem tela de confirmação |
| CAC-04 1 unidade, preço cadastrado | `Produtos.Preco` | — | quantidade 1; débito = preço | Preço em `ProdutoResposta.Preco`; sem campo de quantidade |
| CAC-05 saldo = preço | idem CAC-01 | `Saldo` → 0 | saldo 0,00; 1 registro | `decimal` (18,2); sem comparação `>=` |
| CAC-06 saldo menor | `Cartoes`, `Produtos` | nada | "saldo insuficiente" | Sem regra nem exceção |
| CAC-07 cartão inexistente | `Cartoes` (busca falha) | nada | "dado inválido" | `CartaoNaoEncontradoException` → 404 (nome e texto diferentes de "dado inválido") |
| CAC-08 produto inexistente | `Produtos` (busca falha) | nada | "dado inválido" | Sem busca por id, sem exceção |
| CAC-09 falha ao efetivar | idem CAC-01 | nada (saldo anterior mantido) | "compra não concluída" | Qualquer exceção → 500 "Erro interno" com mensagem bruta; `SaveChangesAsync` é único |
| CAC-10 invariante débito = registro | `Cartoes.Saldo`, `MovimentacoesCartao` antes e depois | — | queda do saldo = valor do registro | Para recarga, mesmo `SaveChanges` (não testado com banco) |
| CAC-11 saldo ≥ 0 | `Cartoes.Saldo` | — | saldo ≥ 0 | Sem regra; sem token de concorrência |

---

## 6. Contratos: o que existe e o que seria afetado

### 6.1 Contratos atuais (a preservar)

| Contrato | Forma atual | Quem depende | Evidência |
|---|---|---|---|
| `POST api/cartoes/{id}/recargas` | corpo `{ valor, descricao? }` → `CartaoResposta`; 200/400/404 | `mobile/api/cartaoApi.ts:L13-L15`, `CartaoContexto.recarregar` | `CartoesController.cs:L38-L49` |
| `GET api/cartoes/{id}` | `CartaoResposta` (`Id`, `NomeTitular`, `CodigoAmigavel`, `Saldo`, `DataCriacao`) | `cartaoApi.obter`, `carregarPorId` | `CartoesController.cs:L29-L36`; `MapeadorCartao.cs:L8-L18` |
| `GET api/cartoes/{id}/movimentacoes` | lista de `MovimentacaoResposta` (`Id`, `Valor`, `Descricao`, `DataHora`) | `cartaoApi.listarMovimentacoes`, `TelaMovimentacoes` | `CartoesController.cs:L51-L60`; `MovimentacaoResposta.cs:L5-L8` |
| `GET api/produtos` | lista de `ProdutoResposta` (inclui `Disponivel`) | `produtoApi.listar`, `TelaCatalogo` | `ProdutosController.cs:L18-L24`; `MapeadorProduto.cs:L10-L17` |
| Erros | `ProblemDetails` com `Status`, `Title`, `Detail`, `Type` | `clienteHttp.lerErro` (`detail` ou `title`) | `TratadorExcecoes.cs:L21-L27`; `clienteHttp.ts:L13-L20` |
| ID do cartão no aparelho | chave `@cardplay/cartaoId` | `CartaoContexto` | `cartaoSelecionado.ts:L3-L11` |

### 6.2 Contratos que a compra tocaria (consequência, sem escolha)

| Contrato | Pergunta que a regra deixa aberta | Itens relacionados |
|---|---|---|
| Entrada da compra (id do cartão, id do produto, confirmação, preço visto?) | RN02 pede identificar cartão, selecionar produto e confirmar; não diz o que o servidor recebe nem se valida o preço visto (P2). | D-02, D-04, D-05 |
| Saída da compra | 02 §6: "o que o cliente vê depois da conclusão" não foi definido. | D-05 |
| Erros da compra | Códigos HTTP e textos de saldo insuficiente, dado inválido, falha. | D-07 |
| `MovimentacaoResposta` / `Movimentacao` (mobile) | Mudam se o registro da compra aparecer na mesma lista (H1/P10) e incluir produto e quantidade (RN04). | D-01, D-06 |
| `CartaoResposta` | Nada indica mudança necessária; o saldo novo já chega nele. | — |
| `ProdutoResposta` | Só muda se for preciso expor algo novo; nada confirmado. | D-06 |

---

## 7. O que precisa ser preservado

Comportamentos atuais que a compra não pode quebrar. Todos com evidência no código.

| ID | Comportamento a preservar | Evidência | Impacto se quebrar | Teste existente que o cobre |
|---|---|---|---|---|
| PRE-01 | Recarga com valor ≤ 0 é rejeitada **antes** de alterar o estado | `Cartao.cs:L42-L45` | Saldo ou histórico alterado por recarga inválida | `CartaoTestes.Recarregar_ValorIgualOuInferiorAZero_Rejeita`; `CartaoServicoTestes.RecarregarAsync_ValorInvalido_NaoAlteraSaldo` |
| PRE-02 | Recarga soma o saldo e cria a movimentação juntas, com um `SaveChanges` | `Cartao.cs:L48-L50`; `CartaoServico.cs:L41-L43` | Inconsistência saldo × histórico | `Recarregar_ValorValido_AtualizaSaldo`; `..._RegistraMovimentacao`; `RecarregarAsync_ValorValido_AtualizaSaldoERegistraMovimentacao` (com falso em memória) |
| PRE-03 | Descrição vazia da recarga vira "Recarga" | `Cartao.cs:L47` | Registro de recarga sem texto | `Recarregar_SemDescricao_UsaDescricaoPadrao` |
| PRE-04 | Recarga devolve `CartaoResposta` (200) e 404/400 como hoje | `CartoesController.cs:L38-L49` | Quebra no mobile (`recarregar`) | Nenhum teste de controller |
| PRE-05 | Histórico das **recargas existentes** continua legível e ordenado por `DataHora` decrescente | `CartaoServico.cs:L47-L56`; `TelaMovimentacoes.tsx:L30-L38` | Perda ou mudança de leitura do histórico já gravado | Nenhum teste de listagem com dados do banco |
| PRE-06 | Cartão inexistente → `CartaoNaoEncontradoException` → 404 | `CartaoServico.cs:L58-L67`; `TratadorExcecoes.cs:L17` | Mudança de erro para consulta, recarga e histórico | Nenhum |
| PRE-07 | `Cartao.Saldo` e `MovimentacaoCartao` só mudam por métodos de domínio (`private set`, `Criar` interno) | `Cartao.cs:L18`; `MovimentacaoCartao.cs:L19-L28` | Perda do encapsulamento que sustenta RN03 | `CartaoTestes` (indireto) |
| PRE-08 | Valores monetários são `decimal`, datas em UTC, sem PAN/CVV/credenciais | `Cartao.cs:L18`; `MovimentacaoCartao.cs:L16`; `AGENTS.md` | Quebra de regra do repositório | — |
| PRE-09 | Dependências entre projetos (Domain sem referência; Application → Domain; Api → todos; Services sem casos de uso) | `AGENTS.md`; `.csproj` (conferidos pelo 04) | Referência circular ou lógica de negócio em Services/controller | — (verificável só por build) |
| PRE-10 | A API não expõe entidades do EF, só DTOs | `MapeadorCartao.cs`; `MapeadorProduto.cs` | Vazamento de modelo | — |
| PRE-11 | Catálogo: um produto por linha < 720 px, duas colunas a partir daí | `TelaCatalogo.tsx:L9, L17` | Regressão visual | — |
| PRE-12 | Barra inferior com ícone e rótulo completos (`height: 78`) | `NavegacaoAbas.tsx:L27-L34` | Corte de rótulo | — |
| PRE-13 | Cores só em `cores.ts`; azul = navegação, laranja = saldo/preço/recarga, vermelho só para erro | `docs/ui.md:L9-L11`; `CardProduto.tsx` usa `cores.*` | Quebra do padrão visual | — |
| PRE-14 | Seed: seis produtos fixos, todos `Disponivel = true`; migration `Inicial` com seed | `ProdutoConfiguracao.cs:L34-L76` | Mudança involuntária no catálogo ou no banco existente | — |
| PRE-15 | Cliente HTTP só em `mobile/api/`; URL só em `config/ambiente.ts` | `clienteHttp.ts`; `AGENTS.md` | Quebra de convenção | — |
| PRE-16 | Id do cartão selecionado no AsyncStorage | `cartaoSelecionado.ts:L3-L11` | Perda do cartão ativo | — |

---

## 8. Cobertura de testes por critério (existente × lacuna)

| Critério | Testa o quê | Cobertura hoje | Lacuna (consequência das regras, não solução) |
|---|---|---|---|
| CAC-01 | saldo 50 → 30 com 1 registro | Nenhuma | Teste de domínio e de serviço da compra; integração com banco para o "um registro" |
| CAC-02 | campos do registro | Nenhuma | Depende de D-01 e D-12 |
| CAC-03 | produto e valor antes de confirmar | Nenhuma | Mobile sem testes automáticos |
| CAC-04 | quantidade 1; débito = preço | Nenhuma | Depende de D-04 (preço visto × cadastrado) |
| CAC-05 | saldo = preço → 0 | Nenhuma | Caso de fronteira do domínio |
| CAC-06 | saldo insuficiente | Nenhuma | Nenhuma regra ainda; depende de D-07 |
| CAC-07 | cartão inexistente | Parcial: só o comportamento de `CartaoNaoEncontradoException` no fluxo existente (`ObterCartaoAsync`), sem teste explícito dedicado | Teste do caminho de compra; depende de D-02, D-07 |
| CAC-08 | produto inexistente | Nenhuma | Idem |
| CAC-09 | falha ao efetivar | Nenhuma; falso em memória não provoca falha | Estratégia de provocar falha é indefinida (03 §6) |
| CAC-10 | débito e registro juntos | Parcial: recarga com falso; sem banco | Integração com EF/SQLite (ausente) |
| CAC-11 | saldo ≥ 0 | Nenhuma | Concorrência fora do critério (D-09) |

---

## 9. Riscos de regressão e hipóteses de risco

| ID | Risco | Regra/critério | Base | Grau |
|---|---|---|---|---|
| RSK-01 | Compra aparecer no histórico com `+` e textos de "recarga", mostrando débito como crédito | RN04, CAC-02, P10 | `TelaMovimentacoes.tsx:L15, L23, L27, L34` | Confirmado (fato); risco é Hipótese até D-06 |
| RSK-02 | Mudança em `MovimentacaoCartao` afeta as recargas existentes (dados antigos, testes e telas) | RN04 | `MovimentacaoCartao.cs`; `CartaoTestes.cs`; `MovimentacaoCartaoConfiguracao.cs` | Hipótese |
| RSK-03 | Novo membro em `ICartaoRepositorio` quebra o falso de teste | RN04 | `CartaoServicoTestes.cs:L58-L85` | Confirmado |
| RSK-04 | Falso em memória esconde erro de persistência do registro da compra (`AdicionarMovimentacao` vazio) | RN04, CAC-10 | `CartaoServicoTestes.cs:L76-L78`; `docs/fluxo-recarga.md:L78, L84` | Confirmado (limite do teste); erro real é Hipótese |
| RSK-05 | Duas compras simultâneas deixam o saldo negativo ou perdem um débito | RN03, CAC-11, P7 | Sem token de concorrência; sem transação explícita | Hipótese |
| RSK-06 | Toque duplo ou reenvio gera duas compras | P3 | Sem chave de idempotência; só `disabled={enviando}` local na recarga (`TelaRecarga.tsx:L76`) | Hipótese |
| RSK-07 | Preço mudar entre exibir e confirmar; cliente paga valor que não viu | RN01 × RN02, P2 | Preço da tela vem de listagem carregada uma vez (`TelaCatalogo.tsx:L19-L43`); servidor decide o valor hoje apenas por existir o dado | Hipótese |
| RSK-08 | Falha de persistência devolve 500 com mensagem interna do servidor ao usuário | CAC-09, P5 | `TratadorExcecoes.cs:L18, L25` | Confirmado (mecanismo); ocorrência na compra é Hipótese |
| RSK-09 | Mobile mostra "falha" apesar de a compra ter sido gravada (GET de atualização falha depois do POST) | CAC-09, CAC-10 | `CartaoContexto.tsx:L85-L95` | Confirmado (estrutura); aplicação à compra é Hipótese |
| RSK-10 | Produto com preço zero, sem preço ou `Disponivel = false` aceito como compra válida | RN01, P4 | `Produto.cs` sem regra; `Disponivel` sem leitura na tela ou no serviço | Confirmado (ausência de regra); efeito é Decisão pendente (D-06) |
| RSK-11 | Hora do registro exibida deslocada por falta de indicador de fuso na serialização | CAC-02, P6 | Ver IMP-R07 | Hipótese |
| RSK-12 | Habilitar o botão "Usar cartão" sem atualizar `AGENTS.md`, `README`, `ui.md` e `product.md` deixa o repositório com regras contraditórias | Geral | IMP-DOC01 | Confirmado (textos); risco é Hipótese |
| RSK-13 | Migration nova sobre `cardplay.db` existente com recargas já gravadas | RN04 | `Program.cs:L38-L42` (`Migrate()` na subida); `cardplay.db` presente em `backend/src/CardPlay.Api/` (conteúdo não aberto) | Hipótese |

---

## 10. Dependências entre componentes (fluxo que a compra atravessaria)

Mostra o caminho já existente da recarga e os pontos onde a compra não tem componente. Não define um desenho.

```mermaid
flowchart TB
  subgraph Mobile
    CP["CardProduto (botao desabilitado)"]
    TC["TelaCatalogo"]
    CC["CartaoContexto (recarregar)"]
    TM["TelaMovimentacoes (+ fixo)"]
    API["cartaoApi / produtoApi"]
  end
  subgraph Backend
    CTRL["CartoesController (sem compra)"]
    PCTRL["ProdutosController (so Listar)"]
    ERR["TratadorExcecoes (400/404/500)"]
    CS["CartaoServico (recarga)"]
    PS["ProdutoServico (so Listar)"]
    CART["Cartao.Recarregar (so soma)"]
    MOV["MovimentacaoCartao (sem produto/qtd)"]
    PROD["Produto (Preco, Disponivel)"]
    CR["CartaoRepositorio"]
    PR["ProdutoRepositorio (so Listar)"]
  end
  DB[("SQLite")]
  TC --> CP
  CC --> API
  API --> CTRL
  API --> PCTRL
  CTRL --> CS --> CART --> MOV
  CS --> CR --> DB
  PCTRL --> PS --> PR --> DB
  CTRL -. erros .-> ERR
  PROD -.- PR
  GAP1{{"sem ponte Produto → Cartao/Movimentacao"}}
  CS -.- GAP1 -.- PS
  TM -. le .- CC
```

Pontos sem componente hoje: produto por id (`IProdutoRepositorio`), débito (`Cartao`), vínculo produto↔movimentação (`MovimentacaoCartao`, tabelas), exceções de saldo e produto, endpoint, tela de confirmação, tela/lista que distinga compra de recarga.

---

## 11. O que não foi verificado

- **PDF** `CardPlay_Historia_de_Usuario_Visual.pdf` e **`01-entendimento.md`**: não abertos. RN01–RN04, CA01–CA05 e P0–P10 foram tomados como o 02 e o 03 os apresentam.
- **Nada foi executado:** build, testes, API, app, migrations. Não confirmei em execução a atomicidade do `SaveChanges`, o comportamento do EF Core com `AdicionarMovimentacao`/rastreamento, a serialização JSON de `DateTime`, o nome dos campos JSON, a concorrência no SQLite nem o tratamento de corpo inválido.
- **Comportamento do React Navigation** quanto a manter telas montadas (relevante para IMP-U08).
- **Arquivos lidos por inteiro:** todos os do backend em `Domain/`, `Application/` (exceto `CartaoResposta.cs`, `ProdutoResposta.cs`, `RecargaRequisicao`/`SolicitarCartaoRequisicao` só quanto a `RecargaRequisicao.cs`), `Repository/Repositorios`, `Configuracoes`, `Contexto`, `Controllers`, `TratadorExcecoes`, `Program.cs` e os dois arquivos de teste de serviço (`CartaoServicoTestes.cs` inteiro; `CartaoTestes.cs` só os nomes dos testes e os resumos do 04 e de `docs/fluxo-recarga.md:L77`).
- **Lidos por inteiro no mobile:** `api/*`, `armazenamento/cartaoSelecionado.ts`, `CardProduto.tsx`, `CartaoContexto.tsx`, `NavegacaoAbas.tsx`, `TelaCatalogo.tsx` (até `L58`; o restante não lido), `TelaMovimentacoes.tsx`, `tipos/index.ts`, `formatacao.ts`. `TelaRecarga.tsx` lida só em `L1-L46` e `L74-L85`. `TelaCartao.tsx` e `CartaoVirtual.tsx` só por busca de padrões (saldo e recarga), sem leitura integral. `cores.ts`, `usePaddingTela.ts`, `App.tsx`, `ambiente.ts` não abertos nesta análise.
- **Migrations** (`20260917150057_Inicial*.cs`, snapshot): só listadas, não lidas. O conteúdo do `cardplay.db` e do `mobile/.env` não foi aberto.
- **Documentação:** `README.md`, `docs/*.md` e `AGENTS.md` foram consultados por busca de termos (compra, saldo insuficiente, concorrência, transação), por `docs/backlog.md` inteiro e por trechos de `docs/fluxo-recarga.md` (L70-L95), `docs/ui.md` e `docs/architecture.md`. Não li esses arquivos por inteiro nem comparei suas alterações locais (não commitadas) com o último commit.
- **Dependências, binários e arquivos gerados** (`bin/`, `obj/`, `node_modules/`) não foram abertos.

---

## 12. Decisões pendentes para a revisão humana

Nenhuma decisão abaixo foi tomada ou sugerida aqui. A coluna "Itens que dependem" mostra o que fica sem resposta enquanto ela estiver em aberto. **D-00 bloqueia todas as outras.**

| ID | Decisão | Origem (02/03) | Componentes que ela define | Itens que dependem |
|---|---|---|---|---|
| **D-00** | Quem é o responsável pelo negócio que aprova a história, os critérios e as decisões abaixo? | P0 | Todos | Todas |
| **D-01** | Como o **registro da compra** é representado e persistido: no mesmo `MovimentacaoCartao` ampliado, em outra entidade, ou só como texto na descrição? Como convivem com as recargas existentes? | RN04, CAC-02, CAC-10, H1/P10 | `MovimentacaoCartao`/entidade nova, `MovimentacaoCartaoConfiguracao`, migration, `MovimentacaoResposta`, `tipos/index.ts`, `TelaMovimentacoes` | IMP-D-b, IMP-R01 a R03, IMP-R08, IMP-A06, IMP-U05, RSK-01, RSK-02, RSK-13 |
| **D-02** | Como o cliente **identifica o cartão** na compra (cartão guardado no aparelho, escolha, identificador informado)? O que ocorre se não tiver cartão ou não estiver identificado? | RN02, P1, P9, H3, CAC-07 | `cartaoSelecionado`, `CartaoContexto`, contrato de entrada, tratamento "sem cartão" | IMP-U04, IMP-A05, CAC-07 |
| **D-03** | Onde e como a **confirmação** acontece na interface (tela, modal, etapa) e o que o cliente vê **depois** da conclusão? E o que ocorre se ele **não confirmar**? | RN02, CAC-03, 02 §6, 03 §5 (ausências) | `CardProduto`, `TelaCatalogo`, `NavegacaoAbas`, `CartaoContexto` | IMP-U01 a U03 |
| **D-04** | **Qual preço vale** se mudar entre a exibição e a confirmação? A confirmação precisa chegar ao servidor com o preço visto? | RN01 × RN02, P2, CAC-03, CAC-04 | Contrato de entrada, regra do caso de uso | IMP-A05, IMP-U08, RSK-07 |
| **D-05** | **Forma do contrato HTTP** da compra: rota, verbo, corpo, resposta de sucesso e onde mora (`CartoesController` ou outro). | RN01–RN04 | `CartoesController`/novo controller, DTOs, `cartaoApi`, `.http` | IMP-A01, IMP-A05, IMP-P04 |
| **D-06** | **O que torna um produto comprável**: `Disponivel`, preço zero ou ausente, estoque. O histórico de compras e a compra aparecem na mesma lista (H1) ou em outra visão? | P4, P10, H1, CAC-04, CAC-08 | `Produto`, caso de uso, `CardProduto`, `TelaMovimentacoes` | IMP-D-d, IMP-U05, IMP-U11, RSK-10 |
| **D-07** | **Conteúdo e status** das mensagens de saldo insuficiente, dado inválido (inclusive se cartão inexistente continua 404 "não encontrado") e compra não concluída. | P5, CAC-06 a CAC-09 | `Domain/Excecoes`, `TratadorExcecoes`, mobile | IMP-A02 a A04, IMP-U06, IMP-D-e |
| **D-08** | Confirmações **repetidas** (duplo toque, reenvio) geram uma ou duas compras? | P3 | Contrato, caso de uso, mobile | IMP-U10, RSK-06 |
| **D-09** | Compras **simultâneas** sobre o mesmo saldo: qual o resultado esperado e qual garantia é exigida? | P7, CAC-11 | `Cartao`, `CartaoConfiguracao`, repositório | IMP-R05, RSK-05 |
| **D-10** | **Onde mora o caso de uso** (em `CartaoServico` com novo repositório de produto injetado, ou novo serviço) e que contratos novos entram em `ICartaoRepositorio`/`IProdutoRepositorio`. Decisão de arquitetura dentro de `AGENTS.md`. | RN03, RN04 | Application, Program.cs, testes | IMP-P01, IMP-P02, IMP-P05, IMP-A07 |
| **D-11** | O **histórico de compras** basta para "acompanhar o valor gasto" ou é preciso total ou outra visão? | P8, H2 | Possivelmente nova API/tela | Objetivo da história sem critério (V-07) |
| **D-12** | **Formato e fuso** da data e hora exibida do registro. | P6, CAC-02 | `formatacao.ts`, serialização | IMP-D-c, IMP-R07, RSK-11 |
| **D-13** | Como **provocar e verificar** a falha de CAC-09 e que **estratégia de teste** com banco real se aceita (o repositório hoje não tem). | CAC-09, CAC-10, 03 §6 | `backend/tests/`, repositório | IMP-T01, RSK-04 |
| **D-14** | **Atualização das regras e documentos** que hoje proíbem a compra: `AGENTS.md`, `README.md`, `docs/ui.md`, `docs/product.md`, `docs/architecture.md`, `docs/backlog.md`, `docs/COMECEPORAQUI.md`, `docs/exemplo-prompt-criacao.md` e a regra do botão desabilitado. Quem decide e quando. | Geral | Documentação | IMP-DOC01 a DOC03, RSK-12 |

**Próximo passo sugerido ao revisor (não é plano):** responder D-00 e depois as decisões que bloqueiam o contrato e o modelo (D-01, D-02, D-04, D-05, D-06, D-07), porque são elas que fixam o escopo de Domain, Repository e API. As demais (D-08 a D-14) podem ser respondidas em paralelo.
