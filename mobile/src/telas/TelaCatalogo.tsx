import { useEffect, useState } from 'react';
import { ActivityIndicator, ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { ErroApi } from '../api/clienteHttp';
import { produtoApi } from '../api/produtoApi';
import { CardProduto } from '../componentes/CardProduto';
import { ModalConfirmacaoCompra } from '../componentes/ModalConfirmacaoCompra';
import { useCartao } from '../estado/CartaoContexto';
import { cores } from '../tema/cores';
import { usePaddingTela } from '../tema/usePaddingTela';
import type { Produto } from '../tipos';
import { formatarMoeda } from '../util/formatacao';

const LARGURA_DUAS_COLUNAS = 720;

export function TelaCatalogo() {
  const { cartao, comprar } = useCartao();
  const [produtos, setProdutos] = useState<Produto[]>([]);
  const [carregando, setCarregando] = useState(true);
  const [erro, setErro] = useState<string | null>(null);
  const [produtoSelecionado, setProdutoSelecionado] = useState<Produto | null>(null);
  const [enviandoCompra, setEnviandoCompra] = useState(false);
  const [erroCompra, setErroCompra] = useState<string | null>(null);
  const [mensagemSucesso, setMensagemSucesso] = useState<string | null>(null);
  const { width } = useWindowDimensions();
  const paddingTela = usePaddingTela(18);
  const duasColunas = width >= LARGURA_DUAS_COLUNAS;

  useEffect(() => {
    let ativo = true;

    async function carregar() {
      try {
        const lista = await produtoApi.listar();
        if (ativo) {
          setProdutos(lista);
        }
      } catch (falha) {
        if (ativo) {
          setErro(falha instanceof Error ? falha.message : 'Não foi possível carregar o catálogo.');
        }
      } finally {
        if (ativo) {
          setCarregando(false);
        }
      }
    }

    void carregar();
    return () => {
      ativo = false;
    };
  }, []);

  function aoSelecionarProduto(produto: Produto) {
    setMensagemSucesso(null);
    setErroCompra(null);
    setProdutoSelecionado(produto);
  }

  function aoCancelarCompra() {
    if (enviandoCompra) {
      return;
    }

    setErroCompra(null);
    setProdutoSelecionado(null);
  }

  async function aoConfirmarCompra() {
    if (!produtoSelecionado || enviandoCompra) {
      return;
    }

    setEnviandoCompra(true);
    setErroCompra(null);
    try {
      await comprar(produtoSelecionado.id);
      setProdutoSelecionado(null);
      setMensagemSucesso('Compra realizada com sucesso.');
    } catch (falha) {
      if (falha instanceof ErroApi || falha instanceof Error) {
        setErroCompra(falha.message);
      } else {
        setErroCompra('Não foi possível concluir a compra. Tente novamente.');
      }
    } finally {
      setEnviandoCompra(false);
    }
  }

  return (
    <ScrollView contentContainerStyle={[estilos.conteudo, paddingTela]}>
      <Text style={estilos.titulo}>Catálogo</Text>
      <Text style={estilos.subtitulo}>
        Escolha um produto e use o saldo do seu cartão.
      </Text>

      {cartao ? (
        <Text style={estilos.saldoAtual}>Saldo disponível: {formatarMoeda(cartao.saldo)}</Text>
      ) : (
        <View style={estilos.avisoSemCartao}>
          <Text style={estilos.avisoSemCartaoTexto}>
            Solicite um cartão na aba Cartão para comprar produtos do catálogo.
          </Text>
        </View>
      )}

      {mensagemSucesso ? (
        <View style={estilos.bannerSucesso}>
          <Text style={estilos.bannerSucessoTexto}>{mensagemSucesso}</Text>
        </View>
      ) : null}

      {carregando ? <ActivityIndicator color={cores.azul} /> : null}
      {erro ? <Text style={estilos.erro}>{erro}</Text> : null}

      <View style={duasColunas ? estilos.grade : estilos.lista}>
        {produtos.map((produto) => (
          <View key={produto.id} style={duasColunas ? estilos.itemGrade : estilos.itemLista}>
            <CardProduto
              produto={produto}
              layout={duasColunas ? 'grade' : 'lista'}
              onComprar={aoSelecionarProduto}
              desabilitado={!cartao}
            />
          </View>
        ))}
      </View>

      <ModalConfirmacaoCompra
        produto={produtoSelecionado}
        saldoAtual={cartao ? cartao.saldo : null}
        enviando={enviandoCompra}
        erro={erroCompra}
        onConfirmar={() => void aoConfirmarCompra()}
        onCancelar={aoCancelarCompra}
      />
    </ScrollView>
  );
}

const estilos = StyleSheet.create({
  conteudo: {
    flexGrow: 1,
    backgroundColor: cores.fundo,
  },
  titulo: {
    fontSize: 32,
    fontWeight: '800',
    color: cores.tinta,
    marginHorizontal: 6,
  },
  subtitulo: {
    marginTop: 8,
    marginBottom: 14,
    marginHorizontal: 6,
    color: cores.tintaSuave,
    fontSize: 15,
    lineHeight: 22,
  },
  saldoAtual: {
    marginHorizontal: 6,
    marginBottom: 16,
    color: cores.laranja,
    fontWeight: '700',
    fontSize: 15,
  },
  avisoSemCartao: {
    marginHorizontal: 6,
    marginBottom: 16,
    backgroundColor: cores.azulSuave,
    borderRadius: 16,
    padding: 14,
    borderWidth: 1,
    borderColor: cores.linha,
  },
  avisoSemCartaoTexto: {
    color: cores.azul,
    fontSize: 14,
    fontWeight: '600',
    lineHeight: 20,
  },
  bannerSucesso: {
    marginHorizontal: 6,
    marginBottom: 16,
    backgroundColor: cores.laranjaSuave,
    borderRadius: 16,
    padding: 14,
    borderWidth: 1,
    borderColor: cores.ouro,
  },
  bannerSucessoTexto: {
    color: cores.laranjaEscuro,
    fontSize: 14,
    fontWeight: '700',
  },
  erro: {
    color: cores.coral,
    marginHorizontal: 6,
    marginBottom: 12,
  },
  grade: {
    flexDirection: 'row',
    flexWrap: 'wrap',
  },
  lista: {
    flexDirection: 'column',
  },
  itemGrade: {
    width: '50%',
  },
  itemLista: {
    width: '100%',
  },
});
