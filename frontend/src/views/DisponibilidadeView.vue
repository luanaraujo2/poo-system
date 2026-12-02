<!-- US08 - Cadastro dos blocos semanais de disponibilidade do usuário. -->
<template>
  <main class="tela">
    <header class="topo">
      <h1>Disponibilidade</h1>
    </header>

    <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>
    <div v-if="carregando" class="carregando"><ProgressSpinner style="width: 40px; height: 40px" stroke-width="4" /></div>

    <template v-else>
      <p class="dica">Cadastre os períodos em que você costuma ter tempo livre em cada dia da semana.</p>
      <Message v-if="erroEdicao" severity="error" :closable="false" class="aviso-lista">{{ erroEdicao }}</Message>
      <ul v-if="blocos.length" class="lista">
        <li v-for="bloco in blocos" :key="bloco.id" class="item">
          <template v-if="editando?.id === bloco.id">
            <div class="campos-edicao">
              <Select v-model="editando.diaSemana" :options="DIAS" option-label="label" option-value="value" aria-label="Dia da semana" />
              <InputText
                :model-value="editando.horaInicio"
                inputmode="numeric"
                maxlength="5"
                placeholder="09:00"
                autocomplete="off"
                aria-label="Hora de início"
                @input="(e) => formatarHoraCampo(e, editando, 'horaInicio')"
              />
              <span>até</span>
              <InputText
                :model-value="editando.horaFim"
                inputmode="numeric"
                maxlength="5"
                placeholder="12:00"
                autocomplete="off"
                aria-label="Hora de fim"
                @input="(e) => formatarHoraCampo(e, editando, 'horaFim')"
              />
            </div>
            <Button icon="pi pi-check" text rounded aria-label="Salvar alteração" :loading="salvando" @click="salvarEdicao" />
            <Button icon="pi pi-times" severity="secondary" text rounded aria-label="Cancelar" @click="cancelarEdicao" />
          </template>
          <template v-else>
            <div class="texto">
              <span class="nome">{{ nomeDia(bloco.diaSemana) }}</span>
              <span class="dica">{{ hora(bloco.horaInicio) }} – {{ hora(bloco.horaFim) }}</span>
            </div>
            <Button icon="pi pi-pencil" severity="secondary" text rounded :aria-label="`Editar bloco de ${nomeDia(bloco.diaSemana)}`" @click="iniciarEdicao(bloco)" />
            <Button icon="pi pi-trash" severity="danger" text rounded :aria-label="`Excluir bloco de ${nomeDia(bloco.diaSemana)}`" :loading="excluindo === bloco.id" @click="pedirExclusao(bloco)" />
          </template>
        </li>
      </ul>
      <section v-else class="vazio"><i class="pi pi-clock" /><span class="vazio-titulo">Nenhum horário cadastrado</span><span class="dica">Adicione seu primeiro bloco de tempo livre.</span></section>

      <section class="grupo">
        <h2>Novo bloco</h2>
        <form class="formulario" @submit.prevent="criar">
          <Message v-if="erroFormulario" severity="error" :closable="false">{{ erroFormulario }}</Message>
          <div class="campo">
            <label for="dia-disponibilidade">Dia da semana</label>
            <Select v-model="novo.diaSemana" input-id="dia-disponibilidade" :options="DIAS" option-label="label" option-value="value" placeholder="Selecione o dia" fluid />
          </div>
          <div class="horarios">
            <div class="campo">
              <label for="inicio-disponibilidade">Hora de início</label>
              <InputText
                id="inicio-disponibilidade"
                :model-value="novo.horaInicio"
                inputmode="numeric"
                maxlength="5"
                placeholder="ex.: 09:00"
                autocomplete="off"
                fluid
                @input="(e) => formatarHoraCampo(e, novo, 'horaInicio')"
              />
            </div>
            <div class="campo">
              <label for="fim-disponibilidade">Hora de fim</label>
              <InputText
                id="fim-disponibilidade"
                :model-value="novo.horaFim"
                inputmode="numeric"
                maxlength="5"
                placeholder="ex.: 12:00"
                autocomplete="off"
                fluid
                @input="(e) => formatarHoraCampo(e, novo, 'horaFim')"
              />
            </div>
          </div>
          <span class="dica">Formato 24h (digite só os números, ex.: 0900 para 09:00).</span>
          <Button type="submit" label="Adicionar bloco" icon="pi pi-plus" :loading="salvando" fluid />
        </form>
      </section>
    </template>

    <!-- Excluir um bloco pede confirmação, como excluir uma tarefa. -->
    <Dialog
      :visible="paraExcluir !== null"
      modal
      header="Excluir bloco?"
      :style="{ width: 'min(92vw, 400px)' }"
      :draggable="false"
      @update:visible="(aberto) => { if (!aberto) paraExcluir = null }"
    >
      <p class="texto-dialogo">
        O bloco de <strong>{{ nomeDia(paraExcluir?.diaSemana) }}, {{ hora(paraExcluir?.horaInicio) }} – {{ hora(paraExcluir?.horaFim) }}</strong>
        será excluído. As tarefas planejadas nele voltam para "Sem espaço" no planejamento da semana.
      </p>
      <template #footer>
        <Button label="Cancelar" severity="secondary" outlined @click="paraExcluir = null" />
        <Button label="Excluir" severity="danger" :loading="excluindo !== null" @click="excluir(paraExcluir)" />
      </template>
    </Dialog>
  </main>
</template>

<script setup>
import { onMounted, ref } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import ProgressSpinner from 'primevue/progressspinner'
import Select from 'primevue/select'
import { api } from '../servicos/api'
import { digitosParaHora, horaValida } from '../servicos/datas'

const DIAS = [
  { value: 'Segunda', label: 'Segunda-feira' }, { value: 'Terca', label: 'Terça-feira' },
  { value: 'Quarta', label: 'Quarta-feira' }, { value: 'Quinta', label: 'Quinta-feira' },
  { value: 'Sexta', label: 'Sexta-feira' }, { value: 'Sabado', label: 'Sábado' },
  { value: 'Domingo', label: 'Domingo' },
]
const blocos = ref([])
const carregando = ref(true)
const salvando = ref(false)
const excluindo = ref(null)
const paraExcluir = ref(null)
const erro = ref('')
const erroEdicao = ref('')
const erroFormulario = ref('')
const editando = ref(null)
const novo = ref({ diaSemana: null, horaInicio: '', horaFim: '' })

const nomeDia = (valor) => DIAS.find((dia) => dia.value === valor)?.label ?? valor
const hora = (valor) => valor?.slice(0, 5) ?? ''
const horarioJson = (valor) => `${valor}:00`

// Campo de hora: aceita só números e coloca os dois-pontos sozinho (0900 vira 09:00).
function formatarHoraCampo(evento, alvo, campo) {
  const formatado = digitosParaHora(evento.target.value)
  alvo[campo] = formatado
  evento.target.value = formatado
}

// De segunda a domingo e, no mesmo dia, pela hora de início.
const ordemDia = (valor) => DIAS.findIndex((dia) => dia.value === valor)
function ordenar(lista) {
  return [...lista].sort((a, b) => ordemDia(a.diaSemana) - ordemDia(b.diaSemana) || a.horaInicio.localeCompare(b.horaInicio))
}

async function carregar() {
  try { blocos.value = ordenar(await api('/disponibilidades')) } catch (e) { erro.value = e.message } finally { carregando.value = false }
}

function validarHorario(inicio, fim) {
  if (!inicio || !fim) return 'Informe a hora de início e a hora de fim.'
  if (!horaValida(inicio) || !horaValida(fim)) return 'Hora inválida. Use o formato 24h, ex.: 09:00 até 12:00.'
  if (fim <= inicio) return 'A hora de fim deve ser maior que a hora de início.'
  return ''
}

function corpo(diaSemana, horaInicio, horaFim) {
  return { diaSemana, horaInicio: horarioJson(horaInicio), horaFim: horarioJson(horaFim) }
}

async function criar() {
  erroFormulario.value = validarHorario(novo.value.horaInicio, novo.value.horaFim)
  if (!novo.value.diaSemana) erroFormulario.value ||= 'Selecione um dia da semana.'
  if (erroFormulario.value) return
  salvando.value = true
  try {
    const criado = await api('/disponibilidades', { metodo: 'POST', corpo: corpo(novo.value.diaSemana, novo.value.horaInicio, novo.value.horaFim) })
    blocos.value = ordenar([...blocos.value, criado])
    novo.value = { diaSemana: null, horaInicio: '', horaFim: '' }
    erroFormulario.value = ''
  } catch (e) { erroFormulario.value = e.message } finally { salvando.value = false }
}

function iniciarEdicao(bloco) {
  editando.value = { ...bloco, horaInicio: hora(bloco.horaInicio), horaFim: hora(bloco.horaFim) }
  erroEdicao.value = ''
}

function cancelarEdicao() {
  editando.value = null
  erroEdicao.value = ''
}

async function salvarEdicao() {
  const atual = editando.value
  erroEdicao.value = validarHorario(atual.horaInicio, atual.horaFim)
  if (erroEdicao.value) return
  salvando.value = true
  try {
    const salvo = await api(`/disponibilidades/${atual.id}`, { metodo: 'PUT', corpo: corpo(atual.diaSemana, atual.horaInicio, atual.horaFim) })
    blocos.value = ordenar(blocos.value.map((bloco) => bloco.id === salvo.id ? salvo : bloco))
    editando.value = null
    erroEdicao.value = ''
  } catch (e) { erroEdicao.value = e.message } finally { salvando.value = false }
}

function pedirExclusao(bloco) {
  paraExcluir.value = bloco
}

async function excluir(bloco) {
  excluindo.value = bloco.id
  try {
    await api(`/disponibilidades/${bloco.id}`, { metodo: 'DELETE' })
    blocos.value = blocos.value.filter((item) => item.id !== bloco.id)
  } catch (e) { erro.value = e.message } finally {
    excluindo.value = null
    paraExcluir.value = null
  }
}

onMounted(carregar)
</script>

<style scoped>
.topo { display: flex; align-items: center; justify-content: space-between; margin-bottom: 8px; }
h1 { margin: 0; font-size: 18px; }
.carregando { display: flex; justify-content: center; padding: 48px 0; }
.aviso-lista { margin-top: 12px; }
.lista { list-style: none; margin: 16px 0 24px; padding: 0; display: flex; flex-direction: column; gap: 8px; }
.item { min-height: 56px; display: flex; align-items: center; gap: 4px; padding: 8px 10px 8px 14px; background: #fff; border: 1px solid var(--sgt-borda); border-radius: var(--sgt-raio);
  box-shadow: var(--sgt-sombra);
}
.texto { display: flex; flex: 1; flex-direction: column; gap: 3px; }
.nome { font-weight: 600; }
.campos-edicao { display: flex; flex: 1; align-items: center; gap: 6px; flex-wrap: wrap; }
.campos-edicao :deep(.p-select) { min-width: 140px; }
.campos-edicao input { width: 78px; }
.grupo { margin-top: 28px; }
.formulario { display: flex; flex-direction: column; gap: 12px; }
.horarios { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
.vazio { margin-top: 24px; padding: 28px 18px; border: 1px dashed #c9d1da; border-radius: 12px; display: flex; flex-direction: column; align-items: center; gap: 8px; text-align: center; }
.vazio .pi { font-size: 28px; color: #9aa6b2; }

.texto-dialogo {
  margin: 0;
  line-height: 1.45;
}
</style>
