<!-- US07 - Atualizar status. Fica no topo da tela "Editar tarefa" e grava na hora, sem precisar do botão Salvar. -->
<template>
  <section class="cartao-status" aria-labelledby="rotulo-status">
    <div class="cabecalho">
      <span id="rotulo-status" class="rotulo">Status</span>
      <Tag :value="STATUS[tarefa.status]" :severity="corDoStatus(tarefa.status)" />
    </div>

    <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>

    <SelectButton
      :model-value="tarefa.status"
      :options="STATUS_OPCOES"
      option-label="texto"
      option-value="valor"
      :allow-empty="false"
      :disabled="concluida || salvando"
      aria-labelledby="rotulo-status"
      class="grade"
      @update:model-value="escolher"
    />

    <p v-if="concluida" class="dica">
      Concluída em {{ formatarPrazo(tarefa.concluidoEm) }}. Tempo real: {{ formatarDuracao(tarefa.tempoRealMin) }}
      (estimado: {{ formatarDuracao(tarefa.estimativaMin) }}). Tarefa concluída não muda mais de status.
    </p>
    <p v-else-if="subtarefasAbertas" class="dica">
      Para concluir, conclua antes {{ subtarefasAbertas === 1 ? 'a subtarefa' : `as ${subtarefasAbertas} subtarefas` }}.
    </p>

    <!-- Ao concluir, o usuário informa quanto tempo levou de verdade (mesma janela da lista de tarefas). -->
    <ConcluirTarefa v-model:visivel="perguntandoTempo" :tarefa="tarefa" @concluida="avisar" />
  </section>
</template>

<script setup>
import { computed, ref } from 'vue'
import Message from 'primevue/message'
import SelectButton from 'primevue/selectbutton'
import Tag from 'primevue/tag'
import { useToast } from 'primevue/usetoast'

import { api } from '../servicos/api'
import ConcluirTarefa from './ConcluirTarefa.vue'
import { STATUS, STATUS_OPCOES, corDoStatus, formatarDuracao, formatarPrazo } from '../constantes'

const props = defineProps({ tarefa: { type: Object, required: true } })
const emit = defineEmits(['atualizada'])

const toast = useToast()

const erro = ref('')
const salvando = ref(false)
const perguntandoTempo = ref(false)

const concluida = computed(() => props.tarefa.status === 'Concluida')
// Subtarefa cancelada não precisa ser feita, então não conta como aberta.
const subtarefasAbertas = computed(() => props.tarefa.subtarefasAbertas ?? 0)

function escolher(status) {
  if (!status || status === props.tarefa.status) return
  erro.value = ''
  // Para concluir, a janela pergunta o tempo real gasto.
  if (status === 'Concluida') {
    perguntandoTempo.value = true
    return
  }
  enviar({ status })
}

function avisar(tarefa) {
  toast.add({ severity: 'success', summary: `Status: ${STATUS[tarefa.status]}`, detail: tarefa.titulo, life: 3000 })
  emit('atualizada', tarefa)
}

async function enviar(corpo) {
  salvando.value = true
  try {
    avisar(await api(`/tarefas/${props.tarefa.id}/status`, { metodo: 'PATCH', corpo }))
  } catch (e) {
    erro.value = e.message
  } finally {
    salvando.value = false
  }
}
</script>

<style scoped>
.cartao-status {
  background: #fff;
  border: 1px solid var(--sgt-borda);
  border-radius: var(--sgt-raio);
  padding: 14px 16px;
  display: flex;
  flex-direction: column;
  gap: 10px;
  box-shadow: var(--sgt-sombra);
}

.cabecalho {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.rotulo {
  font-size: 14px;
  font-weight: 600;
}

.cartao-status > .dica {
  margin: 0;
  line-height: 1.4;
}

.grade {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 6px;
}

.grade :deep(.p-togglebutton) {
  border-radius: 10px !important;
  min-height: 40px;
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
}

.grade :deep(.p-togglebutton.p-togglebutton-checked) {
  background: var(--sgt-azul);
  border-color: var(--sgt-azul) !important;
  color: #fff;
}
</style>
