# Backlog

Demandas futuras registradas sem regras extras. Não implementar até serem pedidas com critérios claros.

## Utilizar saldo em produtos (CP-001) — Implementada

Permite que o usuário utilize o saldo do cartão para adquirir 1 unidade de um produto disponível no catálogo, com confirmação antes do débito e registro no histórico (`POST /api/cartoes/{id}/compras`).

Evoluções futuras fora deste ciclo (somente se demandadas): controle de concorrência otimista em compras simultâneas, idempotência no servidor, carrinho/múltiplas unidades, cancelamento e estorno.

