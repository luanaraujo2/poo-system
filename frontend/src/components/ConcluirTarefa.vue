<!-- Janela "Concluir tarefa" aberta pelo botão Concluir do cartão (US07).
     Pede o tempo real gasto, que alimenta o relatório de estimado × real (US14). -->
<template>
  <Dialog
    :visible="visivel"
    modal
    :header="'Concluir tarefa'"
    :style="{ width: 'min(94vw, 440px)' }"
    :draggable="false"
    @update:visible="(v) => emit('update:visivel', v)"
  >
    <p class="nome-tarefa">{{ tarefa?.titulo }}</p>

    <span id="rotulo-tempo-real" class="rotulo">Quanto tempo levou de verdade?</span>
    <div class="contador" role="group" aria-labelledby="rotulo-tempo-real">
      <button type="button" class="passo" aria-label="Diminuir o tempo" :disabled="minutos <= 1" @click="ajustar(-1)">−</button>
      <span class="valor" aria-live="polite">{{ formatarDuracao(minutos) }}</span>
      <button type="button" class="passo" aria-label="Aumentar o tempo" @click="ajustar(1)">+</button>
    </div>
    <div class="atalhos">
      <button
        v-for="opcao in atalhos"
        :key="opcao"
        type="button"
        :class="['atalho', { selecionado: minutos === opcao }]"
        @click="minutos = opcao"
      >
        {{ formatarDuracao(opcao) }}
      </button>
    </div>

    <p v-if="tarefa" :class="['comparacao', { acima: diferenca > 0, abaixo: diferenca < 0 }]">
      <i class="pi pi-clock" aria-hidden="true" />
      <span>
        Você tinha estimado <strong>{{ formatarDuracao(tarefa.estimativaMin) }}</strong>.
        <template v-if="diferenca > 0">Levou <strong>{{ formatarDuracao(diferenca) }} a mais</strong>.</template>
        <template v-else-if="diferenca < 0">Levou <strong>{{ formatarDuracao(-diferenca) }} a menos</strong>.</template>
        <template v-else>Levou exatamente o estimado.</template>
        Isso aparece no Relatório.
      </span>
    </p>

    <Message v-if="erro" severity="error" :closable="false">{{ erro }}</Message>

    <template #footer>
      <Button label="Cancelar" severity="secondary" outlined @click="emit('update:visivel', false)" />
      <Button label="Concluir" icon="pi pi-check" :loading="salvando" @click="concluir" />
    </template>
  </Dialog>
</template>

<script setup>
import { computed, ref, watch } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import Message from 'primevue/message'

import { api } from '../servicos/api'
import { formatarDuracao } from '../constantes'

const props = defineProps({
  tarefa: { type: Object, default: null },
  visivel: { type: Boolean, default: false },
})
const emit = defineEmits(['update:visivel', 'concluida'])

const minutos = ref(30)
const erro = ref('')
const salvando = ref(false)

// Ao abrir, já sugere o tempo estimado; a pessoa só corrige se levou mais ou menos.
watch(
  () => props.visivel,
  (aberta) => {
    if (!aberta || !props.tarefa) return
    minutos.value = props.tarefa.estimativaMin
    erro.value = ''
  },
)

const atalhos = computed(() => {
  const estimado = props.tarefa?.estimativaMin ?? 30
  return [...new Set([15, 30, estimado, 60, 120])].filter((m) => m > 0).sort((a, b) => a - b).slice(0, 5)
})

const diferenca = computed(() => minutos.value - (props.tarefa?.estimativaMin ?? minutos.value))

// Até 1 hora o tempo anda de 5 em 5 minutos; depois, de 15 em 15.
// Tarefas curtas (ex.: 10 min) também conseguem registrar o tempo certo.
function ajustar(sentido) {
  const atual = minutos.value
  const passo = (sentido < 0 ? atual <= 60 : atual < 60) ? 5 : 15
  minutos.value = Math.max(1, atual + sentido * passo)
}

async function concluir() {
  salvando.value = true
  erro.value = ''
  try {
    const tarefa = await api(`/tarefas/${props.tarefa.id}/status`, {
      metodo: 'PATCH',
      corpo: { status: 'Concluida', tempoRealMin: minutos.value },
    })
    emit('concluida', tarefa)
    emit('update:visivel', false)
  } catch (e) {
    // Ex.: ainda tem subtarefa aberta. A mensagem da API aparece dentro da janela.
    erro.value = e.message
  } finally {
    salvando.value = false
  }
}
</script>

<style scoped>
.nome-tarefa {
  margin: 0 0 16px;
  font-size: 15px;
  color: var(--sgt-texto-suave);
}

.rotulo {
  display: block;
  margin-bottom: 8px;
  font-size: 14px;
  font-weight: 600;
}

.contador {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 8px;
  border: 1px solid var(--sgt-borda);
  border-radius: 12px;
}

.passo {
  width: 48px;
  height: 48px;
  border: 1px solid var(--sgt-borda-forte);
  border-radius: 10px;
  background: #fff;
  font: inherit;
  font-size: 22px;
  color: #344054;
  cursor: pointer;
}

.passo:disabled {
  color: var(--sgt-texto-fraco);
  cursor: default;
}

.valor {
  font-size: 30px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.atalhos {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(64px, 1fr));
  gap: 6px;
  margin-top: 8px;
}

.atalho {
  height: 38px;
  border: 1px solid var(--sgt-borda-forte);
  border-radius: 8px;
  background: #fff;
  font: inherit;
  font-size: 14px;
  color: #344054;
  cursor: pointer;
}

.atalho.selecionado {
  border-color: var(--sgt-azul);
  background: var(--sgt-azul-claro);
  color: var(--sgt-azul-escuro);
  font-weight: 600;
}

.comparacao {
  display: flex;
  gap: 10px;
  margin: 16px 0 0;
  padding: 12px;
  border-radius: 10px;
  background: #f9fafb;
  border: 1px solid var(--sgt-borda);
  font-size: 13px;
  line-height: 1.45;
  color: #344054;
}

.comparacao.acima {
  background: #fffaeb;
  border-color: #fedf89;
  color: #7a2e0e;
}

.comparacao.abaixo {
  background: #ecfdf3;
  border-color: #abefc6;
  color: #085d3a;
}

.comparacao i {
  margin-top: 2px;
}
</style>
