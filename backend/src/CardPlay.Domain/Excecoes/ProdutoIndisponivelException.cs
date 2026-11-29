namespace CardPlay.Domain.Excecoes;

public class ProdutoIndisponivelException : Exception
{
    public ProdutoIndisponivelException()
        : base("Este produto não está disponível para compra.")
    {
    }
}
