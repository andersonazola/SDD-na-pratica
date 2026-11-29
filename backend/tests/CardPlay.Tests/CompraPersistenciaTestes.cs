using CardPlay.Application.Dtos;
using CardPlay.Application.Servicos;
using CardPlay.Domain.Entidades;
using CardPlay.Domain.Excecoes;
using CardPlay.Repository.Contexto;
using CardPlay.Repository.Repositorios;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CardPlay.Tests;

/// <summary>
/// Testes de integração com SQLite real em arquivo temporário (um banco por teste).
/// Cada leitura de verificação usa um novo <see cref="CardPlayDbContext"/> para garantir
/// que o dado realmente foi gravado em disco e não apenas rastreado em memória.
/// </summary>
public class CompraPersistenciaTestes : IDisposable
{
    private const string MigrationInicial = "20260917150057_Inicial";
    private const decimal Recarga = 1000m;

    private readonly string _caminho = Path.Combine(Path.GetTempPath(), $"cardplay-teste-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var arquivo in new[] { _caminho, _caminho + "-wal", _caminho + "-shm", _caminho + "-journal" })
        {
            if (File.Exists(arquivo))
            {
                File.Delete(arquivo);
            }
        }
    }

    [Fact]
    public async Task ComprarAsync_ComSqliteReal_PersisteSaldoEMovimentacaoJuntos()
    {
        var (cartaoId, produto) = await PrepararCartaoComSaldoAsync();

        await using (var contexto = CriarContexto())
        {
            var servico = CriarServico(contexto);
            var resposta = await servico.ComprarAsync(cartaoId, new CompraRequisicao { ProdutoId = produto.Id });
            Assert.Equal(Recarga - produto.Preco, resposta.Saldo);
        }

        await using var verificacao = CriarContexto();
        var cartao = await verificacao.Cartoes.AsNoTracking().Include(c => c.Movimentacoes).SingleAsync(c => c.Id == cartaoId);
        Assert.Equal(Recarga - produto.Preco, cartao.Saldo);
        var compra = Assert.Single(cartao.Movimentacoes, m => m.Tipo == TipoMovimentacao.Compra);
        Assert.Equal(produto.Preco, compra.Valor);
        Assert.Equal(produto.Id, compra.ProdutoId);
        Assert.Equal(produto.Nome, compra.NomeProduto);
        Assert.Equal(1, compra.Quantidade);
    }

    [Fact]
    public async Task ListarMovimentacoes_AposMigration_ConviveComRecargaECompra()
    {
        var (cartaoId, produto) = await PrepararCartaoComSaldoAsync();
        await using (var contexto = CriarContexto())
        {
            await CriarServico(contexto).ComprarAsync(cartaoId, new CompraRequisicao { ProdutoId = produto.Id });
        }

        await using var verificacao = CriarContexto();
        var movimentacoes = await CriarServico(verificacao).ListarMovimentacoesAsync(cartaoId);

        Assert.Equal(2, movimentacoes.Count);
        Assert.Equal("Compra", movimentacoes.First().Tipo); // mais recente primeiro
        Assert.Equal("Recarga", movimentacoes.Last().Tipo);
        Assert.All(movimentacoes, m => Assert.Equal(DateTimeKind.Utc, m.DataHora.Kind));
        Assert.True(movimentacoes.First().DataHora >= movimentacoes.Last().DataHora);
    }

    [Fact]
    public async Task Migration_PreservaRecargasGravadasAntesDaCompra()
    {
        var cartaoId = Guid.NewGuid();
        var movimentacaoId = Guid.NewGuid();
        var dataHora = new DateTime(2026, 9, 20, 12, 30, 0, DateTimeKind.Utc);

        await using (var antigo = CriarContexto())
        {
            // Esquema anterior à CP-001: só a migration Inicial aplicada.
            antigo.GetService<IMigrator>().Migrate(MigrationInicial);
            await antigo.Database.ExecuteSqlAsync(
                $"INSERT INTO Cartoes (Id, NomeTitular, CodigoAmigavel, Saldo, DataCriacao) VALUES ({cartaoId}, 'Legado', 'CP-LEGADO', {25.50m}, {dataHora})");
            await antigo.Database.ExecuteSqlAsync(
                $"INSERT INTO MovimentacoesCartao (Id, CartaoId, Valor, Descricao, DataHora) VALUES ({movimentacaoId}, {cartaoId}, {25.50m}, 'Recarga antiga', {dataHora})");
        }

        await using (var atual = CriarContexto())
        {
            atual.Database.Migrate(); // aplica a migration da compra sobre dados existentes
        }

        await using var verificacao = CriarContexto();
        var movimentacoes = await CriarServico(verificacao).ListarMovimentacoesAsync(cartaoId);
        var recarga = Assert.Single(movimentacoes);
        Assert.Equal(movimentacaoId, recarga.Id);
        Assert.Equal("Recarga", recarga.Tipo);
        Assert.Equal(25.50m, recarga.Valor);
        Assert.Equal("Recarga antiga", recarga.Descricao);
        Assert.Null(recarga.ProdutoId);
        Assert.Null(recarga.NomeProduto);
        Assert.Null(recarga.Quantidade);
        Assert.Equal(dataHora, recarga.DataHora);
        Assert.Equal(DateTimeKind.Utc, recarga.DataHora.Kind);
        Assert.Equal(25.50m, (await CriarServico(verificacao).ObterAsync(cartaoId)).Saldo);
    }

    [Fact]
    public async Task ComprarAsync_QuandoFalhaAoSalvar_MantemSaldoAnteriorESemRegistroDeCompra()
    {
        var (cartaoId, produto) = await PrepararCartaoComSaldoAsync();

        // Falha real do banco no meio do SaveChanges: um trigger rejeita o INSERT da compra.
        await using (var contexto = CriarContexto())
        {
            await contexto.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER falha_compra BEFORE INSERT ON MovimentacoesCartao " +
                "WHEN NEW.Tipo = 'Compra' BEGIN SELECT RAISE(ABORT, 'falha simulada'); END;");
        }

        await using (var contexto = CriarContexto())
        {
            var servico = CriarServico(contexto);
            await Assert.ThrowsAnyAsync<DbUpdateException>(() =>
                servico.ComprarAsync(cartaoId, new CompraRequisicao { ProdutoId = produto.Id }));
        }

        await using var verificacao = CriarContexto();
        var cartao = await verificacao.Cartoes.AsNoTracking().Include(c => c.Movimentacoes).SingleAsync(c => c.Id == cartaoId);
        Assert.Equal(Recarga, cartao.Saldo);
        Assert.DoesNotContain(cartao.Movimentacoes, m => m.Tipo == TipoMovimentacao.Compra);
        Assert.Single(cartao.Movimentacoes);
    }

    [Fact]
    public async Task ComprarAsync_ComSaldoInsuficiente_NaoGravaNadaNoBanco()
    {
        var (cartaoId, produto) = await PrepararCartaoComSaldoAsync(recarga: 1m);

        await using (var contexto = CriarContexto())
        {
            await Assert.ThrowsAsync<SaldoInsuficienteException>(() =>
                CriarServico(contexto).ComprarAsync(cartaoId, new CompraRequisicao { ProdutoId = produto.Id }));
        }

        await using var verificacao = CriarContexto();
        var cartao = await verificacao.Cartoes.AsNoTracking().Include(c => c.Movimentacoes).SingleAsync(c => c.Id == cartaoId);
        Assert.Equal(1m, cartao.Saldo);
        Assert.Single(cartao.Movimentacoes);
    }

    [Fact]
    public async Task ProdutoRepositorio_ObterPorIdAsync_RetornaProdutoDoSeedOuNulo()
    {
        await using var contexto = CriarContexto();
        contexto.Database.Migrate();
        var repositorio = new ProdutoRepositorio(contexto);
        var existente = (await repositorio.ListarAsync()).First();

        var encontrado = await repositorio.ObterPorIdAsync(existente.Id);
        var inexistente = await repositorio.ObterPorIdAsync(Guid.NewGuid());

        Assert.NotNull(encontrado);
        Assert.Equal(existente.Nome, encontrado.Nome);
        Assert.Equal(existente.Preco, encontrado.Preco);
        Assert.Null(inexistente);
        Assert.Equal(6, (await repositorio.ListarAsync()).Count);
    }

    private CardPlayDbContext CriarContexto()
    {
        var opcoes = new DbContextOptionsBuilder<CardPlayDbContext>()
            .UseSqlite($"Data Source={_caminho}")
            .Options;
        return new CardPlayDbContext(opcoes);
    }

    private static CartaoServico CriarServico(CardPlayDbContext contexto)
    {
        return new CartaoServico(new CartaoRepositorio(contexto), new ProdutoRepositorio(contexto));
    }

    private async Task<(Guid CartaoId, Produto Produto)> PrepararCartaoComSaldoAsync(decimal recarga = Recarga)
    {
        await using var contexto = CriarContexto();
        contexto.Database.Migrate();
        var servico = CriarServico(contexto);
        var produto = (await new ProdutoRepositorio(contexto).ListarAsync())
            .Where(p => p.Disponivel && p.Preco > 1m && p.Preco < Recarga)
            .First();
        var cartao = await servico.SolicitarAsync(new SolicitarCartaoRequisicao { NomeTitular = "Cliente Teste" });
        await servico.RecarregarAsync(cartao.Id, new RecargaRequisicao { Valor = recarga, Descricao = "Recarga inicial" });
        return (cartao.Id, produto);
    }
}
