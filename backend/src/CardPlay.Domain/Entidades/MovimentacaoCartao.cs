namespace CardPlay.Domain.Entidades;

public class MovimentacaoCartao
{
    private const int LimiteDescricao = 120;

    private MovimentacaoCartao()
    {
        Descricao = string.Empty;
    }

    private MovimentacaoCartao(Guid cartaoId, decimal valor, string descricao)
    {
        Id = Guid.NewGuid();
        CartaoId = cartaoId;
        Tipo = TipoMovimentacao.Recarga;
        Valor = valor;
        Descricao = descricao;
        DataHora = DateTime.UtcNow;
    }

    private MovimentacaoCartao(Guid cartaoId, Produto produto)
    {
        Id = Guid.NewGuid();
        CartaoId = cartaoId;
        Tipo = TipoMovimentacao.Compra;
        Valor = produto.Preco;
        Descricao = Truncar($"Compra: {produto.Nome}", LimiteDescricao);
        ProdutoId = produto.Id;
        NomeProduto = produto.Nome;
        Quantidade = 1;
        DataHora = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid CartaoId { get; private set; }
    public TipoMovimentacao Tipo { get; private set; }
    public decimal Valor { get; private set; }
    public string Descricao { get; private set; }
    public DateTime DataHora { get; private set; }
    public Guid? ProdutoId { get; private set; }
    public string? NomeProduto { get; private set; }
    public int? Quantidade { get; private set; }

    internal static MovimentacaoCartao Criar(Guid cartaoId, decimal valor, string descricao)
    {
        return new MovimentacaoCartao(cartaoId, valor, descricao);
    }

    internal static MovimentacaoCartao CriarCompra(Guid cartaoId, Produto produto)
    {
        return new MovimentacaoCartao(cartaoId, produto);
    }

    private static string Truncar(string texto, int limite)
    {
        return texto.Length <= limite ? texto : texto[..limite];
    }
}
