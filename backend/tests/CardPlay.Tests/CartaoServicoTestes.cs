using CardPlay.Application.Contratos.Repositorios;
using CardPlay.Application.Dtos;
using CardPlay.Domain.Entidades;
using CardPlay.Domain.Excecoes;
using CardPlay.Application.Servicos;

namespace CardPlay.Tests;

public class CartaoServicoTestes
{
    [Fact]
    public async Task SolicitarAsync_PersisteCartaoComSaldoZero()
    {
        var repositorio = new CartaoRepositorioEmMemoria();
        var servico = new CartaoServico(repositorio, new ProdutoRepositorioEmMemoria());

        var resposta = await servico.SolicitarAsync(new SolicitarCartaoRequisicao { NomeTitular = "Fernanda" });

        Assert.Equal("Fernanda", resposta.NomeTitular);
        Assert.Equal(0m, resposta.Saldo);
        Assert.NotNull(await repositorio.ObterPorIdAsync(resposta.Id));
    }

    [Fact]
    public async Task RecarregarAsync_ValorValido_AtualizaSaldoERegistraMovimentacao()
    {
        var repositorio = new CartaoRepositorioEmMemoria();
        var servico = new CartaoServico(repositorio, new ProdutoRepositorioEmMemoria());
        var cartao = await servico.SolicitarAsync(new SolicitarCartaoRequisicao { NomeTitular = "Gabriel" });

        var atualizado = await servico.RecarregarAsync(
            cartao.Id,
            new RecargaRequisicao { Valor = 40m, Descricao = "Recarga teste" });
        var movimentacoes = await servico.ListarMovimentacoesAsync(cartao.Id);

        Assert.Equal(40m, atualizado.Saldo);
        var movimentacao = Assert.Single(movimentacoes);
        Assert.Equal(40m, movimentacao.Valor);
        Assert.Equal("Recarga teste", movimentacao.Descricao);
        Assert.Equal(2, repositorio.VezesSalvo);
    }

    [Fact]
    public async Task RecarregarAsync_ValorInvalido_NaoAlteraSaldo()
    {
        var repositorio = new CartaoRepositorioEmMemoria();
        var servico = new CartaoServico(repositorio, new ProdutoRepositorioEmMemoria());
        var cartao = await servico.SolicitarAsync(new SolicitarCartaoRequisicao { NomeTitular = "Helena" });

        await Assert.ThrowsAsync<RecargaInvalidaException>(() =>
            servico.RecarregarAsync(cartao.Id, new RecargaRequisicao { Valor = 0m }));

        var consultado = await servico.ObterAsync(cartao.Id);
        Assert.Equal(0m, consultado.Saldo);
        Assert.Empty(await servico.ListarMovimentacoesAsync(cartao.Id));
    }

    [Fact]
    public async Task ComprarAsync_SaldoSuficiente_DebitaSaldoERegistraMovimentacaoDeCompra()
    {
        var (servico, repositorio, produto) = await CriarCenarioAsync(saldo: 50m, precoProduto: 20m);
        var cartao = repositorio.Unico;

        var atualizado = await servico.ComprarAsync(cartao.Id, new CompraRequisicao { ProdutoId = produto.Id });
        var movimentacoes = await servico.ListarMovimentacoesAsync(cartao.Id);

        Assert.Equal(30m, atualizado.Saldo);
        Assert.Equal(2, movimentacoes.Count);
        var compra = Assert.Single(movimentacoes, m => m.Tipo == "Compra");
        Assert.Equal(20m, compra.Valor);
        Assert.Equal(produto.Id, compra.ProdutoId);
        Assert.Equal(produto.Nome, compra.NomeProduto);
        Assert.Equal(1, compra.Quantidade);
        Assert.Equal(DateTimeKind.Utc, compra.DataHora.Kind);
        Assert.Single(movimentacoes, m => m.Tipo == "Recarga");
        Assert.Equal(3, repositorio.VezesSalvo); // solicitar + recarregar + comprar (um único save na compra)
    }

    [Fact]
    public async Task ComprarAsync_SaldoIgualAoPreco_ZeraSaldo()
    {
        var (servico, repositorio, produto) = await CriarCenarioAsync(saldo: 20m, precoProduto: 20m);

        var atualizado = await servico.ComprarAsync(repositorio.Unico.Id, new CompraRequisicao { ProdutoId = produto.Id });

        Assert.Equal(0m, atualizado.Saldo);
    }

    [Fact]
    public async Task ComprarAsync_SaldoInsuficiente_NaoAlteraSaldoNemSalva()
    {
        var (servico, repositorio, produto) = await CriarCenarioAsync(saldo: 10m, precoProduto: 20m);
        var salvosAntes = repositorio.VezesSalvo;

        await Assert.ThrowsAsync<SaldoInsuficienteException>(() =>
            servico.ComprarAsync(repositorio.Unico.Id, new CompraRequisicao { ProdutoId = produto.Id }));

        Assert.Equal(10m, (await servico.ObterAsync(repositorio.Unico.Id)).Saldo);
        Assert.DoesNotContain(await servico.ListarMovimentacoesAsync(repositorio.Unico.Id), m => m.Tipo == "Compra");
        Assert.Equal(salvosAntes, repositorio.VezesSalvo);
    }

    [Fact]
    public async Task ComprarAsync_CartaoInexistente_LancaCartaoNaoEncontrado()
    {
        var (servico, _, produto) = await CriarCenarioAsync(saldo: 50m, precoProduto: 20m);

        await Assert.ThrowsAsync<CartaoNaoEncontradoException>(() =>
            servico.ComprarAsync(Guid.NewGuid(), new CompraRequisicao { ProdutoId = produto.Id }));
    }

    [Fact]
    public async Task ComprarAsync_ProdutoInexistente_LancaProdutoNaoEncontradoENaoAlteraSaldo()
    {
        var (servico, repositorio, _) = await CriarCenarioAsync(saldo: 50m, precoProduto: 20m);
        var salvosAntes = repositorio.VezesSalvo;

        await Assert.ThrowsAsync<ProdutoNaoEncontradoException>(() =>
            servico.ComprarAsync(repositorio.Unico.Id, new CompraRequisicao { ProdutoId = Guid.NewGuid() }));

        Assert.Equal(50m, (await servico.ObterAsync(repositorio.Unico.Id)).Saldo);
        Assert.Equal(salvosAntes, repositorio.VezesSalvo);
    }

    [Fact]
    public async Task ComprarAsync_ProdutoIndisponivel_RejeitaENaoAlteraSaldo()
    {
        var (servico, repositorio, produto) = await CriarCenarioAsync(saldo: 50m, precoProduto: 20m, disponivel: false);

        await Assert.ThrowsAsync<ProdutoIndisponivelException>(() =>
            servico.ComprarAsync(repositorio.Unico.Id, new CompraRequisicao { ProdutoId = produto.Id }));

        Assert.Equal(50m, (await servico.ObterAsync(repositorio.Unico.Id)).Saldo);
        Assert.DoesNotContain(await servico.ListarMovimentacoesAsync(repositorio.Unico.Id), m => m.Tipo == "Compra");
    }

    [Fact]
    public async Task ListarMovimentacoesAsync_Recarga_ExpoeTipoRecargaSemDadosDeProduto()
    {
        var (servico, repositorio, _) = await CriarCenarioAsync(saldo: 50m, precoProduto: 20m);

        var recarga = Assert.Single(await servico.ListarMovimentacoesAsync(repositorio.Unico.Id));

        Assert.Equal("Recarga", recarga.Tipo);
        Assert.Null(recarga.ProdutoId);
        Assert.Null(recarga.NomeProduto);
        Assert.Null(recarga.Quantidade);
    }

    private static async Task<(CartaoServico Servico, CartaoRepositorioEmMemoria Repositorio, Produto Produto)> CriarCenarioAsync(
        decimal saldo,
        decimal precoProduto,
        bool disponivel = true)
    {
        var repositorio = new CartaoRepositorioEmMemoria();
        var produto = new Produto(Guid.NewGuid(), "Fone Bluetooth", "Descrição", precoProduto, "headphones", disponivel);
        var servico = new CartaoServico(repositorio, new ProdutoRepositorioEmMemoria(produto));
        var cartao = await servico.SolicitarAsync(new SolicitarCartaoRequisicao { NomeTitular = "Cliente" });
        await servico.RecarregarAsync(cartao.Id, new RecargaRequisicao { Valor = saldo });
        return (servico, repositorio, produto);
    }

    private sealed class ProdutoRepositorioEmMemoria : IProdutoRepositorio
    {
        private readonly List<Produto> _produtos;

        public ProdutoRepositorioEmMemoria(params Produto[] produtos)
        {
            _produtos = [.. produtos];
        }

        public Task<IReadOnlyCollection<Produto>> ListarAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyCollection<Produto>>(_produtos);
        }

        public Task<Produto?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_produtos.FirstOrDefault(produto => produto.Id == id));
        }
    }

    private sealed class CartaoRepositorioEmMemoria : ICartaoRepositorio
    {
        private readonly Dictionary<Guid, Cartao> _cartoes = [];

        public int VezesSalvo { get; private set; }

        public Cartao Unico => _cartoes.Values.Single();

        public Task<Cartao?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _cartoes.TryGetValue(id, out var cartao);
            return Task.FromResult(cartao);
        }

        public Task AdicionarAsync(Cartao cartao, CancellationToken cancellationToken = default)
        {
            _cartoes[cartao.Id] = cartao;
            return Task.CompletedTask;
        }

        public void AdicionarMovimentacao(MovimentacaoCartao movimentacao)
        {
        }

        public Task SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
        {
            VezesSalvo++;
            return Task.CompletedTask;
        }
    }
}
