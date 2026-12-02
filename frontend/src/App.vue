<template>
  <Toast position="top-center" />
  <!-- Entrar e Criar conta ficam sem menu. No computador, ganham um painel azul ao lado. -->
  <div v-if="$route.meta.publica" class="acesso">
    <aside class="painel-marca" aria-label="Sobre o SGT">
      <div class="marca">
        <span class="logo"><i class="pi pi-clock" aria-hidden="true" /></span>
        <span class="nome-app">SGT</span>
      </div>
      <div class="chamada">
        <h2>Sua semana organizada pelo que importa primeiro.</h2>
        <p>Cadastre tarefas com prazo e prioridade, informe seus horários livres e o SGT monta o planejamento da semana.</p>
        <ul>
          <li><i class="pi pi-check" aria-hidden="true" />Ordem sugerida por pontuação</li>
          <li><i class="pi pi-check" aria-hidden="true" />Planejamento semanal automático</li>
          <li><i class="pi pi-check" aria-hidden="true" />Relatório de tempo estimado × real</li>
        </ul>
      </div>
      <span class="rodape-marca">Sistema de Gestão do Tempo · POO 2 · UVV</span>
    </aside>
    <div class="lado-formulario">
      <RouterView />
    </div>
  </div>
  <!-- As outras telas ficam dentro da moldura com o menu. -->
  <LayoutApp v-else>
    <!-- A chave faz a tela recarregar ao trocar entre "Nova tarefa" e "Editar tarefa", que usam o mesmo componente.
         A troca de tela entra com um esmaecer rápido (classe troca-tela no estilo.css). -->
    <RouterView v-slot="{ Component, route }">
      <Transition name="troca-tela" mode="out-in">
        <component :is="Component" :key="route.fullPath" />
      </Transition>
    </RouterView>
  </LayoutApp>
</template>

<script setup>
import Toast from 'primevue/toast'

import LayoutApp from './components/LayoutApp.vue'
</script>

<style scoped>
.painel-marca {
  display: none;
}

@media (min-width: 960px) {
  .acesso {
    display: flex;
    min-height: 100vh;
    background: #fff;
  }

  .painel-marca {
    flex: 1 1 50%;
    display: flex;
    flex-direction: column;
    justify-content: space-between;
    gap: 40px;
    padding: 48px 56px;
    background:
      radial-gradient(120% 80% at 100% 0%, rgba(124, 160, 230, 0.35) 0%, rgba(36, 87, 166, 0) 60%),
      linear-gradient(160deg, #2a62b8 0%, #1d4a8f 100%);
    color: #fff;
  }

  .lado-formulario {
    flex: 1 1 50%;
    display: flex;
    align-items: center;
  }

  .lado-formulario :deep(.tela) {
    min-height: 0;
  }
}

.marca {
  display: flex;
  align-items: center;
  gap: 12px;
}

.logo {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: rgba(255, 255, 255, 0.16);
  box-shadow: inset 0 0 0 1px rgba(255, 255, 255, 0.2);
  display: inline-flex;
  align-items: center;
  justify-content: center;
}

.nome-app {
  font-size: 18px;
  font-weight: 700;
}

.chamada {
  max-width: 460px;
}

.chamada h2 {
  margin: 0 0 20px;
  font-size: 34px;
  line-height: 1.15;
  font-weight: 700;
  letter-spacing: -0.02em;
}

.chamada p {
  margin: 0;
  font-size: 16px;
  line-height: 1.55;
  color: rgba(255, 255, 255, 0.85);
}

.chamada ul {
  list-style: none;
  margin: 24px 0 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 12px;
  font-size: 15px;
}

.chamada li {
  display: flex;
  align-items: center;
  gap: 10px;
}

.rodape-marca {
  font-size: 13px;
  color: rgba(255, 255, 255, 0.7);
}
</style>
