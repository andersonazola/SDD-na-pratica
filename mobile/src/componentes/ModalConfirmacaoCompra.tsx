import { Modal, Pressable, StyleSheet, Text, View } from 'react-native';
import { cores } from '../tema/cores';
import type { Produto } from '../tipos';
import { formatarMoeda } from '../util/formatacao';

type Propriedades = {
  produto: Produto | null;
  saldoAtual: number | null;
  enviando: boolean;
  erro: string | null;
  onConfirmar: () => void;
  onCancelar: () => void;
};

export function ModalConfirmacaoCompra({
  produto,
  saldoAtual,
  enviando,
  erro,
  onConfirmar,
  onCancelar,
}: Propriedades) {
  return (
    <Modal
      visible={produto !== null}
      transparent
      animationType="fade"
      onRequestClose={() => {
        if (!enviando) {
          onCancelar();
        }
      }}
    >
      <View style={estilos.container}>
        <View style={estilos.fundoEscuro} />
        {produto ? (
          <View style={estilos.cartao}>
            <Text style={estilos.titulo}>Confirmar compra</Text>

            <View style={estilos.cabecalhoProduto}>
              <Text style={estilos.icone}>{produto.icone}</Text>
              <View style={estilos.infoProduto}>
                <Text style={estilos.nome}>{produto.nome}</Text>
                <Text style={estilos.descricao}>{produto.descricaoCurta}</Text>
              </View>
            </View>

            <View style={estilos.resumo}>
              <View style={estilos.linhaResumo}>
                <Text style={estilos.rotulo}>Quantidade</Text>
                <Text style={estilos.valorSecundario}>1 unidade</Text>
              </View>
              <View style={estilos.linhaResumo}>
                <Text style={estilos.rotulo}>Valor a debitar</Text>
                <Text style={estilos.valorDebitar}>{formatarMoeda(produto.preco)}</Text>
              </View>
              <View style={estilos.linhaResumo}>
                <Text style={estilos.rotulo}>Saldo atual</Text>
                <Text style={estilos.valorSecundario}>
                  {saldoAtual !== null ? formatarMoeda(saldoAtual) : 'Sem cartão ativo'}
                </Text>
              </View>
            </View>

            {erro ? <Text style={estilos.erro}>{erro}</Text> : null}

            <View style={estilos.acoes}>
              <Pressable
                onPress={onCancelar}
                disabled={enviando}
                style={[estilos.botaoSecundario, enviando && estilos.desabilitado]}
              >
                <Text style={estilos.textoSecundario}>Cancelar</Text>
              </Pressable>

              <Pressable
                onPress={onConfirmar}
                disabled={enviando}
                style={[estilos.botaoPrimario, enviando && estilos.desabilitado]}
              >
                <Text style={estilos.textoPrimario}>
                  {enviando ? 'Confirmando...' : 'Confirmar compra'}
                </Text>
              </Pressable>
            </View>
          </View>
        ) : null}
      </View>
    </Modal>
  );
}

const estilos = StyleSheet.create({
  container: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
    padding: 20,
  },
  fundoEscuro: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    left: 0,
    backgroundColor: cores.azulEscuro,
    opacity: 0.45,
  },
  cartao: {
    width: '100%',
    maxWidth: 420,
    backgroundColor: cores.superficie,
    borderRadius: 24,
    padding: 22,
    borderWidth: 1,
    borderColor: cores.linha,
  },
  titulo: {
    fontSize: 22,
    fontWeight: '800',
    color: cores.tinta,
  },
  cabecalhoProduto: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    marginTop: 16,
  },
  icone: {
    fontSize: 38,
    marginRight: 14,
  },
  infoProduto: {
    flex: 1,
  },
  nome: {
    fontSize: 17,
    fontWeight: '700',
    color: cores.tinta,
  },
  descricao: {
    marginTop: 4,
    fontSize: 13,
    lineHeight: 18,
    color: cores.tintaSuave,
  },
  resumo: {
    marginTop: 18,
    backgroundColor: cores.fundo,
    borderRadius: 16,
    padding: 14,
    gap: 10,
    borderWidth: 1,
    borderColor: cores.linha,
  },
  linhaResumo: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  rotulo: {
    fontSize: 14,
    color: cores.tintaSuave,
  },
  valorSecundario: {
    fontSize: 14,
    fontWeight: '600',
    color: cores.tinta,
  },
  valorDebitar: {
    fontSize: 18,
    fontWeight: '800',
    color: cores.laranja,
  },
  erro: {
    marginTop: 14,
    color: cores.coral,
    fontSize: 14,
    fontWeight: '600',
    lineHeight: 20,
  },
  acoes: {
    marginTop: 20,
    flexDirection: 'row',
    gap: 10,
  },
  botaoSecundario: {
    flex: 1,
    backgroundColor: cores.azulSuave,
    borderRadius: 16,
    paddingVertical: 14,
    alignItems: 'center',
  },
  textoSecundario: {
    color: cores.azul,
    fontWeight: '700',
    fontSize: 15,
  },
  botaoPrimario: {
    flex: 1.4,
    backgroundColor: cores.laranja,
    borderRadius: 16,
    paddingVertical: 14,
    alignItems: 'center',
  },
  textoPrimario: {
    color: cores.noDestaque,
    fontWeight: '700',
    fontSize: 15,
  },
  desabilitado: {
    opacity: 0.6,
  },
});
