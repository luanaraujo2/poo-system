<!-- Moldura das telas depois do login: menu lateral no computador e menu embaixo no celular.
     As telas Entrar e Criar conta ficam fora dela (ver App.vue). -->
<template>
  <div class="moldura">
    <aside class="lateral" aria-label="Menu principal">
      <RouterLink :to="{ name: 'tarefas' }" class="marca">
        <span class="logo"><i class="pi pi-clock" aria-hidden="true" /></span>
        <span class="nome-app">SGT</span>
      </RouterLink>

      <nav class="itens-lateral">
        <RouterLink
          v-for="item in ITENS"
          :key="item.rota"
          :to="{ name: item.rota }"
          :class="['item-lateral', { ativo: estaAtivo(item) }]"
          :aria-current="estaAtivo(item) ? 'page' : undefined"
        >
          <i :class="item.icone" aria-hidden="true" />
          {{ item.texto }}
        </RouterLink>
      </nav>

      <div class="usuario">
        <span class="avatar" aria-hidden="true">{{ iniciais }}</span>
        <div class="dados-usuario">
          <span class="nome-usuario">{{ sessao.usuario?.nome }}</span>
          <span class="email-usuario">{{ sessao.usuario?.email }}</span>
        </div>
        <button type="button" class="sair" aria-label="Sair" title="Sair" @click="sairDaConta">
          <i class="pi pi-sign-out" aria-hidden="true" />
        </button>
      </div>
    </aside>

    <div class="area-conteudo">
      <slot />
    </div>

    <nav class="menu-baixo" aria-label="Menu principal">
      <RouterLink
        v-for="item in ITENS_CELULAR"
        :key="item.rota"
        :to="{ name: item.rota }"
        :class="['item-baixo', { ativo: estaAtivo(item) }]"
        :aria-current="estaAtivo(item) ? 'page' : undefined"
      >
        <i :class="item.icone" aria-hidden="true" />
        <span>{{ item.curto ?? item.texto }}</span>
      </RouterLink>
    </nav>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'

import { sair, sessao } from '../servicos/sessao'

const route = useRoute()
const router = useRouter()

// "outras" são as rotas que deixam o item marcado (ex.: editar uma tarefa continua em "Minhas tarefas").
const ITENS = [
  { rota: 'tarefas', texto: 'Minhas tarefas', curto: 'Tarefas', icone: 'pi pi-list', outras: ['nova-tarefa', 'editar-tarefa'] },
  { rota: 'planejamento', texto: 'Planejamento', curto: 'Semana', icone: 'pi pi-calendar' },
  { rota: 'historico', texto: 'Histórico', icone: 'pi pi-history' },
  { rota: 'disponibilidade', texto: 'Disponibilidade', icone: 'pi pi-clock' },
  { rota: 'relatorio', texto: 'Relatório', icone: 'pi pi-chart-bar' },
  { rota: 'categorias', texto: 'Categorias', icone: 'pi pi-tags' },
]

// No celular cabem 4: o resto fica em "Mais".
const ITENS_CELULAR = [
  ITENS[0],
  ITENS[1],
  ITENS[4],
  { rota: 'mais', texto: 'Mais', icone: 'pi pi-ellipsis-h', outras: ['historico', 'disponibilidade', 'categorias'] },
]

function estaAtivo(item) {
  return route.name === item.rota || (item.outras ?? []).includes(route.name)
}

const iniciais = computed(() => {
  const partes = (sessao.usuario?.nome ?? '').trim().split(/\s+/).filter(Boolean)
  return ((partes[0]?.[0] ?? '') + (partes.length > 1 ? partes.at(-1)[0] : '')).toUpperCase()
})

function sairDaConta() {
  sair()
  router.push({ name: 'entrar' })
}
</script>

<style scoped>
.moldura {
  min-height: 100vh;
}

/* ---------- Celular: menu embaixo ---------- */
.lateral {
  display: none;
}

.menu-baixo {
  position: fixed;
  left: 0;
  right: 0;
  bottom: 0;
  z-index: 20;
  height: var(--sgt-altura-menu);
  padding-bottom: env(safe-area-inset-bottom);
  background: rgba(255, 255, 255, 0.88);
  backdrop-filter: saturate(180%) blur(12px);
  border-top: 1px solid var(--sgt-borda);
  display: grid;
  grid-template-columns: repeat(4, 1fr);
}

.item-baixo {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 4px;
  color: var(--sgt-texto-suave);
  text-decoration: none;
  font-size: 11px;
  font-weight: 500;
}

/* O ícone fica dentro de uma "pílula" que acende no item ativo. */
.item-baixo i {
  width: 52px;
  height: 28px;
  border-radius: 14px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 18px;
  transition: background var(--sgt-transicao);
}

.item-baixo.ativo {
  color: var(--sgt-azul-escuro);
  font-weight: 600;
}

.item-baixo.ativo i {
  background: var(--sgt-azul-claro);
}

/* ---------- Computador: menu na lateral ---------- */
@media (min-width: 960px) {
  .moldura {
    display: flex;
  }

  .menu-baixo {
    display: none;
  }

  .lateral {
    position: sticky;
    top: 0;
    height: 100vh;
    flex: 0 0 var(--sgt-largura-lateral);
    display: flex;
    flex-direction: column;
    gap: 24px;
    padding: 20px 14px;
    background: #fff;
    border-right: 1px solid var(--sgt-borda);
  }

  .area-conteudo {
    flex: 1;
    min-width: 0;
  }
}

.marca {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 4px 8px;
  color: var(--sgt-texto);
  text-decoration: none;
}

.logo {
  width: 32px;
  height: 32px;
  border-radius: 9px;
  background: linear-gradient(135deg, #3a73cf 0%, var(--sgt-azul) 55%, #1a3f78 100%);
  box-shadow: 0 2px 6px rgba(36, 87, 166, 0.35);
  color: #fff;
  display: inline-flex;
  align-items: center;
  justify-content: center;
}

.nome-app {
  font-size: 18px;
  font-weight: 700;
  letter-spacing: -0.01em;
}

.itens-lateral {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.item-lateral {
  position: relative;
  transition:
    background var(--sgt-transicao),
    color var(--sgt-transicao);
  display: flex;
  align-items: center;
  gap: 12px;
  height: 40px;
  padding: 0 12px;
  border-radius: 8px;
  color: #344054;
  text-decoration: none;
  font-size: 14px;
  font-weight: 500;
}

.item-lateral:hover {
  background: #f2f4f7;
  color: var(--sgt-texto);
}

.item-lateral.ativo {
  background: var(--sgt-azul-claro);
  color: var(--sgt-azul-escuro);
  font-weight: 600;
}

/* Barrinha azul à esquerda do item ativo. */
.item-lateral.ativo::before {
  content: '';
  position: absolute;
  left: -14px;
  top: 8px;
  bottom: 8px;
  width: 3px;
  border-radius: 0 3px 3px 0;
  background: var(--sgt-azul);
}

.usuario {
  margin-top: auto;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 12px 8px 0;
  border-top: 1px solid var(--sgt-borda);
}

.avatar {
  width: 36px;
  height: 36px;
  border-radius: 18px;
  flex: none;
  background: var(--sgt-azul-claro);
  color: var(--sgt-azul-escuro);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 13px;
  font-weight: 700;
}

.dados-usuario {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
}

.nome-usuario {
  font-size: 14px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.email-usuario {
  font-size: 12px;
  color: var(--sgt-texto-suave);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.sair {
  width: 36px;
  height: 36px;
  flex: none;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--sgt-texto-suave);
  cursor: pointer;
}

.sair:hover {
  background: #f2f4f7;
  color: var(--sgt-texto);
}
</style>
