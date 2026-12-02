# Front-end

Vue 3 com PrimeVue 4 (tema Aura com o azul `#2457A6` do protótipo da Sprint 2), Vue Router 4 e Vite 7. Fica na pasta `frontend/`.

O app é pensado primeiro para o celular. Depois do login, as telas ficam dentro de uma moldura (`components/LayoutApp.vue`):
- **Celular**: menu fixo embaixo com Tarefas, Semana (planejamento), Relatório e Mais. "Mais" leva a Disponibilidade, Histórico, Categorias e Sair.
- **Computador** (tela com 960px ou mais): menu na lateral com todas as telas e, no rodapé, o nome, o e-mail e o botão Sair.
- Entrar e Criar conta ficam sem menu. No computador ganham um painel azul ao lado do formulário.
- A fonte IBM Plex Sans fica dentro do projeto (`src/assets/fontes`), então funciona sem internet.

## Telas

| Tela | Rota | História | Arquivo |
|---|---|---|---|
| Entrar | `/entrar` | US02 | `views/EntrarView.vue` |
| Criar conta | `/criar-conta` | US01 | `views/CriarContaView.vue` |
| Minhas tarefas (lista por prazo, resumo da semana, lembretes, filtros e botões Começar e Concluir) | `/tarefas` | US02, US03, US05, US06, US07, US09, US10 e US13 | `views/TarefasView.vue` |
| Nova tarefa | `/tarefas/nova` | US03 e US13 | `views/NovaTarefaView.vue` |
| Nova subtarefa | `/tarefas/nova?pai={id}` | US06 | `views/NovaTarefaView.vue` |
| Editar tarefa (com Excluir e Histórico) | `/tarefas/{id}` | US05 e US12 | `views/NovaTarefaView.vue`, em modo edição |
| Categorias | `/categorias` | US04 | `views/CategoriasView.vue` |
| Disponibilidade | `/disponibilidade` | US08 | `views/DisponibilidadeView.vue` |
| Histórico das tarefas | `/historico` | US12 | `views/HistoricoView.vue` |
| Planejamento semanal | `/planejamento` | US11 | `views/PlanejamentoView.vue` |
| Relatório de desempenho | `/relatorio` | US14 | `views/RelatorioView.vue` |
| Mais (menu do celular) | `/mais` | - | `views/MaisView.vue` |

`/` e qualquer rota desconhecida levam para `/tarefas`. As telas de tarefas exigem login; quem já está logado e abre `/entrar` ou `/criar-conta` é levado para `/tarefas`.

## Arquivos

| Arquivo | Função |
|---|---|
| `src/main.js` | Cria o app, registra PrimeVue, rotas e o aviso de sessão expirada |
| `src/router.js` | Rotas e proteção das telas que exigem login; cada tela é baixada só quando é aberta |
| `src/servicos/api.js` | Chamadas à API com o token. Em 401 com sessão ativa, avisa que a sessão expirou |
| `src/servicos/sessao.js` | Guarda o token, a validade e o usuário no `localStorage` (chave `sgt.sessao`). Sair é apagar |
| `src/constantes.js` | Só repassa `textos.js` e `formatadores.js`, para as telas importarem de um lugar só |
| `src/textos.js` | Textos dos enums da API e cor de cada status |
| `src/formatadores.js` | Formatação de durações e de datas |
| `src/servicos/datas.js` | Funções de data e hora dos formulários (aaaa-mm-dd, hh:mm, "daqui a N dias") |
| `src/servicos/ordemTarefas.js` | Pontuação, atraso e ordem das tarefas (US10), com testes em `frontend/test` |
| `src/components/LayoutApp.vue` | Moldura com o menu: embaixo no celular, na lateral no computador |
| `src/components/ConcluirTarefa.vue` | Janela "Concluir tarefa", que pergunta o tempo real gasto; usada no cartão da lista e na tela da tarefa (US07 e US14) |
| `src/components/StatusTarefa.vue` | Status da tarefa; para concluir, abre a janela `ConcluirTarefa` (US07) |
| `src/components/SubtarefasTarefa.vue` | Lista de subtarefas, soma das estimativas e botão "Adicionar subtarefa" (US06) |
| `src/components/HistoricoTarefa.vue` | Linha do tempo de mudanças de status e tempo em cada etapa (US12) |
| `src/views/DisponibilidadeView.vue` | Cadastro, edição e exclusão dos blocos semanais de tempo livre (US08) |
| `src/views/HistoricoView.vue` | Visão geral do histórico de status e gargalos de todas as tarefas (US12) |
| `src/views/PlanejamentoView.vue` | Geração do planejamento semanal, lista "sem espaço" e mover tarefa entre blocos (US11) |
| `src/views/RelatorioView.vue` | Relatório de prazos, tempo estimado × real e distribuição por categoria (US14) |
| `src/views/TarefasView.vue` | Lista, filtros, alerta de sobrecarga (US09), ordem (US10) e lembretes (US13) |
| `src/tema.js` | Preset do PrimeVue com o azul do protótipo |
| `src/estilo.css` | Fonte, cores, largura das telas dentro e fora da moldura e classes usadas em mais de uma tela |

## Como chama a API

O front chama `/api/...` e o Vite repassa para `http://127.0.0.1:5224` (`vite.config.js`). Por isso não há problema de CORS no desenvolvimento. Usa-se `127.0.0.1` e não `localhost` porque em alguns PCs com Windows o `localhost` não conecta.

Os erros de regra voltam da API como `{ "mensagem": "..." }` e a tela mostra esse texto. Se a API estiver fora do ar, aparece "Não foi possível falar com o servidor".

## Tela "Nova tarefa"

- **Prazo**: campo de data do navegador, com atalhos Hoje, Amanhã e Em 1 semana.
- **Hora**: campo de texto opcional que aceita só números e coloca os dois-pontos sozinho (`1800` vira `18:00`). Em branco, vale 23:59.
- **Tempo estimado**: horas e minutos, com atalhos de 15min, 30min, 1h, 2h e 4h.
- **Categoria**: carregada de `GET /api/categorias`.
- O navegador confere o que dá para conferir; as regras da classe `Tarefa` quem responde é a API.

## Tela "Editar tarefa" (US05)

- Abre ao tocar num cartão de "Minhas tarefas". É a mesma tela do cadastro, já preenchida.
- Fica dividida em três abas: **Detalhes** (status e formulário), **Subtarefas** e **Histórico**. `?aba=subtarefas` ou `?aba=historico` abre direto numa delas.
- **Prioridade** são duas chaves, Urgente e Importante, cada uma com uma frase explicando quando ligar. As duas juntas dão os 4 valores da prioridade. Criticidade e complexidade também têm uma frase explicando cada uma.
- Se o dia e a hora do prazo não forem mexidos, a tela manda o prazo gravado de volta. Assim uma tarefa atrasada pode ser editada sem trocar o prazo.
- **Excluir tarefa** abre uma confirmação. Se a tarefa tiver subtarefas, a confirmação avisa que elas também serão excluídas.

## Tela "Categorias" (US04)

- Abre pelo item **Categorias** do menu (no celular, dentro de "Mais").
- Mostra as categorias próprias (com lápis para renomear e lixeira para excluir) e as 5 padrão, que ficam travadas.
- **Nova categoria**: nome e uma de 8 cores.
- Excluir uma categoria com tarefas pede para escolher para qual categoria elas vão.

## Subtarefas (US06)

- Na tela "Editar tarefa", o quadro **Subtarefas** lista as subtarefas, mostra quanto delas está concluído e quanto da estimativa já foi distribuído.
- **Adicionar subtarefa** abre "Nova subtarefa", já com a categoria da tarefa principal. Ao salvar, volta para a tarefa principal.
- Numa subtarefa, o topo mostra "Subtarefa de ..." com o link para a principal.
- A lista "Minhas tarefas" mostra só as tarefas principais, com "2/3 subtarefas" no cartão.

## Status (US07)

- O quadro **Status** fica no topo de "Editar tarefa" e grava na hora, sem precisar do botão Salvar.
- Ao escolher **Concluída**, a tela pergunta o tempo real gasto, já sugerindo a estimativa.
- Tarefa concluída mostra a data da conclusão e o tempo real, e não muda mais de status.
- Em "Minhas tarefas", o filtro separa **Abertas** (pendentes e em andamento), **Concluídas**, **Canceladas** e **Todas**.
- Cada cartão tem um botão direto: **Começar** (Pendente vai para Em andamento) e **Concluir** (Em andamento sem subtarefa aberta). Concluir abre a janela que pergunta o tempo real, com botões de mais e menos (de 5 em 5 minutos até 1 hora, depois de 15 em 15). Subtarefa cancelada não conta como aberta.

## Disponibilidade (US08)

- Abre pelo item **Disponibilidade** do menu (no celular, dentro de "Mais").
- Cada bloco informa um dia da semana, a hora de início e a hora de fim. A tela permite criar, editar e excluir blocos.
- A API valida os horários e informa quando um bloco se sobrepõe a outro no mesmo dia.

## Alerta de sobrecarga (US09)

- Na tela "Minhas tarefas", um aviso aparece quando as tarefas abertas com prazo na semana atual excedem o tempo livre cadastrado para essa semana.
- O aviso mostra o excesso em horas e minutos e informa os totais de tempo estimado e livre.
- Se a semana não estiver sobrecarregada, o aviso não aparece.

## Ordem de execução (US10)

- A lista começa em **Sugestão**, ordenada por pontuação de prazo, criticidade, prioridade e complexidade. A pontuação aparece em cada cartão.
- Tarefas abertas atrasadas aparecem no topo e ficam destacadas em vermelho.
- No filtro Abertas, a lista é dividida pelo prazo: **Atrasadas**, **Hoje**, **Amanhã**, **Esta semana** (até domingo) e **Depois**. Dentro de cada grupo continua a ordem por pontuação.
- Em **Manual**, os controles de seta reordenam as tarefas. A escolha fica salva no navegador para cada usuário; tarefas atrasadas continuam agrupadas no topo.

## Planejamento semanal (US11)

- Abre pelo item **Planejamento** do menu (no celular, "Semana"). Permite alternar entre a semana atual e a próxima.
- O botão **Gerar planejamento** distribui as tarefas abertas nos blocos da US08 sem ultrapassar o prazo de nenhuma tarefa.
- Tarefas que não couberem antes do prazo ficam na seção **Sem espaço**, com o motivo.
- O botão **Mover** (ou **Alocar**, para itens sem espaço) permite trocar a tarefa de bloco ou retirá-la do bloco, respeitando espaço livre e prazo.

## Histórico de status (US12)

- Abre pelo item **Histórico** do menu (no celular, dentro de "Mais"; rota `/historico`), com filtro por situação ou por tarefa específica.
- Também aparece na tela "Editar tarefa" no quadro **Histórico**, mostrando a linha do tempo de cada mudança de status com data e hora, o tempo em cada etapa e onde a tarefa ficou parada por mais tempo.

## Lembretes (US13)

- Na tela "Nova tarefa" / "Editar tarefa", o campo **Lembrete** vem marcado por padrão em **24h antes** e permite escolher outras antecedências, digitar um tempo personalizado ou desativar ("Sem lembrete").
- Em "Minhas tarefas", os lembretes ativos aparecem no topo com link para a tarefa e botão **Dispensar**, atualizados a cada minuto. Tarefas concluídas ou canceladas não recebem lembrete.

## Relatório de desempenho (US14)

- Abre pelo item **Relatório** do menu.
- Começa em **Mês**. **Semana** é de segunda a domingo, **Tudo** mostra todas as tarefas e **Período** mostra os campos De e Até. O filtro manda `?de=` e `?ate=` para a API, que conta as tarefas com prazo dentro do período.
- Exibe os indicadores de entregas no prazo e atrasadas (concluídas e abertas), a comparação do tempo estimado com o tempo real gasto (geral e por tarefa concluída) e a distribuição das tarefas por categoria.

## Comandos

```
npm install      instala as dependências (só na primeira vez)
npm run dev      servidor de desenvolvimento em http://localhost:5173
npm run build    gera a versão final em dist/
npm run preview  abre a versão gerada
```
