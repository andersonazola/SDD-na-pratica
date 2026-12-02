export type Cartao = {
  id: string;
  nomeTitular: string;
  codigoAmigavel: string;
  saldo: number;
  dataCriacao: string;
};

export type TipoMovimentacao = 'Recarga' | 'Compra';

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

export type Produto = {
  id: string;
  nome: string;
  descricaoCurta: string;
  preco: number;
  icone: string;
  disponivel: boolean;
};
