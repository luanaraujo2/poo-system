<!-- Minhas tarefas: cada usuário vê só as próprias (US02). Daqui sai para "Nova tarefa" (US03)
     e para editar uma tarefa tocando no cartão (US05). O menu (LayoutApp) leva às outras telas.
     Na ordem sugerida (US10) as abertas aparecem em grupos pelo prazo: Atrasadas, Hoje, Amanhã, Esta semana e Depois.
     A lista mostra só as tarefas principais; as subtarefas aparecem dentro delas (US06).
     O filtro separa as abertas das concluídas e canceladas (US07). -->
<template>
  <main class="tela tela-tarefas">
    <header class="cabecalho">
      <div class="titulos">
        <h1>Minhas tarefas</h1>
        <span class="hoje">{{ hojePorExtenso }}</span>
      </div>
      <Button label="Nova tarefa" icon="pi pi-plus" class="nova-topo" @click="router.push({ name: 'nova-tarefa' })" />
    </header>

    <!-- US09: alerta quando as tarefas abertas da semana passam do tempo livre. -->
    <section v-if="sobrecarga" class="resumo" aria-label="Resumo">
      <div class="cartao-sgt bloco-resumo">
        <span class="icone-resumo azul" aria-hidden="true"><i class="pi pi-list" /></span>
        <span class="rotulo-resumo">Abertas</span>
        <span class="numero-resumo">{{ quantidadeAbertas }}</span>
      </div>
      <div class="cartao-sgt bloco-resumo">
        <span :class="['icone-resumo', quantidadeAtrasadas > 0 ? 'vermelho-claro' : 'cinza']" aria-hidden="true"><i class="pi pi-exclamation-circle" /></span>
        <span class="rotulo-resumo">Atrasadas</span>
        <span :class="['numero-resumo', { vermelho: quantidadeAtrasadas > 0 }]">{{ quantidadeAtrasadas }}</span>
      </div>
      <div class="cartao-sgt bloco-resumo carga">
        <span class="linha-rotulo">
          <span :class="['icone-resumo', sobrecarga.sobrecargaMin > 0 ? 'laranja-claro' : 'verde-claro']" aria-hidden="true"><i class="pi pi-clock" /></span>
          <span class="rotulo-resumo">Carga da semana</span>
        </span>
        <span :class="['numero-resumo', { laranja: sobrecarga.sobrecargaMin > 0 }]">
          {{ formatarDuracao(sobrecarga.tempoEstimadoMin) }}
          <small>de {{ formatarDuracao(sobrecarga.tempoLivreMin) }} livres</small>
        </span>
        <div class="barra" aria-hidden="true">
          <div
            :class="['barra-cheia', { laranja: sobrecarga.sobrecargaMin > 0 }]"
            :style="{ width: porcentagemCarga + '%' }"
          />
        </div>
        <span v-if="sobrecarga.sobrecargaMin > 0" class="aviso-carga">
          {{ formatarDuracao(sobrecarga.sobrecargaMin) }} a mais que o tempo livre
        </span>
      </div>
    </section>
    <Message v-if="erroSobrecarga" severity="error" :closable="false">{{ erroSobrecarga }}</Message>

    <!-- US13: lembretes das tarefas com prazo chegando. -->
    <section v-if="lembretes.length" class="lembretes" aria-label="Lembretes">
      <div v-for="lembrete in lembretes" :key="lembrete.tarefaId" class="lembrete">
        <i class="pi pi-bell" aria-hidden="true" />
        <span class="texto-lembrete">
          <RouterLink :to="{ name: 'editar-tarefa', params: { id: lembrete.tarefaId } }">{{ lembrete.titulo }}</RouterLink>
          vence {{ quandoVence(lembrete.prazo) }}
        </span>
        <Button
          label="Dispensar"
          severity="secondary"
          text
          size="small"
          :loading="dispensando === lembrete.tarefaId"
          @click="dispensar(lembrete)"
        />
      </div>
    </section>

    <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>

    <div v-if="carregando" class="carregando" aria-live="polite">
      <div v-for="n in 3" :key="n" class="cartao-sgt esqueleto">
        <span class="barra-cinza larga" />
        <span class="barra-cinza" />
      </div>
    </div>

    <div v-if="!carregando && principais.length" class="controles">
      <SelectButton
        v-model="filtro"
        :options="FILTROS"
        option-label="texto"
        option-value="valor"
        :allow-empty="false"
        aria-label="Filtrar tarefas por status"
        class="filtro"
      />
      <SelectButton
        v-model="modoOrdem"
        :options="MODOS_ORDEM"
        option-label="texto"
        option-value="valor"
        :allow-empty="false"
        aria-label="Ordenar tarefas"
        class="seletor-ordem"
      />
    </div>
    <p v-if="!carregando && modoOrdem === 'manual' && visiveis.length" class="dica dica-manual">
      Use as setas para mudar a ordem. As atrasadas ficam sempre no topo. A ordem fica salva neste navegador.
    </p>

    <section v-if="!carregando && principais.length === 0 && !erro" class="vazio cartao-sgt">
      <span class="icone-vazio"><i class="pi pi-list" /></span>
      <span class="vazio-titulo">Nenhuma tarefa por aqui</span>
      <span class="dica">Cadastre o que você precisa fazer. O SGT sugere a ordem e monta sua semana.</span>
      <Button label="Criar primeira tarefa" icon="pi pi-plus" @click="router.push({ name: 'nova-tarefa' })" />
    </section>

    <section v-else-if="!carregando && visiveis.length === 0 && !erro" class="vazio cartao-sgt">
      <span class="icone-vazio"><i class="pi pi-check-square" /></span>
      <span class="vazio-titulo">{{ FILTROS.find((f) => f.valor === filtro).vazio }}</span>
    </section>

    <template v-else-if="!carregando">
      <section v-for="grupo in grupos" :key="grupo.chave" class="grupo" :aria-label="grupo.titulo || 'Tarefas'">
        <h2 v-if="grupo.titulo" :class="['titulo-grupo', grupo.chave]">
          {{ grupo.titulo }} <span class="contagem">{{ grupo.itens.length }}</span>
        </h2>
        <!-- TransitionGroup anima o cartão que entra, sai ou muda de lugar (ex.: ao concluir ou usar as setas). -->
        <TransitionGroup tag="ul" name="cartao-lista" class="lista">
          <li v-for="tarefa in grupo.itens" :key="tarefa.id" :class="['cartao-sgt', 'cartao', { atrasada: estaAtrasada(tarefa) }]">
            <RouterLink :to="{ name: 'editar-tarefa', params: { id: tarefa.id } }" class="link-cartao">
              <span class="linha-titulo">
                <span class="titulo">{{ tarefa.titulo }}</span>
                <span class="pontos" :title="`Pontuação ${pontuacao(tarefa)} de 100`">{{ pontuacao(tarefa) }}<small>pts</small></span>
              </span>
              <span class="detalhes">
                <span class="detalhe">
                  <span class="ponto-cor" :style="{ background: corDaCategoria(tarefa.categoriaId) }" />
                  {{ tarefa.categoria }}
                </span>
                <span :class="['detalhe', { 'prazo-atrasado': estaAtrasada(tarefa) }]">
                  {{ estaAtrasada(tarefa) ? 'Venceu ' : '' }}{{ formatarPrazoCurto(tarefa.prazo) }}
                </span>
                <span class="detalhe">{{ formatarDuracao(tarefa.estimativaMin) }}</span>
                <Tag :value="STATUS[tarefa.status] ?? tarefa.status" :severity="corDoStatus(tarefa.status)" />
              </span>
            </RouterLink>
            <div v-if="acaoDoCartao(tarefa) || tarefa.subtarefasIds.length || modoOrdem === 'manual'" class="rodape-cartao">
              <span class="dica">
                <template v-if="tarefa.subtarefasIds.length">
                  {{ tarefa.subtarefasConcluidas }} de {{ tarefa.subtarefasIds.length }} subtarefas
                </template>
              </span>
              <div class="acoes-cartao">
                <template v-if="modoOrdem === 'manual'">
                  <Button
                    icon="pi pi-arrow-up"
                    severity="secondary"
                    outlined
                    size="small"
                    :disabled="!podeMover(tarefa, -1)"
                    :aria-label="`Mover ${tarefa.titulo} para cima`"
                    @click="mover(tarefa, -1)"
                  />
                  <Button
                    icon="pi pi-arrow-down"
                    severity="secondary"
                    outlined
                    size="small"
                    :disabled="!podeMover(tarefa, 1)"
                    :aria-label="`Mover ${tarefa.titulo} para baixo`"
                    @click="mover(tarefa, 1)"
                  />
                </template>
                <Button
                  v-else-if="acaoDoCartao(tarefa) === 'comecar'"
                  label="Começar"
                  icon="pi pi-play"
                  severity="secondary"
                  outlined
                  size="small"
                  :loading="comecando === tarefa.id"
                  @click="comecar(tarefa)"
                />
                <Button
                  v-else-if="acaoDoCartao(tarefa) === 'concluir'"
                  label="Concluir"
                  icon="pi pi-check"
                  size="small"
                  outlined
                  @click="abrirConcluir(tarefa)"
                />
              </div>
            </div>
          </li>
        </TransitionGroup>
      </section>
    </template>

    <ConcluirTarefa v-model:visivel="concluindo" :tarefa="tarefaConcluindo" @concluida="aoConcluir" />

    <RouterLink :to="{ name: 'nova-tarefa' }" class="botao-flutuante" aria-label="Nova tarefa">
      <i class="pi pi-plus" aria-hidden="true" />
    </RouterLink>
  </main>
</template>

<script setup>
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import Message from 'primevue/message'
import SelectButton from 'primevue/selectbutton'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'

import { api } from '../servicos/api'
import { sessao } from '../servicos/sessao'
import { STATUS, corDoStatus, formatarDuracao, formatarPrazo } from '../constantes'
import ConcluirTarefa from '../components/ConcluirTarefa.vue'
import { estaAtrasada, moverNaOrdem, ordenarTarefas, pontuacao } from '../servicos/ordemTarefas'

const router = useRouter()
const toast = useToast()

const tarefas = ref([])
const categorias = ref([])
const carregando = ref(true)
const erro = ref('')
const sobrecarga = ref(null)
const erroSobrecarga = ref('')
const idUsuario = sessao.usuario?.id ?? 'usuario'
const CHAVE_ORDEM = `sgt.ordemTarefas.${idUsuario}`
const CHAVE_MODO_ORDEM = `sgt.modoOrdemTarefas.${idUsuario}`
const modoOrdem = ref(lerModoOrdem())
const ordemManual = ref(lerOrdemManual())

const hojePorExtenso = computed(() => {
  const texto = new Date().toLocaleDateString('pt-BR', { weekday: 'long', day: 'numeric', month: 'long' })
  return texto.charAt(0).toUpperCase() + texto.slice(1)
})

// US07: filtro por status. "Abertas" (pendentes e em andamento) é o padrão.
const FILTROS = [
  { valor: 'abertas', texto: 'Abertas', status: ['Pendente', 'EmAndamento'], vazio: 'Nenhuma tarefa aberta' },
  { valor: 'concluidas', texto: 'Concluídas', status: ['Concluida'], vazio: 'Nenhuma tarefa concluída' },
  { valor: 'canceladas', texto: 'Canceladas', status: ['Cancelada'], vazio: 'Nenhuma tarefa cancelada' },
  { valor: 'todas', texto: 'Todas', status: null, vazio: 'Nenhuma tarefa' },
]
const filtro = ref('abertas')
const MODOS_ORDEM = [
  { valor: 'sugestao', texto: 'Sugestão' },
  { valor: 'manual', texto: 'Manual' },
]

// US06: só as tarefas principais; as subtarefas ficam dentro da tela de cada uma.
const principais = computed(() => tarefas.value.filter((t) => t.tarefaPaiId === null))
const visiveis = computed(() => {
  const status = FILTROS.find((f) => f.valor === filtro.value).status
  const filtradas = status ? principais.value.filter((t) => status.includes(t.status)) : principais.value
  return ordenarTarefas(filtradas, { modo: modoOrdem.value, ordemManual: ordemManual.value })
})

function lerOrdemManual() {
  try {
    const salva = JSON.parse(localStorage.getItem(CHAVE_ORDEM) ?? '[]')
    return Array.isArray(salva) ? salva.filter(Number.isInteger) : []
  } catch {
    return []
  }
}

function lerModoOrdem() {
  try {
    return localStorage.getItem(CHAVE_MODO_ORDEM) === 'manual' ? 'manual' : 'sugestao'
  } catch {
    return 'sugestao'
  }
}

watch(modoOrdem, (modo) => {
  try {
    localStorage.setItem(CHAVE_MODO_ORDEM, modo)
  } catch {
    // O modo escolhido continua valendo até sair desta tela.
  }
})

function salvarOrdemManual() {
  try {
    localStorage.setItem(CHAVE_ORDEM, JSON.stringify(ordemManual.value))
  } catch {
    // A ordenação manual continua valendo até sair desta tela.
  }
}

function podeMover(tarefa, direcao) {
  const indice = visiveis.value.findIndex((item) => item.id === tarefa.id)
  const vizinha = visiveis.value[indice + direcao]
  return Boolean(vizinha && estaAtrasada(vizinha) === estaAtrasada(tarefa))
}

function mover(tarefa, direcao) {
  if (!podeMover(tarefa, direcao)) return
  const indice = visiveis.value.findIndex((item) => item.id === tarefa.id)
  const vizinha = visiveis.value[indice + direcao]
  ordemManual.value = moverNaOrdem(ordemManual.value, tarefa.id, vizinha.id)
  salvarOrdemManual()
}

function corDaCategoria(id) {
  return categorias.value.find((c) => c.id === id)?.cor ?? '#9aa6b2'
}

// ---------- Resumo do topo ----------
const ABERTAS = ['Pendente', 'EmAndamento']
const quantidadeAbertas = computed(() => principais.value.filter((t) => ABERTAS.includes(t.status)).length)
const quantidadeAtrasadas = computed(() => principais.value.filter((t) => estaAtrasada(t)).length)
const porcentagemCarga = computed(() => {
  const s = sobrecarga.value
  if (!s || s.tempoLivreMin <= 0) return s?.tempoEstimadoMin > 0 ? 100 : 0
  return Math.min(100, Math.round((s.tempoEstimadoMin / s.tempoLivreMin) * 100))
})

// ---------- Grupos pelo prazo ----------
function inicioDoDia(data) {
  const d = new Date(data)
  d.setHours(0, 0, 0, 0)
  return d
}

// A semana vai de segunda a domingo, a mesma do planejamento (US11).
function fimDaSemana(hoje) {
  const fim = inicioDoDia(hoje)
  const diasAteDomingo = (7 - fim.getDay()) % 7
  fim.setDate(fim.getDate() + diasAteDomingo + 1)
  return fim
}

function grupoDoPrazo(tarefa) {
  if (estaAtrasada(tarefa)) return 'atrasadas'
  const hoje = inicioDoDia(new Date())
  const dia = inicioDoDia(tarefa.prazo)
  const diferencaDias = Math.round((dia - hoje) / 86400000)
  if (diferencaDias <= 0) return 'hoje'
  if (diferencaDias === 1) return 'amanha'
  if (dia < fimDaSemana(hoje)) return 'semana'
  return 'depois'
}

const TITULOS_GRUPO = {
  atrasadas: 'Atrasadas',
  hoje: 'Hoje',
  amanha: 'Amanhã',
  semana: 'Esta semana',
  depois: 'Depois',
  noPrazo: 'No prazo',
}

// Sugestão + Abertas: grupos pelo prazo. Manual: só "Atrasadas" e "No prazo" (as setas não cruzam os dois).
// Nos outros filtros a lista vem inteira, sem grupos. Dentro de cada grupo a ordem é a de "visiveis".
const grupos = computed(() => {
  if (filtro.value !== 'abertas') return [{ chave: 'todas', titulo: '', itens: visiveis.value }]
  const chaveDe = modoOrdem.value === 'manual' ? (t) => (estaAtrasada(t) ? 'atrasadas' : 'noPrazo') : grupoDoPrazo
  const mapa = new Map()
  for (const tarefa of visiveis.value) {
    const chave = chaveDe(tarefa)
    if (!mapa.has(chave)) mapa.set(chave, [])
    mapa.get(chave).push(tarefa)
  }
  const ordem = ['atrasadas', 'hoje', 'amanha', 'semana', 'depois', 'noPrazo']
  return ordem.filter((c) => mapa.has(c)).map((c) => ({ chave: c, titulo: TITULOS_GRUPO[c], itens: mapa.get(c) }))
})

function formatarPrazoCurto(iso) {
  const data = new Date(iso)
  const grupo = grupoDoPrazo({ prazo: iso, status: 'Pendente' })
  const hora = data.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })
  if (grupo === 'hoje') return `hoje, ${hora}`
  if (grupo === 'amanha') return `amanhã, ${hora}`
  const dia = data.toLocaleDateString('pt-BR', { weekday: 'short', day: '2-digit', month: '2-digit' }).replace('.', '')
  return `${dia}, ${hora}`
}

// ---------- Botões do cartão (US07) ----------
const comecando = ref(null)
const concluindo = ref(false)
const tarefaConcluindo = ref(null)

function acaoDoCartao(tarefa) {
  if (tarefa.status === 'Pendente') return 'comecar'
  // Subtarefa cancelada não segura a conclusão (só as pendentes e em andamento).
  if (tarefa.status === 'EmAndamento' && tarefa.subtarefasAbertas === 0) return 'concluir'
  return null
}

function trocarNaLista(tarefaAtualizada) {
  tarefas.value = tarefas.value.map((t) => (t.id === tarefaAtualizada.id ? tarefaAtualizada : t))
}

async function comecar(tarefa) {
  comecando.value = tarefa.id
  try {
    const atualizada = await api(`/tarefas/${tarefa.id}/status`, { metodo: 'PATCH', corpo: { status: 'EmAndamento' } })
    trocarNaLista(atualizada)
    toast.add({ severity: 'success', summary: 'Em andamento', detail: atualizada.titulo, life: 3000 })
  } catch (e) {
    toast.add({ severity: 'error', summary: 'Não deu para começar', detail: e.message, life: 5000 })
  } finally {
    comecando.value = null
  }
}

function abrirConcluir(tarefa) {
  tarefaConcluindo.value = tarefa
  concluindo.value = true
}

function aoConcluir(atualizada) {
  trocarNaLista(atualizada)
  // Tarefa concluída não recebe lembrete (US13).
  lembretes.value = lembretes.value.filter((l) => l.tarefaId !== atualizada.id)
  toast.add({
    severity: 'success',
    summary: 'Tarefa concluída',
    detail: `${atualizada.titulo} · ${formatarDuracao(atualizada.tempoRealMin)} registrados`,
    life: 4000,
  })
}

// US13: os lembretes são conferidos ao abrir a tela e a cada minuto.
// Um lembrete que aparece com a tela aberta também vira um aviso (toast).
const lembretes = ref([])
const dispensando = ref(null)
let temporizadorLembretes = null

async function carregarLembretes() {
  try {
    const novos = await api('/tarefas/lembretes')
    const jaMostrados = new Set(lembretes.value.map((l) => l.tarefaId))
    if (temporizadorLembretes) {
      for (const lembrete of novos.filter((l) => !jaMostrados.has(l.tarefaId))) {
        toast.add({ severity: 'info', summary: 'Lembrete', detail: `${lembrete.titulo} vence ${quandoVence(lembrete.prazo)}.`, life: 8000 })
      }
    }
    lembretes.value = novos
  } catch {
    // Sem lembretes nesta conferência; tenta de novo no próximo minuto.
  }
}

async function dispensar(lembrete) {
  dispensando.value = lembrete.tarefaId
  try {
    await api(`/tarefas/${lembrete.tarefaId}/lembrete/dispensar`, { metodo: 'POST' })
    lembretes.value = lembretes.value.filter((l) => l.tarefaId !== lembrete.tarefaId)
  } catch (e) {
    toast.add({ severity: 'error', summary: 'Lembrete', detail: e.message, life: 4000 })
  } finally {
    dispensando.value = null
  }
}

function quandoVence(prazo) {
  const minutos = Math.max(0, Math.round((new Date(prazo) - new Date()) / 60000))
  if (minutos < 1) return 'em menos de 1min'
  if (minutos < 24 * 60) return `em ${formatarDuracao(minutos)}`
  return `em ${formatarPrazo(prazo)}`
}

onUnmounted(() => clearInterval(temporizadorLembretes))

onMounted(async () => {
  let tarefasCarregadas = false
  try {
    ;[tarefas.value, categorias.value] = await Promise.all([api('/tarefas'), api('/categorias')])
    tarefasCarregadas = true
  } catch (e) {
    erro.value = e.message
  } finally {
    carregando.value = false
  }

  if (tarefasCarregadas) {
    const idsAtuais = new Set(principais.value.map((t) => t.id))
    const ordemAtual = ordemManual.value.filter((id) => idsAtuais.has(id))
    for (const tarefa of [...principais.value].sort((a, b) => pontuacao(b) - pontuacao(a))) {
      if (!ordemAtual.includes(tarefa.id)) ordemAtual.push(tarefa.id)
    }
    ordemManual.value = ordemAtual
    salvarOrdemManual()
  }

  try {
    sobrecarga.value = await api('/tarefas/sobrecarga-semana')
  } catch (e) {
    erroSobrecarga.value = e.message
  }

  await carregarLembretes()
  temporizadorLembretes = setInterval(carregarLembretes, 60000)
})
</script>

<style scoped>
.tela-tarefas {
  gap: 14px;
}

.cabecalho {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 12px;
}

.titulos {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

h1 {
  margin: 0;
}

.hoje {
  font-size: 14px;
  color: var(--sgt-texto-suave);
}

/* No celular, "Nova tarefa" é o botão redondo; no computador, o botão do topo. */
.nova-topo {
  display: none;
}

.botao-flutuante:hover {
  transform: translateY(-2px);
  box-shadow: 0 10px 20px rgba(16, 24, 40, 0.25);
}

.botao-flutuante {
  transition:
    transform var(--sgt-transicao),
    box-shadow var(--sgt-transicao);
  position: fixed;
  right: 16px;
  bottom: calc(var(--sgt-altura-menu) + 16px);
  z-index: 15;
  width: 56px;
  height: 56px;
  border-radius: 28px;
  background: linear-gradient(135deg, #3a73cf 0%, var(--sgt-azul) 60%);
  color: #fff;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 20px;
  text-decoration: none;
  box-shadow: 0 6px 16px rgba(16, 24, 40, 0.22);
}

@media (min-width: 960px) {
  .nova-topo {
    display: inline-flex;
  }

  .botao-flutuante {
    display: none;
  }
}

/* ---------- Resumo ---------- */
.resumo {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
}

.bloco-resumo {
  display: flex;
  flex-direction: column;
  gap: 2px;
  padding: 10px 12px;
  min-width: 0;
}

.carga {
  grid-column: 1 / -1;
  gap: 6px;
}

@media (min-width: 600px) {
  .resumo {
    grid-template-columns: 1fr 1fr 2fr;
  }

  .carga {
    grid-column: auto;
  }
}

.icone-resumo {
  width: 28px;
  height: 28px;
  border-radius: 8px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 13px;
  margin-bottom: 4px;
}

.linha-rotulo {
  display: flex;
  align-items: center;
  gap: 8px;
}

.linha-rotulo .icone-resumo {
  margin-bottom: 0;
}

.icone-resumo.azul {
  background: var(--sgt-azul-claro);
  color: var(--sgt-azul);
}

.icone-resumo.cinza {
  background: #f2f4f7;
  color: var(--sgt-texto-suave);
}

.icone-resumo.vermelho-claro {
  background: #fef3f2;
  color: var(--sgt-vermelho);
}

.icone-resumo.laranja-claro {
  background: #fffaeb;
  color: #b54708;
}

.icone-resumo.verde-claro {
  background: #ecfdf3;
  color: #067647;
}

.rotulo-resumo {
  font-size: 12px;
  font-weight: 500;
  color: var(--sgt-texto-suave);
}

.numero-resumo {
  font-size: 22px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.numero-resumo small {
  font-size: 13px;
  font-weight: 500;
  color: var(--sgt-texto-suave);
}

.vermelho {
  color: var(--sgt-vermelho);
}

.laranja {
  color: #b54708;
}

.barra {
  height: 6px;
  border-radius: 3px;
  background: #f2f4f7;
  overflow: hidden;
}

.barra-cheia {
  height: 6px;
  background: var(--sgt-azul);
}

.barra-cheia.laranja {
  background: #f79009;
}

.aviso-carga {
  font-size: 12px;
  color: #b54708;
}

/* ---------- Lembretes ---------- */
.lembretes {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.lembrete {
  box-shadow: var(--sgt-sombra);
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 6px 6px 6px 12px;
  background: #fffaeb;
  border: 1px solid #fedf89;
  border-radius: 10px;
  color: #7a2e0e;
  font-size: 14px;
}

.texto-lembrete {
  flex: 1;
  min-width: 0;
}

.texto-lembrete a {
  font-weight: 600;
  color: inherit;
}

/* ---------- Controles ---------- */
.controles {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.filtro {
  flex: 1 1 280px;
  display: grid;
  grid-template-columns: repeat(4, 1fr);
}

.seletor-ordem {
  flex: 0 1 220px;
  display: grid;
  grid-template-columns: repeat(2, 1fr);
}

.filtro :deep(.p-togglebutton),
.seletor-ordem :deep(.p-togglebutton) {
  font-size: 13px;
  padding-left: 4px;
  padding-right: 4px;
}

.dica-manual {
  margin: -4px 0 0;
}

/* ---------- Carregando e vazio ---------- */
.carregando {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.esqueleto {
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding: 16px;
}

.barra-cinza {
  display: block;
  width: 60%;
  height: 12px;
  border-radius: 6px;
  background: #eaecf0;
}

.barra-cinza.larga {
  width: 85%;
  height: 14px;
}

.vazio {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 10px;
  padding: 32px 20px;
  text-align: center;
}

.icone-vazio {
  width: 64px;
  height: 64px;
  border-radius: 32px;
  background: var(--sgt-azul-claro);
  color: var(--sgt-azul);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 26px;
}

.vazio-titulo {
  font-size: 17px;
  font-weight: 700;
}

/* ---------- Grupos e cartões ---------- */
.grupo {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.titulo-grupo {
  display: flex;
  align-items: center;
  gap: 8px;
  margin: 6px 0 0;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
  color: var(--sgt-texto-suave);
}

.titulo-grupo::after {
  content: '';
  flex: 1;
  height: 1px;
  background: var(--sgt-borda);
}

.titulo-grupo.atrasadas {
  color: var(--sgt-vermelho);
}

.contagem {
  font-weight: 500;
  color: var(--sgt-texto-fraco);
}

.lista {
  position: relative;
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.cartao {
  display: flex;
  flex-direction: column;
  transition:
    box-shadow var(--sgt-transicao),
    transform var(--sgt-transicao),
    border-color var(--sgt-transicao);
}

.cartao:hover {
  border-color: var(--sgt-borda-forte);
  box-shadow: var(--sgt-sombra-alta);
  transform: translateY(-1px);
}

/* Animação dos cartões da lista. */
.cartao-lista-move,
.cartao-lista-enter-active,
.cartao-lista-leave-active {
  transition:
    opacity 220ms ease,
    transform 220ms ease;
}

.cartao-lista-enter-from,
.cartao-lista-leave-to {
  opacity: 0;
  transform: translateX(-12px);
}

.cartao-lista-leave-active {
  position: absolute;
  width: 100%;
}

.cartao.atrasada {
  border-left: 3px solid #d92d20;
}

.link-cartao {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 12px 14px;
  color: var(--sgt-texto);
  text-decoration: none;
  border-radius: var(--sgt-raio);
}

.link-cartao:hover .titulo {
  color: var(--sgt-azul-escuro);
}

.linha-titulo {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 10px;
}

.titulo {
  font-size: 15px;
  font-weight: 600;
  line-height: 1.3;
}

.pontos {
  flex: none;
  display: inline-flex;
  align-items: baseline;
  gap: 2px;
  padding: 2px 8px;
  border-radius: 999px;
  background: #f2f4f7;
  font-size: 13px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  color: #344054;
}

.pontos small {
  font-size: 10px;
  font-weight: 600;
  color: var(--sgt-texto-suave);
}

.atrasada .pontos {
  background: #fef3f2;
  color: var(--sgt-vermelho);
}

.detalhes {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px 10px;
  font-size: 12px;
  color: var(--sgt-texto-suave);
}

.detalhe {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.detalhe + .detalhe::before {
  content: '·';
  margin-right: 4px;
  color: var(--sgt-texto-fraco);
}

.prazo-atrasado {
  color: var(--sgt-vermelho);
  font-weight: 600;
}

.detalhes :deep(.p-tag) {
  font-size: 11px;
  padding: 2px 8px;
}

.rodape-cartao {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 0 14px 12px;
}

.acoes-cartao {
  display: flex;
  gap: 6px;
}

/* Em tela larga o botão do cartão fica à direita, na mesma linha. */
@media (min-width: 700px) {
  .cartao {
    flex-direction: row;
    align-items: center;
  }

  .link-cartao {
    flex: 1;
    min-width: 0;
  }

  .rodape-cartao {
    flex-direction: column;
    align-items: flex-end;
    justify-content: center;
    padding: 12px 14px 12px 0;
  }

  .rodape-cartao .dica:empty {
    display: none;
  }
}
</style>
