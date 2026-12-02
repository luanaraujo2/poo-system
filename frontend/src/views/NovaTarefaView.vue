<!-- US03 - Cadastrar tarefa / US05 - Editar e excluir tarefa (a mesma tela, em modo edição quando a rota traz o id).
     US06: com ?pai=id na rota, cadastra uma subtarefa; na edição mostra as subtarefas. US07: na edição mostra o status. -->
<template>
  <main class="tela">
    <header class="topo">
      <RouterLink :to="destinoVoltar" class="fechar" aria-label="Fechar">
        <i class="pi pi-times" />
      </RouterLink>
      <h1>{{ tituloTela }}</h1>
      <span class="espaco" />
    </header>

    <!-- Na edição, a tela se divide em abas para não ficar comprida demais no celular. -->
    <nav v-if="modoEdicao && tarefaOriginal && !carregandoTarefa" class="abas" aria-label="Partes da tarefa">
      <button
        v-for="item in ABAS"
        :key="item.valor"
        type="button"
        :class="['aba', { ativa: aba === item.valor }]"
        :aria-current="aba === item.valor ? 'page' : undefined"
        @click="trocarAba(item.valor)"
      >
        {{ item.texto }}
        <span v-if="item.valor === 'subtarefas' && quantidadeSubtarefas" class="contador-aba">
          {{ tarefaOriginal.subtarefasConcluidas }}/{{ quantidadeSubtarefas }}
        </span>
      </button>
    </nav>

    <div v-if="carregandoTarefa" class="carregando">
      <ProgressSpinner style="width: 40px; height: 40px" stroke-width="4" />
    </div>

    <p v-if="tarefaPai" class="subtarefa-de">
      <i class="pi pi-sitemap" aria-hidden="true" />
      Subtarefa de
      <RouterLink :to="{ name: 'editar-tarefa', params: { id: tarefaPai.id } }">{{ tarefaPai.titulo }}</RouterLink>
      <template v-if="!modoEdicao">
        · faltam {{ formatarDuracao(tarefaPai.estimativaMin - tarefaPai.subtarefasMin) }} da estimativa dela
      </template>
    </p>

    <StatusTarefa
      v-if="modoEdicao && tarefaOriginal && !carregandoTarefa"
      v-show="aba === 'detalhes'"
      :tarefa="tarefaOriginal"
      class="bloco"
      @atualizada="(tarefa) => (tarefaOriginal = tarefa)"
    />

    <form v-show="!carregandoTarefa && aba === 'detalhes'" id="form-tarefa" class="formulario" @submit.prevent="salvar">
      <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>
      <Message v-if="avisoAtrasada" severity="warn" :closable="false">
        Esta tarefa está atrasada. Dá para salvar sem mudar o prazo; se mudar, o novo prazo não pode ter passado.
      </Message>

      <div class="campo">
        <label for="titulo">Título *</label>
        <InputText id="titulo" v-model="titulo" placeholder="Ex.: Estudar para a prova de Estatística" size="large" />
      </div>

      <div class="campo">
        <label for="descricao">Descrição</label>
        <Textarea id="descricao" v-model="descricao" rows="2" auto-resize placeholder="Detalhes, links, observações" />
      </div>

      <div class="campo">
        <span id="rotulo-categoria" class="rotulo">Categoria *</span>
        <div class="chips" role="radiogroup" aria-labelledby="rotulo-categoria">
          <button
            v-for="categoria in categorias"
            :key="categoria.id"
            type="button"
            role="radio"
            :aria-checked="categoriaId === categoria.id"
            :class="['chip', { selecionado: categoriaId === categoria.id }]"
            @click="categoriaId = categoria.id"
          >
            <span class="ponto-cor" :style="{ background: categoriaId === categoria.id ? '#fff' : categoria.cor }" />
            {{ categoria.nome }}
          </button>
          <span v-if="carregandoCategorias" class="dica">Carregando categorias…</span>
        </div>
      </div>

      <div class="campo">
        <span id="rotulo-prazo" class="rotulo">Prazo *</span>
        <div class="atalhos" role="group" aria-labelledby="rotulo-prazo">
          <button
            v-for="atalho in ATALHOS_PRAZO"
            :key="atalho.texto"
            type="button"
            :class="['chip', { selecionado: prazo === atalho.data() }]"
            @click="prazo = atalho.data()"
          >
            {{ atalho.texto }}
          </button>
        </div>
        <div class="prazo-hora">
          <div class="campo">
            <label for="prazo" class="rotulo-pequeno">Dia</label>
            <InputText id="prazo" v-model="prazo" type="date" :min="dataMinima" :max="prazoMaximo" />
          </div>
          <div class="campo">
            <label for="hora" class="rotulo-pequeno">Hora (opcional)</label>
            <InputText
              id="hora"
              :model-value="hora"
              inputmode="numeric"
              maxlength="5"
              placeholder="ex.: 18:00"
              autocomplete="off"
              @input="formatarHora"
            />
          </div>
        </div>
        <span v-if="tarefaPai" class="dica">
          Subtarefa: o prazo vai até o prazo da tarefa principal ({{ formatarPrazo(tarefaPai.prazo) }}).
        </span>
        <span v-else class="dica">O prazo não pode ser uma data que já passou. Sem hora, vale até 23:59.</span>
      </div>

      <div class="campo">
        <span id="rotulo-estimado" class="rotulo">Tempo estimado *</span>
        <div class="atalhos" role="group" aria-labelledby="rotulo-estimado">
          <button
            v-for="minutosAtalho in ATALHOS_TEMPO"
            :key="minutosAtalho"
            type="button"
            :class="['chip', { selecionado: totalMinutos === minutosAtalho }]"
            @click="definirTempo(minutosAtalho)"
          >
            {{ formatarDuracao(minutosAtalho) }}
          </button>
        </div>
        <div class="tempo">
          <InputNumber v-model="horas" :min="0" :max="999" input-class="numero" placeholder="0" aria-label="Horas" aria-describedby="rotulo-estimado" />
          <span class="dica">h</span>
          <InputNumber v-model="minutos" :min="0" :max="59" input-class="numero" placeholder="0" aria-label="Minutos" aria-describedby="rotulo-estimado" />
          <span class="dica">min</span>
        </div>
      </div>

      <fieldset class="campo grupo-campos">
        <legend class="rotulo">Prioridade *</legend>
        <label class="chave">
          <span class="textos-chave">
            <span class="titulo-chave">Urgente</span>
            <span class="dica">Ative se a tarefa precisa ser feita nos próximos dias.</span>
          </span>
          <ToggleSwitch v-model="urgente" aria-label="Urgente" />
        </label>
        <label class="chave">
          <span class="textos-chave">
            <span class="titulo-chave">Importante</span>
            <span class="dica">Ative se ela faz diferença para seus objetivos (trabalho, estudo, saúde).</span>
          </span>
          <ToggleSwitch v-model="importante" aria-label="Importante" />
        </label>
        <span class="dica">Fica assim: <strong>{{ textoDe(PRIORIDADES, prioridade) }}</strong>.</span>
      </fieldset>

      <div class="campo">
        <span id="rotulo-criticidade" class="rotulo">Criticidade *</span>
        <span class="dica explicacao">Quanto maior, pior o prejuízo se ela não for feita ou der errado.</span>
        <SelectButton
          v-model="criticidade"
          :options="CRITICIDADES"
          option-label="texto"
          option-value="valor"
          aria-labelledby="rotulo-criticidade"
          class="grade grade-4"
        />
      </div>

      <div class="campo">
        <span id="rotulo-complexidade" class="rotulo">Complexidade *</span>
        <span class="dica explicacao">Quanto maior, mais esforço e concentração ela exige.</span>
        <SelectButton
          v-model="complexidade"
          :options="COMPLEXIDADES"
          option-label="texto"
          option-value="valor"
          aria-labelledby="rotulo-complexidade"
          class="grade grade-3"
        />
      </div>

      <div class="campo">
        <span id="rotulo-lembrete" class="rotulo">Lembrete</span>
        <div class="atalhos" role="radiogroup" aria-labelledby="rotulo-lembrete">
          <button
            v-for="opcao in OPCOES_LEMBRETE"
            :key="String(opcao.valor)"
            type="button"
            role="radio"
            :aria-checked="!lembretePersonalizado && lembreteMin === opcao.valor"
            :class="['chip', { selecionado: !lembretePersonalizado && lembreteMin === opcao.valor }]"
            @click="selecionarLembretePadrao(opcao.valor)"
          >
            {{ opcao.texto }}
          </button>
          <button
            type="button"
            role="radio"
            :aria-checked="lembretePersonalizado"
            :class="['chip', { selecionado: lembretePersonalizado }]"
            @click="ativarLembretePersonalizado"
          >
            Outro
          </button>
        </div>
        <div v-if="lembretePersonalizado" class="tempo">
          <InputNumber v-model="lembreteHoras" :min="0" :max="720" input-class="numero" placeholder="0" aria-label="Horas de antecedência do lembrete" />
          <span class="dica">h</span>
          <InputNumber v-model="lembreteMinutos" :min="0" :max="59" input-class="numero" placeholder="0" aria-label="Minutos de antecedência do lembrete" />
          <span class="dica">min antes</span>
        </div>
        <span class="dica">Avisa em "Minhas tarefas" antes do prazo. Tarefa concluída ou cancelada não recebe lembrete.</span>
      </div>
    </form>

    <div v-show="!carregandoTarefa && aba === 'detalhes'" class="acoes">
      <Button label="Cancelar" severity="secondary" outlined size="large" @click="router.push(destinoVoltar)" />
      <Button type="submit" form="form-tarefa" label="Salvar" size="large" :loading="salvando" />
    </div>
    <span v-if="!modoEdicao" class="dica rodape">* campos obrigatórios. A tarefa começa como Pendente.</span>

    <SubtarefasTarefa
      v-if="modoEdicao && tarefaOriginal && !carregandoTarefa && aba === 'subtarefas'"
      :tarefa="tarefaOriginal"
      class="bloco"
    />
    <HistoricoTarefa
      v-if="modoEdicao && tarefaOriginal && !carregandoTarefa && aba === 'historico'"
      :tarefa="tarefaOriginal"
      class="bloco"
    />
    <Button
      v-if="modoEdicao && !carregandoTarefa && tarefaOriginal && aba === 'detalhes'"
      label="Excluir tarefa"
      icon="pi pi-trash"
      severity="danger"
      text
      class="excluir"
      @click="confirmandoExclusao = true"
    />

    <!-- US05: a exclusão sempre pede confirmação. -->
    <Dialog
      v-model:visible="confirmandoExclusao"
      modal
      header="Excluir tarefa?"
      :style="{ width: 'min(92vw, 400px)' }"
      :draggable="false"
    >
      <p class="texto-dialogo">
        <strong>{{ tarefaOriginal?.titulo }}</strong> será excluída. Isso não pode ser desfeito.
      </p>
      <p v-if="quantidadeSubtarefas" class="texto-dialogo">
        {{ quantidadeSubtarefas === 1 ? 'A subtarefa dela também será excluída.' : `As ${quantidadeSubtarefas} subtarefas dela também serão excluídas.` }}
      </p>
      <template #footer>
        <Button label="Cancelar" severity="secondary" outlined @click="confirmandoExclusao = false" />
        <Button label="Excluir" severity="danger" :loading="excluindo" @click="excluir" />
      </template>
    </Dialog>
  </main>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import InputNumber from 'primevue/inputnumber'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import ProgressSpinner from 'primevue/progressspinner'
import SelectButton from 'primevue/selectbutton'
import Textarea from 'primevue/textarea'
import ToggleSwitch from 'primevue/toggleswitch'
import { useToast } from 'primevue/usetoast'

import HistoricoTarefa from '../components/HistoricoTarefa.vue'
import StatusTarefa from '../components/StatusTarefa.vue'
import SubtarefasTarefa from '../components/SubtarefasTarefa.vue'
import { api } from '../servicos/api'
import { daquiA, dataTexto, digitosParaHora, horaTexto, horaValida } from '../servicos/datas'
import { COMPLEXIDADES, CRITICIDADES, LEMBRETE_PADRAO_MIN, OPCOES_LEMBRETE, PRIORIDADES, formatarDuracao, formatarPrazo, textoDe } from '../constantes'

// id vem da rota /tarefas/:id; sem id, a tela é o cadastro.
const props = defineProps({ id: { type: String, default: null } })
const modoEdicao = computed(() => props.id !== null)

const router = useRouter()
const route = useRoute()
const toast = useToast()

// US06: no cadastro, ?pai=id cria a tarefa já como subtarefa.
const paiId = computed(() => (!modoEdicao.value && route.query.pai ? Number(route.query.pai) : null))
const tarefaPai = ref(null)

const tituloTela = computed(() => {
  if (modoEdicao.value) return 'Editar tarefa'
  return paiId.value ? 'Nova subtarefa' : 'Nova tarefa'
})

// Fechar, Cancelar, Salvar e Excluir voltam para a tarefa-pai, se houver; senão, para a lista.
const destinoVoltar = computed(() => {
  const idPai = paiId.value ?? tarefaOriginal.value?.tarefaPaiId
  return idPai ? { name: 'editar-tarefa', params: { id: String(idPai) } } : { name: 'tarefas' }
})

const hojeTexto = dataTexto(new Date())

const ATALHOS_PRAZO = [
  { texto: 'Hoje', data: () => daquiA(0) },
  { texto: 'Amanhã', data: () => daquiA(1) },
  { texto: 'Em 1 semana', data: () => daquiA(7) },
]

const ATALHOS_TEMPO = [15, 30, 60, 120, 240]

const categorias = ref([])
const carregandoCategorias = ref(true)

const titulo = ref('')
const descricao = ref('')
const categoriaId = ref(null)
const prazo = ref('')
const hora = ref('')
const horas = ref(null)
const minutos = ref(null)
const criticidade = ref(null)
const complexidade = ref(null)
// As duas chaves (Urgente e Importante) montam os 4 valores da prioridade (matriz de Eisenhower).
// Começa com as duas desligadas: "Nem urgente nem importante".
const prioridade = ref('NaoUrgente_NaoImportante')
const PRIORIDADE_POR_CHAVES = {
  'true-true': 'Urgente_Importante',
  'false-true': 'Importante_NaoUrgente',
  'true-false': 'Urgente_NaoImportante',
  'false-false': 'NaoUrgente_NaoImportante',
}
const urgente = computed({
  get: () => prioridade.value?.startsWith('Urgente') ?? false,
  set: (valor) => (prioridade.value = PRIORIDADE_POR_CHAVES[`${valor}-${importante.value}`]),
})
const importante = computed({
  get: () => ['Urgente_Importante', 'Importante_NaoUrgente'].includes(prioridade.value),
  set: (valor) => (prioridade.value = PRIORIDADE_POR_CHAVES[`${urgente.value}-${valor}`]),
})

// Abas da edição. "?aba=subtarefas" abre direto numa delas.
const ABAS = [
  { valor: 'detalhes', texto: 'Detalhes' },
  { valor: 'subtarefas', texto: 'Subtarefas' },
  { valor: 'historico', texto: 'Histórico' },
]
const aba = ref(ABAS.some((a) => a.valor === route.query.aba) ? route.query.aba : 'detalhes')
function trocarAba(valor) {
  aba.value = valor
}
// US13: começa com o lembrete padrão de 24 horas antes do prazo.
const lembreteMin = ref(LEMBRETE_PADRAO_MIN)
const lembretePersonalizado = ref(false)
const lembreteHoras = ref(null)
const lembreteMinutos = ref(null)

const lembretePersonalizadoTotal = computed(() => (lembreteHoras.value ?? 0) * 60 + (lembreteMinutos.value ?? 0))
const lembreteParaEnviar = computed(() => (lembretePersonalizado.value ? lembretePersonalizadoTotal.value : lembreteMin.value))

function selecionarLembretePadrao(valor) {
  lembretePersonalizado.value = false
  lembreteMin.value = valor
}

function ativarLembretePersonalizado() {
  lembretePersonalizado.value = true
  const base = lembreteMin.value ?? 60
  lembreteHoras.value = Math.floor(base / 60)
  lembreteMinutos.value = base % 60
}

const erro = ref('')
const salvando = ref(false)

// Modo edição (US05)
const tarefaOriginal = ref(null)
const carregandoTarefa = ref(false)
const prazoOriginal = ref({ dia: '', hora: '' })
const confirmandoExclusao = ref(false)
const excluindo = ref(false)

const prazoMudou = computed(
  () => !modoEdicao.value || prazo.value !== prazoOriginal.value.dia || hora.value !== prazoOriginal.value.hora,
)
const quantidadeSubtarefas = computed(() => tarefaOriginal.value?.subtarefasIds?.length ?? 0)
const avisoAtrasada = computed(
  () =>
    modoEdicao.value &&
    tarefaOriginal.value &&
    !['Concluida', 'Cancelada'].includes(tarefaOriginal.value.status) &&
    new Date(tarefaOriginal.value.prazo) < new Date(),
)
// Uma tarefa atrasada continua mostrando o dia original no campo de data.
const dataMinima = computed(() =>
  modoEdicao.value && prazoOriginal.value.dia && prazoOriginal.value.dia < hojeTexto ? prazoOriginal.value.dia : hojeTexto,
)

// Subtarefa: o prazo não passa do prazo da tarefa principal.
const prazoMaximo = computed(() => (tarefaPai.value ? dataTexto(new Date(tarefaPai.value.prazo)) : undefined))

const totalMinutos = computed(() => (horas.value ?? 0) * 60 + (minutos.value ?? 0))

function definirTempo(total) {
  horas.value = Math.floor(total / 60)
  minutos.value = total % 60
}

onMounted(async () => {
  if (modoEdicao.value) carregandoTarefa.value = true
  try {
    const [listaCategorias, tarefa] = await Promise.all([
      api('/categorias'),
      modoEdicao.value ? api(`/tarefas/${props.id}`) : null,
    ])
    categorias.value = listaCategorias
    if (tarefa) preencher(tarefa)

    // Subtarefa: busca a tarefa-pai para mostrar o nome dela (e, no cadastro, já usar a mesma categoria).
    const idPai = paiId.value ?? tarefa?.tarefaPaiId
    if (idPai) {
      tarefaPai.value = await api(`/tarefas/${idPai}`)
      if (!modoEdicao.value) categoriaId.value = tarefaPai.value.categoriaId
    }
  } catch (e) {
    erro.value = e.status === 404 ? 'Tarefa não encontrada.' : e.message
  } finally {
    carregandoCategorias.value = false
    carregandoTarefa.value = false
  }
})

// Coloca os dados da tarefa nos campos (modo edição).
function preencher(tarefa) {
  tarefaOriginal.value = tarefa
  const dataPrazo = new Date(tarefa.prazo)
  prazoOriginal.value = { dia: dataTexto(dataPrazo), hora: horaTexto(dataPrazo) }

  titulo.value = tarefa.titulo
  descricao.value = tarefa.descricao ?? ''
  categoriaId.value = tarefa.categoriaId
  prazo.value = prazoOriginal.value.dia
  hora.value = prazoOriginal.value.hora
  definirTempo(tarefa.estimativaMin)
  criticidade.value = tarefa.criticidade
  complexidade.value = tarefa.complexidade
  prioridade.value = tarefa.prioridade
  const valorLembrete = tarefa.lembreteMin ?? null
  const estaNasOpcoes = OPCOES_LEMBRETE.some((o) => o.valor === valorLembrete)
  if (estaNasOpcoes) {
    lembretePersonalizado.value = false
    lembreteMin.value = valorLembrete
  } else {
    lembretePersonalizado.value = true
    lembreteHoras.value = Math.floor(valorLembrete / 60)
    lembreteMinutos.value = valorLembrete % 60
  }
}

// Campo de hora: aceita só números e coloca os dois-pontos sozinho (1800 vira 18:00).
function formatarHora(evento) {
  hora.value = digitosParaHora(evento.target.value)
  evento.target.value = hora.value
}

// Junta o dia com a hora (ou 23:59, se a hora ficar em branco), no horário local.
// Na edição, se o dia e a hora não mudaram, devolve o prazo gravado sem mexer nos segundos.
// Subtarefa sem hora, no mesmo dia do prazo da tarefa principal, fica com a hora da principal.
function prazoParaEnviar() {
  if (!prazoMudou.value) return tarefaOriginal.value.prazo
  if (tarefaPai.value && !hora.value && prazo.value === prazoMaximo.value) return tarefaPai.value.prazo
  return new Date(`${prazo.value}T${hora.value || '23:59'}:00`).toISOString()
}

// Confere no navegador o que dá para conferir; o resto (regras da classe Tarefa) a API responde.
function conferir() {
  if (!titulo.value.trim()) return 'O título é obrigatório.'
  if (!categoriaId.value) return 'Escolha uma categoria.'
  if (!prazo.value) return 'O prazo é obrigatório.'
  if (prazoMudou.value && prazo.value < hojeTexto) return 'O prazo não pode ser uma data que já passou.'
  if (hora.value && !horaValida(hora.value)) return 'Hora inválida. Digite só os números, ex.: 1800 para 18:00.'
  if (tarefaPai.value && prazoMudou.value && new Date(prazoParaEnviar()) > new Date(tarefaPai.value.prazo))
    return `O prazo da subtarefa não pode passar do prazo da tarefa principal (${formatarPrazo(tarefaPai.value.prazo)}).`
  if (totalMinutos.value <= 0) return 'O tempo estimado é obrigatório.'
  if (!criticidade.value) return 'Informe a criticidade.'
  if (!complexidade.value) return 'Informe a complexidade.'
  if (!prioridade.value) return 'Informe a prioridade.'
  if (lembretePersonalizado.value) {
    if (lembretePersonalizadoTotal.value <= 0) return 'Informe a antecedência do lembrete.'
    if (lembretePersonalizadoTotal.value > 30 * 24 * 60) return 'O lembrete deve ser no máximo 30 dias antes do prazo.'
  }
  return ''
}

async function salvar() {
  erro.value = conferir()
  if (erro.value) {
    window.scrollTo({ top: 0, behavior: 'smooth' })
    return
  }

  salvando.value = true
  try {
    const tarefa = await api(modoEdicao.value ? `/tarefas/${props.id}` : '/tarefas', {
      metodo: modoEdicao.value ? 'PUT' : 'POST',
      corpo: {
        titulo: titulo.value.trim(),
        descricao: descricao.value.trim() || null,
        prazo: prazoParaEnviar(),
        estimativaMin: totalMinutos.value,
        categoriaId: categoriaId.value,
        criticidade: criticidade.value,
        complexidade: complexidade.value,
        prioridade: prioridade.value,
        tarefaPaiId: paiId.value,
        lembreteMin: lembreteParaEnviar.value,
      },
    })
    const resumo = modoEdicao.value ? 'Tarefa atualizada' : paiId.value ? 'Subtarefa cadastrada' : 'Tarefa cadastrada'
    toast.add({ severity: 'success', summary: resumo, detail: tarefa.titulo, life: 3000 })
    router.push(destinoVoltar.value)
  } catch (e) {
    erro.value = e.message
    window.scrollTo({ top: 0, behavior: 'smooth' })
  } finally {
    salvando.value = false
  }
}

async function excluir() {
  excluindo.value = true
  try {
    await api(`/tarefas/${props.id}`, { metodo: 'DELETE' })
    toast.add({ severity: 'success', summary: 'Tarefa excluída', detail: tarefaOriginal.value.titulo, life: 3000 })
    router.push(destinoVoltar.value)
  } catch (e) {
    confirmandoExclusao.value = false
    erro.value = e.message
    window.scrollTo({ top: 0, behavior: 'smooth' })
  } finally {
    excluindo.value = false
  }
}
</script>

<style scoped>
.topo {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.fechar {
  width: 44px;
  height: 44px;
  margin-left: -10px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--sgt-texto);
  text-decoration: none;
}

.fechar .pi {
  font-size: 18px;
}

h1 {
  margin: 0;
  font-size: 18px;
}

.espaco {
  width: 34px;
}

.formulario {
  display: flex;
  flex-direction: column;
  gap: 18px;
  margin-top: 10px;
  padding: 18px 16px;
  background: #fff;
  border: 1px solid var(--sgt-borda);
  border-radius: var(--sgt-raio);
  box-shadow: var(--sgt-sombra);
}

/* ---------- Abas da edição ---------- */
.abas {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  margin: 4px 0 6px;
  border-bottom: 1px solid var(--sgt-borda);
}

.aba {
  height: 44px;
  border: 0;
  border-bottom: 2px solid transparent;
  background: transparent;
  font: inherit;
  font-size: 14px;
  font-weight: 500;
  color: var(--sgt-texto-suave);
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
}

.aba.ativa {
  border-bottom-color: var(--sgt-azul);
  color: var(--sgt-texto);
  font-weight: 600;
}

.contador-aba {
  padding: 1px 6px;
  border-radius: 9px;
  background: #f2f4f7;
  font-size: 11px;
  font-weight: 600;
  color: #344054;
}

/* ---------- Prioridade com chaves ---------- */
.grupo-campos {
  margin: 0;
  padding: 0;
  border: 0;
  min-width: 0;
}

.grupo-campos > legend {
  padding: 0;
  margin-bottom: 6px;
}

.chave {
  display: flex;
  align-items: center;
  gap: 12px;
  min-height: 56px;
  padding: 10px 12px;
  border: 1px solid var(--sgt-borda);
  border-radius: 10px;
  cursor: pointer;
}

.textos-chave {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.titulo-chave {
  font-size: 14px;
  font-weight: 600;
}

.explicacao {
  margin-top: -4px;
}

.chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.chip {
  height: 38px;
  padding: 0 12px;
  border-radius: 999px;
  border: 1px solid #c9d1da;
  background: #fff;
  color: var(--sgt-texto);
  font-family: inherit;
  font-size: 14px;
  font-weight: 500;
  display: flex;
  align-items: center;
  gap: 6px;
  cursor: pointer;
}

.chip.selecionado {
  border-color: var(--sgt-azul);
  background: var(--sgt-azul);
  color: #fff;
}

.chip:focus-visible {
  outline: 2px solid var(--sgt-azul);
  outline-offset: 2px;
}

.prazo-hora {
  display: grid;
  grid-template-columns: 3fr 2fr;
  gap: 10px;
}

/* Mais específico que ".campo > label" do estilo.css, então não precisa de !important. */
.campo > label.rotulo-pequeno {
  font-size: 13px;
  font-weight: 500;
  color: var(--sgt-texto-suave);
}

.prazo-hora :deep(input) {
  height: 44px;
  width: 100%;
  font-family: inherit;
}

.atalhos {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.atalhos .chip {
  height: 34px;
}

.tempo {
  display: flex;
  align-items: center;
  gap: 10px;
}

.tempo :deep(.numero) {
  width: 80px;
}

/* SelectButton em grade, como os botões do protótipo. */
.grade {
  display: grid;
  gap: 6px;
}

.grade-4 {
  grid-template-columns: repeat(4, minmax(0, 1fr));
}

.grade-3 {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.grade-2 {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

.grade :deep(.p-togglebutton) {
  border-radius: 10px !important;
  min-height: 42px;
  padding: 0;
  background: #fff;
  border: 1px solid #c9d1da !important;
  color: var(--sgt-texto);
  font-weight: 600;
}

.grade :deep(.p-togglebutton-content) {
  width: 100%;
  height: 100%;
  justify-content: center;
  padding: 6px 8px;
  background: transparent !important;
  box-shadow: none !important;
  color: inherit !important;
  text-align: center;
}

.grade :deep(.p-togglebutton.p-togglebutton-checked) {
  background: var(--sgt-azul);
  border-color: var(--sgt-azul) !important;
  color: #fff;
}

.acoes {
  margin-top: 28px;
  display: grid;
  grid-template-columns: 1fr 2fr;
  gap: 10px;
}

.rodape {
  margin-top: 12px;
  text-align: center;
}

.subtarefa-de {
  margin: 4px 0 0;
  font-size: 14px;
  color: var(--sgt-texto-suave);
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 4px 6px;
}

.subtarefa-de a {
  font-weight: 600;
}

.bloco {
  margin-top: 14px;
}

.carregando {
  display: flex;
  justify-content: center;
  padding: 48px 0;
}

.excluir {
  margin-top: 16px;
  align-self: center;
}

.texto-dialogo {
  margin: 0 0 10px;
  line-height: 1.45;
}
</style>
