# CP-001 · História rica: compra de produto com saldo

**Status do documento:** rascunho para revisão de negócio. Nenhuma decisão de negócio aprovada está documentada: o PDF é uma "proposta para refinamento".

**Fontes e siglas**

| Sigla   | Fonte                                                                                                                                                                                                         |
| ------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **PDF** | `CardPlay_Historia_de_Usuario_Visual.pdf`, a história recebida. Seções: Contexto e objetivo; História de usuário; Escopo e regras de negócio (RN01–RN04); Critérios de aceitação (CA01–CA05); Fora do escopo. |
| **01**  | `01-entendimento.md`, o entendimento que lista fatos, hipóteses H1–H3 e perguntas P1–P7.                                                                                                                      |

**Estados usados:** `[Confirmado]` consta no PDF. `[Hipótese]` é interpretação sem confirmação e não vale como regra. `[Pergunta]` é informação ausente. Nenhuma pergunta aqui está respondida.
---

## 1. Problema e objetivo

- `[Confirmado]` O CardPlay já permite recarregar o cartão, consultar saldo e histórico e ver o catálogo (PDF, Contexto e objetivo).
- `[Confirmado]` A demanda é permitir a compra de um produto com os créditos disponíveis, mantendo o saldo e o registro da operação consistentes (PDF, Contexto e objetivo).
- `[Confirmado]` O cliente quer "utilizar meus créditos e acompanhar o valor gasto" (PDF, História de usuário).
- `[Hipótese]` Como o cliente só consegue carregar saldo e não gastá-lo, a compra fecha o ciclo recarga → compra (01, §1). O PDF não afirma isso, nem traz meta ou indicador de sucesso.

## 2. Usuário

- `[Confirmado]` Cliente do CardPlay (PDF, História de usuário).
- `[Pergunta]` O PDF não define como o cliente é identificado nem se pode ter mais de um cartão (01, P1).

## 3. História de usuário

> **Como** cliente do CardPlay, **quero** comprar um produto do catálogo usando o saldo do meu cartão, **para** utilizar meus créditos e acompanhar o valor gasto.
> *(PDF, História de usuário, sem alteração de sentido)*

## 4. Escopo

**Dentro do escopo `[Confirmado]`** (PDF, RN01–RN04)
- Compra de 1 unidade de 1 único produto do catálogo, pelo preço cadastrado.
- Confirmação pelo cliente depois de ver o produto e o valor a debitar.
- Débito do saldo do cartão e registro da compra no histórico.

**Fora do escopo `[Confirmado]`** (PDF, Fora do escopo)
- Carrinho, múltiplas unidades, cancelamento e estorno.

**Nem dentro nem fora, por falta de fonte `[Pergunta]`**
- Estoque ou indisponibilidade de produto (01, P4).
- Total acumulado, filtro ou relatório de gastos (01, H2).

## 5. Regras confirmadas

| Ref. | Regra `[Confirmado]` |
|---|---|
| RN01 | Cada compra contempla uma unidade de um único produto, pelo preço cadastrado no catálogo. |
| RN02 | O cliente deve identificar o cartão, selecionar o produto e confirmar a compra depois de visualizar o produto e o valor a debitar. |
| RN03 | A compra exige cartão e produto existentes e saldo maior ou igual ao valor da compra. O saldo não pode ficar negativo. |
| RN04 | A conclusão exige débito e registro no histórico juntos. O registro contém produto, quantidade, valor, data e hora. Uma falha não pode deixar débito sem compra nem compra concluída sem débito. |

## 6. Fluxo sustentado pelas fontes

1. `[Confirmado]` O cliente identifica o cartão, seleciona o produto e vê o produto e o valor a debitar (RN02).
2. `[Confirmado]` O cliente confirma a compra (RN02).
3. `[Confirmado]` Se o cartão e o produto existem e o saldo é maior ou igual ao valor, a compra é concluída. O valor é debitado e o registro (produto, quantidade, valor, data e hora) entra no histórico (RN03, RN04).

O PDF não descreve telas, a ordem exata de cada passo nem o que o cliente vê depois da conclusão. Isso não foi inferido.

## 7. Exceções e limites confirmados

Em todos os casos abaixo, nenhum valor é debitado e nenhuma compra concluída é registrada.

| Situação | Resultado confirmado | Fonte |
|---|---|---|
| Saldo menor que o preço | O sistema informa saldo insuficiente. | CA03, RN03 |
| Cartão ou produto inexistente | O sistema informa dado inválido. | CA04, RN03 |
| Falha ao efetivar o débito ou o registro | O sistema informa que a compra não foi concluída e mantém o saldo anterior. | CA05, RN04 |
| Saldo exatamente igual ao preço | A compra é concluída e o saldo final é zero. | CA02, RN03 |

Exemplo numérico confirmado (CA01): saldo R$ 50,00 e produto R$ 20,00 → compra concluída, saldo R$ 30,00 e um único registro correspondente no histórico.

## 8. Pendências: hipóteses, perguntas e decisões

Nada desta seção pode ser tratado como regra até haver decisão documentada. **Decisor:** o responsável pelo negócio, não nomeado no PDF (P0).

| ID | Estado | Ponto | Origem | Por que importa |
|---|---|---|---|---|
| P0 | Pergunta | Quem é o responsável pelo negócio que aprova esta história e seus critérios? | PDF sem responsável (01, §5) | Sem ele nenhuma decisão abaixo pode ser fechada. |
| P1 | Pergunta | Como o cliente identifica o cartão (escolhe entre vários, informa um identificador, usa o cartão em uso)? | RN02 (01, P1) | Define o início do fluxo e o sentido de "cartão inexistente" (CA04). |
| P2 | Pergunta | Se o preço mudar entre a exibição e a confirmação, qual valor vale? | RN01 e RN02 (01, P2) | O cliente poderia pagar um valor que não viu. |
| P3 | Pergunta | Confirmações repetidas (duplo toque, reenvio) geram uma ou duas compras? | CA01 fala em "único registro" para uma confirmação (01, P3) | Risco de cobrança dupla fora do aceite atual. |
| P4 | Pergunta | O que torna um produto comprável (preço zero, sem preço, indisponível, estoque)? | PDF omisso (01, P4) | A "compra válida" fica indefinida. |
| P5 | Pergunta | O que as mensagens de saldo insuficiente, dado inválido e falha devem informar? | CA03–CA05 dizem apenas "informará" (01, P5) | O aceite não é verificável sem esse conteúdo. |
| P6 | Pergunta | Qual o formato e o fuso da data e hora do registro? | RN04 (01, P6) | Afeta o histórico e a conferência do aceite. |
| P7 | Pergunta | Duas compras simultâneas sobre o mesmo saldo respeitam a regra de saldo não negativo? | RN03 (01, P7) | É o caso em que a regra de saldo mais pode falhar. |
| P8 | Pergunta | O histórico de compras basta para "acompanhar o valor gasto" ou é preciso um total ou outra visão? | História de usuário × regras (01, H2) | O objetivo declarado não tem regra correspondente. |
| P9 | Pergunta | O que ocorre quando o cliente não tem cartão ou não está identificado? | PDF omisso (01, H3) | A história supõe um cartão existente sem dizer quem o fornece. |
| P10 | Pergunta | O "histórico" do PDF é o mesmo que a lista de movimentações onde o cliente já vê as recargas? | PDF diz "histórico"; o contexto da demanda fala em "movimentações". Equivalência não documentada (01, H1) | Define onde o cliente verá a compra. |
| H1 | Hipótese | A compra aparece no mesmo histórico das recargas. | 01, H1 | Depende de P10. Não é regra. |
| H2 | Hipótese | O histórico de compras resolve "acompanhar o valor gasto". | 01, H2 | Depende de P8. Não é regra. |
| H3 | Hipótese | O cliente já tem pelo menos um cartão antes de comprar. | 01, H3 | Depende de P9. Não é regra. |

### Conflitos e tensões para revisão

Não há contradição direta entre as regras e os critérios do PDF: RN03 e CA02/CA03 usam o mesmo limite (saldo ≥ valor), e RN04 e CA05 tratam a mesma falha. Dois pontos de tensão exigem leitura do negócio e **não foram resolvidos aqui**:

- **RN01 × RN02 (P2):** o "preço cadastrado" e o "valor a debitar" visto na confirmação podem divergir se o preço mudar.
- **Objetivo × regras (P8):** a história promete "acompanhar o valor gasto", mas as regras e os critérios só preveem um registro por compra.

## 9. Referências

- PDF: `docs/demandas/CP-001-compra-com-saldo/CardPlay_Historia_de_Usuario_Visual.pdf`. Preservado, 70.536 bytes, sem alteração.
- 01: `docs/demandas/CP-001-compra-com-saldo/01-entendimento.md`. Preservado, sem alteração.

## 10. O que não foi verificado

- A formatação visual do PDF e qualquer imagem ou anotação que ele tenha. O texto foi extraído por script nesta e na etapa anterior, porque a leitura direta de PDF não é suportada neste ambiente.
- O comportamento atual do produto (catálogo, histórico, saldo, movimentações), o código e a documentação técnica. Nada disso foi aberto, porque a tarefa se limita à estruturação de requisitos.
- Documentos de decisão de negócio além do PDF. Nenhum foi localizado na pasta da demanda, que contém só o PDF e o arquivo 01.
