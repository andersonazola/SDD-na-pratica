# CP-001 · Relatório de Validação por Navegação Web (Compra com Saldo)

**Rodada:** `2026-12-03-rodada-01`  
**Demanda:** CP-001 — Compra de produto com saldo ([03-criterios-de-aceite.md](../../../03-criterios-de-aceite.md), [08-validacao.md](../../../08-validacao.md), [09-review-e-testes.md](../../../09-review-e-testes.md))  
**Branch / Commit:** `CP-001-compra-com-saldo` @ `c5dda48`  
**Início da rodada (servidores):** `2026-12-03 22:17:38 -03:00`  
**Início da navegação no Chrome:** `2026-12-03 23:16:40 -03:00` *(após habilitação e permissão do remote debugging pelo usuário)*  
**Fim da execução:** `2026-12-03 23:42:09 -03:00`  
**Decisão de aceite:** Humana (este relatório fornece evidências objetivas da navegação web; não substitui aprovação formal).

---1. Por onde começo a revisão?
Reúna os commits e o diff da mudança, os critérios de aceite, a arquitetura atual e os artefatos da demanda. Inclua 08-validacao.md no contexto do prompt e confira se as referências estão corretas. Leia a saída completa antes de aceitar as conclusões.

2. Toda sugestão da IA precisa virar uma correção?
Não. Investigue a evidência e o impacto e classifique o achado. Ele pode ser um problema confirmado, uma hipótese, uma melhoria opcional, um falso positivo ou uma decisão pendente. A decisão sobre relevância e prioridade continua sendo do desenvolvedor.

3. Se há testes no projeto, o comportamento está comprovado?
Não necessariamente. Um teste pode estar escrito e ainda não ter execução comprovada. Confira o resultado, o alcance e a evidência de execução. Consultar resultados anteriores durante o review não significa executar os testes novamente.

4. Como escolho quais lacunas de testes investigar?
Compare os comportamentos exigidos com o que os testes existentes realmente verificam. Examine caminho feliz, limites e erros relevantes. Leia cada cenário proposto e confira se ele corresponde aos critérios de aceite e ao risco da demanda, em vez de seguir automaticamente a prioridade da IA.

5. A análise de lacunas saiu só no chat. O que faço?
Revise a análise e preserve os cenários relevantes, as dúvidas e as decisões no documento de revisão. Na execução demonstrada, essa saída ficou no chat porque não havia sido definido um arquivo de destino. Informar a saída esperada no prompt ajuda a organizar os artefatos.

6. Posso iniciar a navegação assim que a IA sugerir cenários?
Primeiro confira o diagnóstico do ambiente e o plano. Verifique se a aplicação local, os servidores e o navegador estão prontos, além dos dados, condições, riscos e passos dos cenários. A execução demonstrada começa após a aprovação do plano, sem instalação de ferramentas adicionais.

7. O que devo guardar como evidência da navegação?
Guarde o relatório HTML, o documento Markdown e as capturas reais produzidas na execução. Eles devem permitir relacionar cada cenário ao resultado observado. Registre falhas, bloqueios e verificações não executadas com clareza, sem apresentar um cenário apenas planejado como executado com sucesso.

8. Preciso implementar novos testes automatizados nesta atividade?
A prática desta aula pede revisão, análise de lacunas e testes de navegação com evidências. A gravação não demonstra a implementação de novos testes automatizados. O PDF de apoio amplia o assunto com confirmação, correções e implementação de testes após revisão dos cenários; esse complemento não cria uma exigência adicional para esta entrega.

9. Quais arquivos compõem a entrega?
Inclua 09-review-e-testes.md, com achados, análise das lacunas e decisões, além do relatório HTML, do registro Markdown e das capturas geradas nos testes de navegação. Use os nomes efetivamente produzidos para esses relatórios. Se uma verificação ficar bloqueada ou não for executada, registre o motivo e a pendência; não invente resultados nem capturas. Envie tudo em um único ZIP ou RAR e finalize o envio.

## 1. Resumo Executivo e Contadores

| Métrica | Quantidade | Observação |
|---|---:|---|
| **Total planejado (aprovado)** | **10** | `CEN-01` a `CEN-10` |
| **Executado** | **10** | 100% dos cenários aprovados executados na interface web |
| **Passou** | **10** | Resultado esperado observado em tempo real com evidência |
| **Falhou** | **0** | Nenhum defeito funcional encontrado nos cenários executados |
| **Bloqueado** | **0** | Houve bloqueio inicial transitório de conexão ao Chrome DevTools, resolvido pelo usuário antes do `CEN-01` |
| **Não executado** | **0** | Dos 10 cenários aprovados (itens fora da UI padrão listados na §5) |
| **Evidências visuais capturadas** | **18 PNG** | Screenshots reais em [`imagens/`](./imagens/) |

### Ambiente e Ferramenta
- **Ferramenta utilizada:** Antigravity executando localmente no computador Windows do usuário, com subagente de navegador integrado conectado ao **Google Chrome local visível** via Chrome DevTools (`127.0.0.1:9222`).
- **Backend:** ASP.NET Core (`.NET SDK 10.0.404`) em `http://localhost:5080` conectado ao SQLite local (`backend/src/CardPlay.Api/cardplay.db`), iniciado com `dotnet run --no-restore --project backend/src/CardPlay.Api --urls http://localhost:5080`.
- **Frontend Web:** Expo Web (`Node.js v24.18.0`, `react-native-web`) em `http://localhost:8081/`, iniciado com `npm --prefix mobile run web` (sem `npx` e sem downloads).
- **Viewports testados:**
  - Desktop padrão: `1280×800` *(DOM reportou `innerWidth: 1422`, `innerHeight: 889`, `devicePixelRatio: 0.9`, `outerWidth: 1538`, `outerHeight: 818`)*
  - Mobile estreito: `390×844`
  - Mobile muito estreito/baixo (`REV-10`): `360×640`
- **Dados fictícios criados (autorizados):** Cartão `CP-BPMESK` (`id: d665f03f-b382-47a6-81f3-57304bf5c46b`, titular `Ana Teste CP001`), 2 recargas (`R$ 20,00` e `R$ 7,25`) e 2 compras (`Café especial` `R$ 8,50` e `Lanche da tarde` `R$ 18,75`), encerrando com saldo `R$ 0,00` e 4 movimentações persistidas.

---

## 2. Hipóteses de Revisão (`09-review-e-testes.md`) Verificadas em Runtime

| ID | Hipótese | Resultado nesta rodada | Evidência observada |
|---|---|---|---|
| **REV-07** | Possível `PendingModelChangesWarning` no EF Core 10 ao aplicar `Database.Migrate()` | **Descartada** | A API aplicou `20261129002143_AdicionarCamposCompraMovimentacao` sobre `cardplay.db` sem erro ou warning bloqueante e subiu normalmente em `http://localhost:5080`. |
| **REV-08** | Serialização JSON de `dataHora` em UTC com sufixo `Z` e conversão para fuso local | **Comprovada OK** | `GET /api/cartoes/{id}/movimentacoes` retornou `dataHora` com sufixo `Z` (`"2026-12-04T02:23:21.336439Z"` e `"2026-12-04T02:20:19.4710815Z"`), exibido corretamente em BRT (`03/12/2026, 23:23` e `23:20`). |
| **REV-10** | Possível corte/overflow no `ModalConfirmacaoCompra` em tela muito estreita (`360×640`) e clique no fundo escuro | **Sem corte visual; backdrop não fecha** | Em `360×640`, todos os textos e botões (`Cancelar` / `Confirmar compra`) ficaram totalmente visíveis e clicáveis. Confirmou-se que clicar no fundo escuro não dispensa o modal (fechamento via `Cancelar`). |

---

## 3. Índice de Cenários Executados

| ID | Prioridade | Cenário | Critérios / Riscos | Status | Evidências |
|---|---|---|---|---|---|
| [CEN-01](#cen-01) | P0 | Estado sem cartão ativo e barra inferior | `CAC-07` (`P9`), `D-02`, `PRE-12` | **PASSOU** | 2 screenshots |
| [CEN-02](#cen-02) | P0 | Criação de cartão fictício e recarga inicial | `PRE-01`–`PRE-05`, base `CAC-01` | **PASSOU** | 3 screenshots |
| [CEN-03](#cen-03) | P0 | Modal de pré-confirmação e cancelamento sem débito | `CAC-03`, `CAC-10` | **PASSOU** | 1 screenshot |
| [CEN-04](#cen-04) | P0 | Compra concluída com saldo suficiente (`R$ 20,00 → R$ 11,50`) | `CAC-01`, `CAC-02`, `CAC-04`, `CAC-10`, `CAC-11`, `REV-08` | **PASSOU** | 3 screenshots |
| [CEN-05](#cen-05) | P0 | Erro de saldo insuficiente (`R$ 32,90` com saldo `R$ 11,50`) | `CAC-06`, `CAC-10`, `CAC-11` | **PASSOU** | 1 screenshot |
| [CEN-06](#cen-06) | P0 | Limite: saldo exatamente igual ao preço (`R$ 18,75 → R$ 0,00`) | `CAC-05`, `CAC-02`, `CAC-10`, `CAC-11` | **PASSOU** | 2 screenshots |
| [CEN-07](#cen-07) | P1 | Limite pós-zero: compra com saldo `R$ 0,00` (nunca negativo) | `CAC-06`, `CAC-11` | **PASSOU** | 1 screenshot |
| [CEN-08](#cen-08) | P1 | Reload (`F5`), persistência e navegação entre abas / voltar-avançar | `CAC-10`, `PRE-01` | **PASSOU** | 1 screenshot |
| [CEN-09](#cen-09) | P1 | Responsividade (`1280×800`, `390×844`, `360×640`), barra inferior e modal | `PRE-11`, `PRE-12`, `REV-10` | **PASSOU** | 3 screenshots |
| [CEN-10](#cen-10) | P2 | Regressão: recarga inválida (`valor = 0`) | `AGENTS.md`, `PRE-02` | **PASSOU** | 1 screenshot |

---

## 4. Detalhamento por Cenário (Esperado × Observado)

### CEN-01
- **Título:** Estado sem cartão ativo e barra inferior  
- **Prioridade:** P0 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `CAC-07` (`P9`), `D-02`, `PRE-12` ([03-criterios-de-aceite.md](../../../03-criterios-de-aceite.md), [docs/ui.md](../../../../../ui.md))
- **Esperado:** Barra inferior com as 4 abas (ícone + rótulo completos); na aba Catálogo sem cartão salvo, aviso em azul solicitando criar cartão, 6 produtos exibidos e botões **Usar cartão** desabilitados sem abrir modal.
- **Observado:** `localStorage` vazio no carregamento inicial. Barra inferior exibiu `Cartão`, `Recarga`, `Histórico` e `Catálogo` completos e sem corte. Na aba Catálogo, exibiu *"Solicite um cartão na aba Cartão para comprar produtos do catálogo."*, listou os 6 produtos (`Adesivo CardPlay R$ 4,00`, `Café especial R$ 8,50`, `Camiseta lúdica R$ 59,90`, `Fone compacto R$ 79,00`, `Lanche da tarde R$ 18,75`, `Livro ilustrado R$ 32,90`) com todos os botões **Usar cartão** desabilitados; clique no primeiro produto não abriu modal.
- **Rede / Console:** `GET http://localhost:5080/api/produtos` → `200 OK`. `0` erros de console (apenas avisos de depreciação padrão do React Native Web).
- **Evidências:**
  - [Tela inicial (aba Cartão, sem cartão)](./imagens/cen01-01-cartao-sem-cartao.png)
  - [Aba Catálogo sem cartão (aviso + botões desabilitados)](./imagens/cen01-02-catalogo-sem-cartao.png)

---

### CEN-02
- **Título:** Criação de cartão fictício (`Ana Teste CP001`) e recarga inicial (`R$ 20,00`)  
- **Prioridade:** P0 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** Regressão `PRE-01`–`PRE-05`, preparação para `CAC-01`
- **Esperado:** Criar cartão com saldo `R$ 0,00` e código `CP-XXXXXX`; recarregar `R$ 20,00` com mensagem de sucesso e saldo atualizado; Histórico exibindo 1 registro `+ R$ 20,00` em laranja.
- **Observado:** Cartão criado com código `CP-BPMESK` (`id: d665f03f-b382-47a6-81f3-57304bf5c46b`) e saldo `R$ 0,00`. Recarga `20` / `Recarga teste CP001` exibiu *"Recarga registrada com sucesso."* e `Saldo atual: R$ 20,00`. Aba Histórico (`Movimentações`) exibiu `Recarga teste CP001`, `+ R$ 20,00` em laranja e `03/12/2026, 23:20`.
- **Rede / Console:** `POST /api/cartoes` → `201 Created`; `POST /api/cartoes/{id}/recargas` → `200 OK`; `GET /api/cartoes/{id}/movimentacoes` → `200 OK`. `0` erros de console.
- **Evidências:**
  - [Cartão virtual CP-BPMESK criado com saldo R$ 0,00](./imagens/cen02-01-cartao-criado.png)
  - [Aba Recarga concluída com saldo R$ 20,00](./imagens/cen02-02-recarga-20.png)
  - [Histórico com 1 registro de recarga (+ R$ 20,00)](./imagens/cen02-03-historico-recarga.png)

---

### CEN-03
- **Título:** Modal de pré-confirmação e cancelamento sem débito (`Café especial`, `R$ 8,50`)  
- **Prioridade:** P0 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `CAC-03`, `CAC-10`
- **Esperado:** Modal exibe produto, descrição, `1 unidade`, `Valor a debitar: R$ 8,50`, `Saldo atual: R$ 20,00` e botões **Cancelar** / **Confirmar compra**. Ao cancelar, fecha sem debitar nem criar movimentação.
- **Observado:** Todos os campos conferidos no modal **Confirmar compra** (`Café especial`, `1 unidade`, `R$ 8,50` em laranja, `Saldo atual: R$ 20,00`). Ao clicar em **Cancelar**, o modal fechou, nenhum banner apareceu, `Saldo disponível: R$ 20,00` permaneceu inalterado e o Histórico manteve 1 registro.
- **Rede / Console:** Nenhuma requisição `POST /compras` disparada. `0` erros de console.
- **Evidências:**
  - [Modal Confirmar compra aberto para Café especial (R$ 8,50)](./imagens/cen03-01-modal-confirmar-cafe.png)

---

### CEN-04
- **Título:** Compra concluída com saldo suficiente (`Café especial`, `R$ 20,00 → R$ 11,50`)  
- **Prioridade:** P0 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `CAC-01`, `CAC-02`, `CAC-04`, `CAC-10`, `CAC-11`, `REV-08`
- **Esperado:** Compra concluída, modal fechado, banner de sucesso, saldo atualizado para `R$ 11,50` no Catálogo e na aba Cartão, e Histórico exibindo 2 registros com a compra no topo (`1 un.`, `- R$ 8,50` em azul, data/hora local) e recarga abaixo (`+ R$ 20,00` em laranja).
- **Observado:** Modal fechou após confirmação; banner *"Compra realizada com sucesso."* exibido; saldo atualizado imediatamente para `R$ 11,50` no Catálogo e no Cartão Virtual. Histórico exibiu 2 registros: `Café especial` (`Compra · 1 un.`, `- R$ 8,50` em azul, `03/12/2026, 23:23`) acima de `Recarga teste CP001` (`+ R$ 20,00` em laranja, `03/12/2026, 23:20`).
- **Rede / Console:**
  - `POST /api/cartoes/{id}/compras` → `200 OK` (request `{"produtoId":"6f1c2a7e-0c4a-4b1d-9e2f-1a2b3c4d5e6f"}`, response `saldo: 11.5`).
  - `GET /api/cartoes/{id}/movimentacoes` → `200 OK`, contendo `tipo: "Compra"`, `nomeProduto: "Café especial"`, `quantidade: 1`, `dataHora: "2026-12-04T02:23:21.336439Z"` (sufixo `Z` confirmado — `REV-08` validado).
  - `0` erros de console.
- **Evidências:**
  - [Catálogo pós-compra com banner de sucesso e saldo R$ 11,50](./imagens/cen04-01-catalogo-pos-compra.png)
  - [Aba Cartão com saldo atualizado para R$ 11,50](./imagens/cen04-02-cartao-saldo-11-50.png)
  - [Histórico exibindo Compra (- R$ 8,50 azul) e Recarga (+ R$ 20,00 laranja)](./imagens/cen04-03-historico-compra-recarga.png)

---

### CEN-05
- **Título:** Erro de saldo insuficiente (`Livro ilustrado`, `R$ 32,90` com saldo `R$ 11,50`)  
- **Prioridade:** P0 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `CAC-06`, `CAC-10`, `CAC-11`
- **Esperado:** Compra rejeitada com mensagem clara de saldo insuficiente em vermelho (`coral`) no modal; saldo permanece `R$ 11,50` e Histórico permanece com 2 registros.
- **Observado:** Modal permaneceu aberto exibindo em vermelho (`coral`): *"Saldo insuficiente para concluir a compra."*. Após cancelar, saldo seguiu `R$ 11,50` e Histórico continuou com exatamente 2 registros.
- **Rede / Console:** `POST /api/cartoes/{id}/compras` → `400 Bad Request` com `ProblemDetails`: `{"type":"SaldoInsuficienteException","title":"Requisição inválida","status":400,"detail":"Saldo insuficiente para concluir a compra."}`. Apenas log HTTP 400 esperado no console, sem exceção JS não tratada.
- **Evidências:**
  - [Modal exibindo erro de saldo insuficiente para Livro ilustrado](./imagens/cen05-01-modal-erro-saldo-insuficiente.png)

---

### CEN-06
- **Título:** Limite — Saldo exatamente igual ao preço (`Lanche da tarde`, `R$ 18,75 → R$ 0,00`)  
- **Prioridade:** P0 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `CAC-05`, `CAC-02`, `CAC-10`, `CAC-11`
- **Esperado:** Após recarga de `R$ 7,25` (`saldo = R$ 18,75`), compra de `Lanche da tarde` (`R$ 18,75`) concluída com saldo final `R$ 0,00` e total de 4 registros no Histórico.
- **Observado:** Recarga `7,25` (`Ajuste saldo exato`) atualizou saldo para `R$ 18,75`. Confirmação da compra de `Lanche da tarde` fechou modal, exibiu *"Compra realizada com sucesso."*, atualizou saldo para `R$ 0,00` no Catálogo e no Cartão Virtual, e o Histórico exibiu 4 registros ordenados (`Lanche da tarde - R$ 18,75`, `Ajuste saldo exato + R$ 7,25`, `Café especial - R$ 8,50`, `Recarga teste CP001 + R$ 20,00`).
- **Rede / Console:** `POST /recargas` (`7.25`) → `200 OK` (`saldo: 18.75`); `POST /compras` → `200 OK` (`saldo: 0.00`). `0` erros novos de console.
- **Evidências:**
  - [Catálogo pós-compra com saldo zerado](./imagens/cen06-01-catalogo-pos-compra-zero.png)
  - [Histórico com os 4 registros (2 compras e 2 recargas)](./imagens/cen06-02-historico-4-registros.png)

---

### CEN-07
- **Título:** Limite pós-zero — Compra com saldo `R$ 0,00` (`Adesivo CardPlay`, `R$ 4,00`)  
- **Prioridade:** P1 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `CAC-06`, `CAC-11` (saldo nunca negativo)
- **Esperado:** Compra rejeitada com saldo insuficiente; saldo permanece `R$ 0,00` (nunca negativo); Histórico segue com 4 registros.
- **Observado:** Modal permaneceu aberto exibindo *"Saldo insuficiente para concluir a compra."* em vermelho (`coral`). Após cancelar, saldo permaneceu `R$ 0,00` e o Histórico continuou com 4 registros.
- **Rede / Console:** `POST /api/cartoes/{id}/compras` → `400 Bad Request` (`SaldoInsuficienteException`). Apenas log HTTP 400 esperado no console.
- **Evidências:**
  - [Modal com erro de saldo insuficiente em R$ 0,00 (Adesivo CardPlay)](./imagens/cen07-01-modal-erro-saldo-zero.png)

---

### CEN-08
- **Título:** Reload da página (`F5`), persistência e navegação entre abas  
- **Prioridade:** P1 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `CAC-10`, `PRE-01`
- **Esperado:** Após recarregar a página, o cartão salvo é restaurado automaticamente com saldo `R$ 0,00` e as 4 movimentações íntegras nas abas.
- **Observado:** Após reload (`F5`), o app restaurou automaticamente `Ana Teste CP001` (`CP-BPMESK`) com saldo `R$ 0,00` na aba Cartão, Recarga (`R$ 0,00`), Histórico (4 registros preservados na mesma ordem) e Catálogo (`R$ 0,00`, 6 produtos). A URL permanece fixa em `http://localhost:8081/` entre abas (React Navigation Bottom Tabs sem web linking); `Voltar` sai para `about:blank` e `Avançar` retorna ao app com o cartão restaurado.
- **Rede / Console:** No reload: `GET /api/cartoes/{id}` → `200 OK` e `GET /api/cartoes/{id}/movimentacoes` → `200 OK`. `0` erros de console.
- **Evidências:**
  - [Aba Cartão restaurada automaticamente após reload (F5)](./imagens/cen08-01-cartao-apos-reload.png)

---

### CEN-09
- **Título:** Responsividade (`1280×800`, `390×844`, `360×640`), barra inferior e ergonomia do modal  
- **Prioridade:** P1 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewports:** `1280×800`, `390×844`, `360×640`
- **Critérios / Riscos:** `PRE-11`, `PRE-12`, `REV-10`, [docs/ui.md](../../../../../ui.md)
- **Esperado:** `>= 720px` exibe 2 colunas; `< 720px` exibe 1 coluna; barra inferior completa sem corte; modal legível em tela estreita (`360×640`).
- **Observado:**
  - `1280×800`: grade de 2 colunas no Catálogo, barra inferior completa.
  - `390×844`: transição automática para 1 coluna (lista), barra inferior com os 4 ícones e rótulos completos sem corte.
  - `360×640`: `ModalConfirmacaoCompra` (`Camiseta lúdica`, `R$ 59,90`) exibiu todos os textos e botões (`Cancelar` / `Confirmar compra`) totalmente visíveis e clicáveis sem corte nem overflow. Confirmou-se que clicar no fundo escuro não fecha o modal (fecha normalmente via `Cancelar`).
- **Rede / Console:** `0` erros de console.
- **Evidências:**
  - [Catálogo 2 colunas em 1280×800](./imagens/cen09-01-catalogo-2-colunas-1280x800.png)
  - [Catálogo 1 coluna em 390×844 com barra inferior completa](./imagens/cen09-02-catalogo-1-coluna-390x844.png)
  - [ModalConfirmacaoCompra em 360×640 sem corte visual](./imagens/cen09-03-modal-estreito-360x640.png)

---

### CEN-10
- **Título:** Regressão — Recarga inválida (`valor = 0`)  
- **Prioridade:** P2 | **Status:** **PASSOU** | **URL:** `http://localhost:8081/` | **Viewport:** `1280×800`
- **Critérios / Riscos:** `AGENTS.md`, `PRE-02`
- **Esperado:** Recarga rejeitada com erro exibido na tela; saldo permanece `R$ 0,00`; nenhuma movimentação criada.
- **Observado:** Exibiu `"A recarga deve ter valor maior que zero."` na aba Recarga; saldo seguiu `R$ 0,00` e Histórico manteve exatamente 4 registros.
- **Rede / Console:** `POST /api/cartoes/{id}/recargas` (`{"valor":0,"descricao":"Recarga"}`) → `400 Bad Request` (`RecargaInvalidaException`). Apenas log HTTP 400 esperado no console.
- **Evidências:**
  - [Aba Recarga com erro para valor 0](./imagens/cen10-01-recarga-invalida-zero.png)

---

## 5. Falhas, Bloqueios e Limites de Cobertura

- **Defeitos de produto encontrados nesta rodada:** **0**.
- **Problema de ambiente resolvido durante a rodada:** na primeira tentativa do `CEN-01`, o Chrome DevTools MCP não encontrou `DevToolsActivePort` porque o Google Chrome ainda não estava com *remote debugging* habilitado; após o usuário habilitar em `chrome://inspect/#remote-debugging` e aceitar o diálogo de permissão, todos os 10 cenários foram executados normalmente.
- **O que esta rodada NÃO cobre (não presumir cobertura completa):**
  1. **Compatibilidade Android/iOS nativo:** validado exclusivamente no Expo Web (`react-native-web`) em desktop/viewport simulado no Chrome Windows; não comprova comportamento nativo em Android/iOS (SafeArea física, teclado nativo, Expo Go).
  2. **Produto indisponível (`CAC-08` / `REV-12`):** os 6 produtos do seed são `Disponivel = true`; não foi alterado o banco SQLite.
  3. **Cartão inexistente via API (`CAC-07`), Produto inexistente via API (`CAC-08`) e Falha de persistência/rollback SQLite (`CAC-09`):** não disparáveis pela interface gráfica padrão sem chamadas diretas à API ou manipulação de banco.
  4. **Concorrência simultânea (`CAC-11` / `P7` / `REV-02`), janela sub-frame de duplo toque (`REV-03`) e falha isolada de `GET /movimentacoes` (`REV-04`):** fora do escopo da navegação manual simples.
  5. **Build, testes automatizados e checagem estática (`REV-01`):** esta rodada cobriu exclusivamente a validação por navegação web; ainda permanecem pendentes de registro formal `dotnet build backend/CardPlay.sln`, `dotnet test backend/CardPlay.sln` e `cd mobile && npx tsc --noEmit`.

---

## 6. Próximos Passos Recomendados

1. Executar e registrar as saídas de `dotnet build backend/CardPlay.sln`, `dotnet test backend/CardPlay.sln` e `cd mobile && npx tsc --noEmit` para fechar `REV-01` e cobrir `CAC-07`, `CAC-08`, `CAC-09` e regressões de domínio/persistência.
2. Decidir formalmente os itens de governança e escopo em [09-review-e-testes.md](../../../09-review-e-testes.md) §4 (`D-00`/`P0`, `REV-02`, `REV-03`, `REV-04`, `REV-05`, `REV-06`).
3. Caso a entrega exija validação mobile nativa, complementar com execução em dispositivo Android/iOS ou emulador.
