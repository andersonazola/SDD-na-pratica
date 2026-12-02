# Produto — comportamento desta versão

CardPlay é uma plataforma lúdica interna. O cartão não representa um cartão bancário e não se conecta a nenhum sistema financeiro.

## O que a pessoa consegue fazer

1. Solicitar um cartão virtual informando o próprio nome.
2. Ver o cartão com nome do titular, código amigável e saldo (inicia em zero).
3. Adicionar saldo com uma recarga simulada, desde que o valor seja maior que zero.
4. Consultar o histórico de recargas e compras (exibindo produto, quantidade, valor e data/hora).
5. Percorrer um catálogo pequeno de produtos fictícios já cadastrados.
6. Comprar 1 unidade de um produto disponível usando o saldo do cartão, confirmando produto e valor em modal antes do débito.

## O que esta versão não faz

- Carrinho, múltiplas unidades, cancelamento ou estorno
- Autenticar usuários
- Administrar catálogo
- Controlar estoque
- Integrar banco, adquirente ou gateway
- Gerar dados de cartão de pagamento

Uma recarga sem descrição usa o texto padrão “Recarga”. O aplicativo guarda localmente o cartão selecionado; a API pode ter vários cartões, mas não há login.

## Visual e usabilidade

A interface é lúdica, com bastante espaço e duas cores de destaque: **azul** (cartão, navegação) e **laranja** (saldo, preços, recarga).

A barra inferior permanece visível no celular, com ícone e rótulo acima da área segura. O catálogo lista um produto por linha em telas estreitas e duas colunas em telas largas.

O botão **Usar cartão** abre um modal de confirmação antes de debitar o saldo (e fica desabilitado se o produto estiver indisponível ou se ainda não houver cartão solicitado).

Detalhe da paleta e das regras: [ui.md](ui.md).
