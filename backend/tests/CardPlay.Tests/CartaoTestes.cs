using CardPlay.Domain.Entidades;
using CardPlay.Domain.Excecoes;

namespace CardPlay.Tests;

public class CartaoTestes
{
    [Fact]
    public void Solicitar_ComNomeValido_CriaCartaoComSaldoZero()
    {
        var cartao = Cartao.Solicitar("Ana Silva");

        Assert.NotEqual(Guid.Empty, cartao.Id);
        Assert.Equal("Ana Silva", cartao.NomeTitular);
        Assert.StartsWith("CP-", cartao.CodigoAmigavel);
        Assert.Equal(9, cartao.CodigoAmigavel.Length);
        Assert.Equal(0m, cartao.Saldo);
        Assert.Empty(cartao.Movimentacoes);
        Assert.True(cartao.DataCriacao <= DateTime.UtcNow);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A")]
    public void Solicitar_ComNomeInvalido_Rejeita(string nome)
    {
        Assert.Throws<NomeTitularInvalidoException>(() => Cartao.Solicitar(nome));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-15.5)]
    public void Recarregar_ValorIgualOuInferiorAZero_Rejeita(decimal valor)
    {
        var cartao = Cartao.Solicitar("Bruno");

        Assert.Throws<RecargaInvalidaException>(() => cartao.Recarregar(valor, "Tentativa"));
        Assert.Equal(0m, cartao.Saldo);
        Assert.Empty(cartao.Movimentacoes);
    }

    [Fact]
    public void Recarregar_ValorValido_AtualizaSaldo()
    {
        var cartao = Cartao.Solicitar("Carla");

        cartao.Recarregar(50.25m, "Recarga inicial");

        Assert.Equal(50.25m, cartao.Saldo);
    }

    [Fact]
    public void Recarregar_ValorValido_RegistraMovimentacao()
    {
        var cartao = Cartao.Solicitar("Diego");

        cartao.Recarregar(20m, "Recarga da semana");

        var movimentacao = Assert.Single(cartao.Movimentacoes);
        Assert.Equal(20m, movimentacao.Valor);
        Assert.Equal("Recarga da semana", movimentacao.Descricao);
        Assert.Equal(cartao.Id, movimentacao.CartaoId);
        Assert.True(movimentacao.DataHora <= DateTime.UtcNow);
    }

    [Fact]
    public void Recarregar_SemDescricao_UsaDescricaoPadrao()
    {
        var cartao = Cartao.Solicitar("Elena");

        cartao.Recarregar(10m, "   ");

        Assert.Equal("Recarga", Assert.Single(cartao.Movimentacoes).Descricao);
    }

    [Fact]
    public void Recarregar_ValorValido_RegistraMovimentacaoDoTipoRecarga()
    {
        var cartao = Cartao.Solicitar("Fabio");

        cartao.Recarregar(10m, null);

        var movimentacao = Assert.Single(cartao.Movimentacoes);
        Assert.Equal(TipoMovimentacao.Recarga, movimentacao.Tipo);
        Assert.Null(movimentacao.ProdutoId);
        Assert.Null(movimentacao.NomeProduto);
        Assert.Null(movimentacao.Quantidade);
    }

    private static Produto CriarProduto(decimal preco, bool disponivel = true, string nome = "Fone Bluetooth")
    {
        return new Produto(Guid.NewGuid(), nome, "Descrição", preco, "headphones", disponivel);
    }

    [Fact]
    public void Comprar_ComSaldoSuficiente_DebitaSaldoERegistraMovimentacaoDeCompra()
    {
        var cartao = Cartao.Solicitar("Gabi");
        cartao.Recarregar(50m, null);
        var produto = CriarProduto(20m);

        cartao.Comprar(produto);

        Assert.Equal(30m, cartao.Saldo);
        Assert.Equal(2, cartao.Movimentacoes.Count);
        var compra = Assert.Single(cartao.Movimentacoes, m => m.Tipo == TipoMovimentacao.Compra);
        Assert.Equal(20m, compra.Valor);
        Assert.Equal(produto.Id, compra.ProdutoId);
        Assert.Equal("Fone Bluetooth", compra.NomeProduto);
        Assert.Equal(1, compra.Quantidade);
        Assert.Equal(cartao.Id, compra.CartaoId);
        Assert.Equal("Compra: Fone Bluetooth", compra.Descricao);
        Assert.Equal(DateTimeKind.Utc, compra.DataHora.Kind);
        Assert.True(compra.DataHora <= DateTime.UtcNow);
    }

    [Fact]
    public void Comprar_ComSaldoIgualAoPreco_ZeraSaldoERegistraCompra()
    {
        var cartao = Cartao.Solicitar("Hugo");
        cartao.Recarregar(20m, null);

        cartao.Comprar(CriarProduto(20m));

        Assert.Equal(0m, cartao.Saldo);
        Assert.Single(cartao.Movimentacoes, m => m.Tipo == TipoMovimentacao.Compra);
    }

    [Fact]
    public void Comprar_ComSaldoInsuficiente_RejeitaSemAlterarSaldoNemHistorico()
    {
        var cartao = Cartao.Solicitar("Iara");
        cartao.Recarregar(10m, null);

        Assert.Throws<SaldoInsuficienteException>(() => cartao.Comprar(CriarProduto(20m)));

        Assert.Equal(10m, cartao.Saldo);
        Assert.Single(cartao.Movimentacoes);
        Assert.DoesNotContain(cartao.Movimentacoes, m => m.Tipo == TipoMovimentacao.Compra);
    }

    [Theory]
    [InlineData(20, false)]
    [InlineData(0, true)]
    [InlineData(-5, true)]
    public void Comprar_ComProdutoIndisponivelOuPrecoInvalido_RejeitaSemAlterarEstado(decimal preco, bool disponivel)
    {
        var cartao = Cartao.Solicitar("Joao");
        cartao.Recarregar(50m, null);

        Assert.Throws<ProdutoIndisponivelException>(() => cartao.Comprar(CriarProduto(preco, disponivel)));

        Assert.Equal(50m, cartao.Saldo);
        Assert.Single(cartao.Movimentacoes);
    }

    [Fact]
    public void Comprar_ComNomeDeProdutoNoLimiteDe80Caracteres_MantemDescricaoDentroDe120()
    {
        var cartao = Cartao.Solicitar("Karen");
        cartao.Recarregar(50m, null);
        var nome = new string('P', 80);

        var compra = cartao.Comprar(CriarProduto(10m, nome: nome));

        Assert.Equal($"Compra: {nome}", compra.Descricao);
        Assert.True(compra.Descricao.Length <= 120);
        Assert.Equal(nome, compra.NomeProduto);
    }
}
