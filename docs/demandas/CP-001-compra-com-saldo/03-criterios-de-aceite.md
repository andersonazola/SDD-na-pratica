# CP-001 · Critérios de aceite: compra de produto com saldo

**Status do documento:** rascunho para revisão de negócio. Os critérios derivam só das regras `[Confirmado]` de `02-historia-rica.md` (aqui, **02**). Hipóteses (H1–H3) e perguntas (P0–P10) não viram critério. Nenhuma foi respondida.

**Como ler**
- **Origem** aponta a regra (RN01–RN04) e a seção do 02. CA01–CA05 são os critérios do PDF, citados como o 02 os cita (§7).
- **Observável** é o que se confere no saldo, no histórico ou na resposta ao cliente.
- **Completude:** *completo* = verificável com o que está confirmado. *Parcial* = parte do resultado depende de uma pergunta aberta (indicada).
- Este arquivo não traz código, testes automatizados nem valores além dos confirmados.

---

## 1. Fluxo principal

### CAC-01 · Compra concluída com saldo suficiente — **completo**

| Item | Descrição |
|---|---|
| **Dado** | Cartão existente com saldo R$ 50,00 e produto existente no catálogo com preço R$ 20,00. |
| **Quando** | O cliente identifica o cartão, seleciona o produto, vê o produto e o valor a debitar e confirma a compra. |
| **Então** | A compra é concluída. O saldo do cartão passa a R$ 30,00. O histórico recebe **um único** registro correspondente à compra. |
| **Observável** | Saldo antes (R$ 50,00) e depois (R$ 30,00). Contagem de registros novos no histórico = 1. |
| **Origem** | CA01 (02 §7, exemplo numérico); RN03, RN04 (02 §5, §6 passo 3). |

### CAC-02 · Conteúdo do registro da compra — **parcial**

| Item | Descrição |
|---|---|
| **Dado** | Uma compra concluída (como em CAC-01). |
| **Quando** | O registro dessa compra é consultado no histórico. |
| **Então** | O registro contém: produto comprado, quantidade, valor e data e hora. |
| **Observável** | Os quatro campos estão presentes e correspondem à compra: produto escolhido, valor igual ao debitado, data e hora preenchidas. |
| **Origem** | RN04 (02 §5). |
| **Limites** | Formato e fuso da data e hora: P6. A quantidade esperada é 1 por RN01 (ver CAC-04). Se o registro aparece na mesma lista das recargas: P10 (não é exigido aqui). |

### CAC-03 · Produto e valor visíveis antes da confirmação — **parcial**

| Item | Descrição |
|---|---|
| **Dado** | Cliente com cartão identificado e produto selecionado. |
| **Quando** | O cliente chega ao momento de confirmar a compra. |
| **Então** | O produto e o valor a debitar já foram apresentados a ele antes da confirmação. |
| **Observável** | Produto e valor aparecem ao cliente antes de a confirmação ser solicitada. |
| **Origem** | RN02 (02 §5, §6 passos 1–2). |
| **Limites** | O 02 não descreve telas nem a ordem exata dos passos (02 §6). Qual valor vale se o preço mudar entre exibição e confirmação: P2. |

### CAC-04 · Uma unidade de um único produto pelo preço cadastrado — **parcial**

| Item | Descrição |
|---|---|
| **Dado** | Produto do catálogo com preço cadastrado conhecido e saldo suficiente. |
| **Quando** | A compra é concluída. |
| **Então** | O registro tem quantidade 1 e um único produto. O valor debitado é o preço cadastrado do produto. |
| **Observável** | Quantidade do registro = 1. Variação do saldo = preço cadastrado. |
| **Origem** | RN01 (02 §5). |
| **Limites** | Preço alterado entre exibição e confirmação: P2. O que torna o produto comprável (preço zero, sem preço, estoque): P4. |

---

## 2. Limites e erros

Nos critérios CAC-05 a CAC-09, vale a regra do 02 §7: **nenhum valor é debitado e nenhuma compra concluída é registrada**.

### CAC-05 · Saldo exatamente igual ao preço — **completo**

| Item | Descrição |
|---|---|
| **Dado** | Cartão e produto existentes, com saldo igual ao preço do produto. |
| **Quando** | O cliente confirma a compra. |
| **Então** | A compra é concluída e o saldo final é zero. |
| **Observável** | Saldo depois = R$ 0,00. Um registro novo no histórico. |
| **Origem** | CA02; RN03 (02 §7). |

### CAC-06 · Saldo menor que o preço — **parcial**

| Item | Descrição |
|---|---|
| **Dado** | Cartão e produto existentes, com saldo menor que o preço do produto. |
| **Quando** | O cliente confirma a compra. |
| **Então** | A compra não é concluída. O sistema informa saldo insuficiente. O saldo permanece igual ao anterior e não surge registro de compra no histórico. |
| **Observável** | Saldo depois = saldo antes. Nenhum registro novo. Há uma resposta ao cliente indicando saldo insuficiente. |
| **Origem** | CA03; RN03 (02 §5, §7). |
| **Limites** | O texto e o conteúdo da mensagem não estão definidos: P5. Só é possível verificar que há informação de saldo insuficiente, não o que ela diz. |

### CAC-07 · Cartão inexistente — **parcial**

| Item | Descrição |
|---|---|
| **Dado** | Um cartão que não existe, e um produto existente. |
| **Quando** | Tenta-se concluir a compra com esse cartão. |
| **Então** | A compra não é concluída. O sistema informa dado inválido. Nenhum valor é debitado e nenhum registro de compra é criado. |
| **Observável** | Resposta indicando dado inválido. Nenhum registro novo. Nenhum saldo de outro cartão alterado. |
| **Origem** | CA04; RN03 (02 §7). |
| **Limites** | Como o cartão é identificado, e portanto o que é "inexistente": P1. Conteúdo da mensagem: P5. Cliente sem cartão ou sem identificação: P9. |

### CAC-08 · Produto inexistente — **parcial**

| Item | Descrição |
|---|---|
| **Dado** | Cartão existente com saldo, e um produto que não existe no catálogo. |
| **Quando** | Tenta-se concluir a compra com esse produto. |
| **Então** | A compra não é concluída. O sistema informa dado inválido. O saldo permanece igual e nenhum registro de compra é criado. |
| **Observável** | Resposta indicando dado inválido. Saldo depois = saldo antes. Nenhum registro novo. |
| **Origem** | CA04; RN03 (02 §7). |
| **Limites** | Conteúdo da mensagem: P5. Produto existente, mas sem condição de compra (preço zero, indisponível): P4, fora deste critério. |

### CAC-09 · Falha ao efetivar débito ou registro — **parcial**

| Item | Descrição |
|---|---|
| **Dado** | Cartão e produto existentes, com saldo suficiente, e uma falha ao efetivar o débito ou o registro. |
| **Quando** | O cliente confirma a compra e a falha ocorre. |
| **Então** | O sistema informa que a compra não foi concluída. O saldo anterior é mantido. Não existe registro de compra concluída. |
| **Observável** | Resposta indicando que a compra não foi concluída. Saldo depois = saldo antes. Nenhum registro novo de compra. |
| **Origem** | CA05; RN04 (02 §5, §7). |
| **Limites** | O 02 não diz qual falha ocorre nem como provocá-la. O conteúdo da mensagem não está definido: P5. |

---

## 3. Invariantes

Valem para qualquer desfecho acima, e se conferem comparando saldo e histórico antes e depois.

### CAC-10 · Débito e registro andam juntos — **completo**

| Item | Descrição |
|---|---|
| **Então** | Nunca há débito sem registro de compra, nem compra concluída sem débito. Em toda compra concluída, a variação do saldo é igual ao valor registrado. Em toda compra não concluída, nem saldo nem histórico mudam. |
| **Observável** | Para cada tentativa: (queda do saldo) = (valor do registro novo), com ambos zerados quando não houver compra. |
| **Origem** | RN04 (02 §5). |

### CAC-11 · Saldo nunca fica negativo — **parcial**

| Item | Descrição |
|---|---|
| **Então** | Depois de qualquer tentativa de compra, o saldo do cartão é maior ou igual a zero. |
| **Observável** | Saldo depois ≥ R$ 0,00 em todos os cenários CAC-01 a CAC-09. |
| **Origem** | RN03 (02 §5). |
| **Limites** | Compras simultâneas sobre o mesmo saldo: P7. Este critério só cobre tentativas isoladas. |

---

## 4. Rastreabilidade

| Regra / critério do 02 | Critérios de aceite |
|---|---|
| RN01 | CAC-04 |
| RN02 | CAC-01, CAC-03 |
| RN03 | CAC-01, CAC-05 a CAC-08, CAC-11 |
| RN04 | CAC-01, CAC-02, CAC-09, CAC-10 |
| CA01 | CAC-01 |
| CA02 | CAC-05 |
| CA03 | CAC-06 |
| CA04 | CAC-07, CAC-08 |
| CA05 | CAC-09 |

O "Fora do escopo" do 02 §4 (carrinho, múltiplas unidades, cancelamento, estorno) não gera critério.

---

## 5. Dúvidas que impedem critérios completos

Dependem de decisão do responsável pelo negócio, que o 02 não nomeia (P0). **Nenhuma está respondida e nenhum critério acima assume resposta a elas.**

| ID | Dúvida (do 02 §8) | Critérios afetados | O que falta para fechar o critério |
|---|---|---|---|
| P0 | Quem é o responsável pelo negócio que aprova a história e estes critérios? | Todos | Nome do decisor. Sem ele, nenhuma decisão abaixo se fecha. |
| P1 | Como o cliente identifica o cartão? | CAC-07 | Definição do que é "cartão inexistente" e do início do fluxo. |
| P2 | Se o preço mudar entre a exibição e a confirmação, qual valor vale? | CAC-03, CAC-04 | Regra de qual valor é debitado quando há divergência. |
| P3 | Confirmações repetidas (duplo toque, reenvio) geram uma ou duas compras? | CAC-01, CAC-10 | Resultado esperado. Sem ele não há critério para repetição. |
| P4 | O que torna um produto comprável (preço zero, sem preço, indisponível, estoque)? | CAC-04, CAC-08 | Definição de "compra válida" além de "produto existente". |
| P5 | O que as mensagens de saldo insuficiente, dado inválido e falha devem informar? | CAC-06 a CAC-09 | Conteúdo esperado. Hoje só se verifica que há uma informação do tipo certo. |
| P6 | Formato e fuso da data e hora do registro. | CAC-02 | Formato e fuso. Hoje só se verifica que a data e hora existem. |
| P7 | Duas compras simultâneas sobre o mesmo saldo respeitam saldo não negativo? | CAC-11 | Resultado esperado em concorrência. Não há critério para esse caso. |
| P8 | O histórico de compras basta para "acompanhar o valor gasto"? | Nenhum (o objetivo da história sem regra correspondente) | Regra ou decisão. Hoje nenhum critério verifica o acompanhamento do gasto, além do registro por compra. |
| P9 | O que ocorre quando o cliente não tem cartão ou não está identificado? | CAC-07 | Resultado esperado. |
| P10 | O "histórico" do PDF é a mesma lista de movimentações onde o cliente vê as recargas? | CAC-01, CAC-02 | Onde exatamente se confere o registro. Os critérios dizem apenas "histórico". |

**Ausências de decisão sem pergunta no 02** (para revisão humana, não tratadas como regra):
- Resultado quando o cliente **não confirma** a compra (por exemplo, desiste). O 02 só diz que ele "deve confirmar" (RN02). CAC-01 descreve o caso com confirmação, e nenhum critério afirma o que ocorre sem ela.
- O que o cliente vê **depois da conclusão** da compra. O 02 §6 diz que não foi definido.

---

## 6. O que não foi verificado

- Só o 02 foi lido. O 01 e o PDF não foram abertos, porque o 02 já traz as regras e a rastreabilidade necessárias. As regras foram tomadas como o 02 as apresenta.
- Código, telas, catálogo, histórico e comportamento atual do produto não foram consultados. Os critérios descrevem o resultado esperado e não afirmam que ele já ocorre.
- Os critérios de erro dependem de como se provoca cada situação (por exemplo, a falha de CAC-09). Isso não foi definido.
