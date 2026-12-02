<!-- "Mais" do menu do celular: as telas que não cabem nos 4 botões de baixo, e o Sair. -->
<template>
  <main class="tela">
    <header class="topo">
      <h1>Mais</h1>
    </header>

    <section class="cartao-sgt usuario" aria-label="Sua conta">
      <span class="avatar" aria-hidden="true">{{ iniciais }}</span>
      <div class="dados">
        <span class="nome">{{ sessao.usuario?.nome }}</span>
        <span class="email">{{ sessao.usuario?.email }}</span>
      </div>
    </section>

    <nav class="cartao-sgt lista" aria-label="Outras telas">
      <RouterLink v-for="item in ITENS" :key="item.rota" :to="{ name: item.rota }" class="linha">
        <i :class="['icone', item.icone]" aria-hidden="true" />
        <span class="textos">
          <span class="titulo">{{ item.texto }}</span>
          <span class="descricao">{{ item.descricao }}</span>
        </span>
        <i class="pi pi-angle-right seta" aria-hidden="true" />
      </RouterLink>
    </nav>

    <button type="button" class="cartao-sgt sair" @click="sairDaConta">
      <i class="pi pi-sign-out" aria-hidden="true" />
      Sair
    </button>
  </main>
</template>

<script setup>
import { computed } from 'vue'
import { useRouter } from 'vue-router'

import { sair, sessao } from '../servicos/sessao'

const router = useRouter()

const ITENS = [
  { rota: 'disponibilidade', texto: 'Disponibilidade', descricao: 'Seus horários livres na semana', icone: 'pi pi-clock' },
  { rota: 'historico', texto: 'Histórico', descricao: 'Mudanças de status de todas as tarefas', icone: 'pi pi-history' },
  { rota: 'categorias', texto: 'Categorias', descricao: 'Para separar e colorir as tarefas', icone: 'pi pi-tags' },
]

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
.tela {
  gap: 12px;
}

h1 {
  margin: 0;
}

.usuario {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px;
}

.avatar {
  width: 44px;
  height: 44px;
  border-radius: 22px;
  flex: none;
  background: var(--sgt-azul-claro);
  color: var(--sgt-azul-escuro);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 15px;
  font-weight: 700;
}

.dados {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.nome {
  font-size: 15px;
  font-weight: 600;
}

.email {
  font-size: 13px;
  color: var(--sgt-texto-suave);
}

.lista {
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.linha {
  display: flex;
  align-items: center;
  gap: 12px;
  min-height: 60px;
  padding: 0 14px;
  color: var(--sgt-texto);
  text-decoration: none;
}

.linha + .linha {
  border-top: 1px solid #eef0f3;
}

.icone {
  font-size: 18px;
  color: var(--sgt-texto-suave);
}

.textos {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 1px;
}

.titulo {
  font-size: 15px;
  font-weight: 500;
}

.descricao {
  font-size: 12px;
  color: var(--sgt-texto-suave);
}

.seta {
  color: var(--sgt-texto-fraco);
}

.sair {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  height: 48px;
  font: inherit;
  font-size: 15px;
  font-weight: 600;
  color: var(--sgt-vermelho);
  cursor: pointer;
}
</style>
