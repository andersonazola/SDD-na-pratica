# CP-001 · Entendimento da demanda: compra de produto com saldo

**Fonte única:** `CardPlay_Historia_de_Usuario_Visual.pdf` (1 página, rotulada "Proposta para refinamento"). As referências abaixo (RN01–RN04, CA01–CA05) são os identificadores do próprio PDF.

> Este documento não aprova nada. Fato é o que está no PDF. Hipótese é interpretação ainda sem confirmação. Pergunta é lacuna que precisa de resposta. Decisão necessária é o que cabe ao responsável pelo negócio, que **o PDF não nomeia**.

## 1. Problema, usuário e valor

O CardPlay permite recarregar o cartão, consultar saldo e histórico e ver o catálogo (PDF, "Contexto e objetivo"). O cliente não consegue gastar os créditos que recarregou. A história propõe a compra de um produto do catálogo com o saldo do cartão, mantendo saldo e registro da operação consistentes.

O usuário é o **cliente do CardPlay**. O resultado que ele busca é "utilizar meus créditos e acompanhar o valor gasto" (PDF, "História de usuário"). O valor para o negócio é fechar o ciclo recarga → compra. O PDF não traz meta nem indicador de sucesso.

## 2. Fluxo e regras

Fluxo (RN02): o cliente identifica o cartão, seleciona o produto, vê o produto e o valor a debitar e confirma. Se as condições forem válidas, o valor é debitado e a compra fica registrada no histórico. Em qualquer falha ou condição inválida, nada muda: sem débito e sem compra concluída. Os pontos de maior risco são o saldo nunca negativo (RN03) e o débito e registro sempre juntos (RN04, CA05). Também pesam a confirmação com valor visível (RN02) e o registro único por compra (CA01).

### Fatos confirmados

| Ref. | Fato |
|---|---|
| RN01 | Cada compra tem 1 unidade de 1 único produto, pelo preço cadastrado no catálogo. |
| RN02 | O cliente identifica o cartão, seleciona o produto e confirma depois de ver o produto e o valor a debitar. |
| RN03 | A compra exige cartão e produto existentes e saldo maior ou igual ao valor. O saldo não pode ficar negativo. |
| RN04 | Débito e registro no histórico acontecem juntos. O registro contém produto, quantidade, valor, data e hora. Uma falha não pode deixar débito sem compra nem compra concluída sem débito. |
| CA01 | Saldo R$ 50,00 e produto R$ 20,00 → compra concluída, saldo R$ 30,00 e um único registro no histórico. |
| CA02 | Saldo igual ao preço → compra concluída e saldo final zero. |
| CA03 | Saldo menor que o preço → informa saldo insuficiente, sem debitar nem registrar compra concluída. |
| CA04 | Cartão ou produto inexistente → informa dado inválido, sem debitar nem registrar compra concluída. |
| CA05 | Falha ao efetivar débito ou registro → informa que a compra não foi concluída, mantém o saldo anterior e não registra compra concluída. |
| Escopo | Fora desta história: carrinho, múltiplas unidades, cancelamento e estorno. |

## 3. Hipóteses (não confirmadas)

- **H1:** a compra aparece no mesmo histórico em que o cliente já vê as recargas. O PDF diz apenas "registro no histórico" (RN04).
- **H2:** "acompanhar o valor gasto" se resolve só com o histórico de compras, sem total acumulado. O PDF não prevê total, filtro ou relatório.
- **H3:** o cliente já está identificado e tem pelo menos um cartão antes de comprar. O PDF não trata o caso de não haver cartão.

## 4. Perguntas abertas, por prioridade

**Bloqueiam o escopo ou o aceite**

1. **Como o cliente "identifica o cartão" (RN02)?** Escolhe entre vários cartões, informa um identificador ou usa o cartão já em uso? *Importa porque define o início do fluxo, e CA04 (cartão inexistente) só faz sentido conforme essa resposta.*
2. **Se o preço mudar entre a exibição e a confirmação, qual valor vale?** RN01 diz "preço cadastrado" e RN02 exige mostrar o valor antes de confirmar. *Importa porque o cliente poderia pagar um valor diferente do que viu.*
3. **O que acontece com confirmações repetidas (duplo toque, reenvio)?** São duas compras ou uma? CA01 fala em "único registro", mas só para uma confirmação. *Importa por risco de cobrança dupla, que o aceite atual não cobre.*
4. **O que torna um produto comprável?** O PDF não diz nada sobre preço zero, produto sem preço, indisponível ou com estoque. *Importa porque a "compra válida" ficaria indefinida.*

**Afetam a clareza do aceite**

5. **O que as mensagens de saldo insuficiente, dado inválido e falha devem informar** (CA03–CA05)? Por exemplo, mostrar o saldo atual ou o valor que falta. *Importa porque o aceite diz "informará", sem dizer o quê.*
6. **Qual o formato da data e hora do registro e em que fuso** (RN04)? *Importa para o histórico e para qualquer conferência de aceite.*
7. **Duas compras simultâneas sobre o mesmo saldo** (por exemplo, dois dispositivos): vale o saldo "nunca negativo" de RN03? O PDF não trata. *Importa porque é o caso em que a regra de saldo mais pode falhar.*

## 5. Decisões necessárias

Todas aguardam o **responsável pelo negócio, ainda não identificado no PDF** (primeira pendência a resolver):

- Confirmar ou corrigir H1, H2 e H3.
- Responder às perguntas 1 a 4 antes do planejamento.
- Responder às perguntas 5 a 7, ou aceitar que fiquem registradas como lacunas.
- Confirmar que a ausência de limite máximo e de política de estoque é intencional.

## 6. O que não foi verificado

- A formatação visual do PDF, bem como imagens ou anotações que ele possa ter. O texto foi extraído por script, porque a leitura direta de PDF não é suportada neste ambiente.
- O comportamento atual do produto (catálogo, histórico, saldo) e qualquer documento além do PDF. Nenhum outro artefato foi aberto, porque nenhuma dúvida de negócio exigiu isso.
