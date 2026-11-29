namespace CardPlay.Domain.Excecoes;

public class ProdutoNaoEncontradoException : Exception
{
    public ProdutoNaoEncontradoException(Guid produtoId)
        : base($"Produto {produtoId} não foi encontrado.")
    {
    }
}
