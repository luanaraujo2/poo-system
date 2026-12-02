# SGT - Sistema de Gestão do Tempo

Projeto FullStack para um melhor aproveitamento do seu tempo.

**Integrantes:** Luan Araujo de Oliveira, Murilo Cipriano Carvalho, João Vitor de Carvalho Loureiro e Henrique de Paula Balbino.

## Escopo da Sprint 3

| US | História | Situação |
|---|---|---|
| US01 | Cadastrar conta (nome, e-mail, senha e confirmação de senha) | Pronta: API e tela "Criar conta"; confirmação validada no front-end |
| US02 | Entrar e sair do sistema | Pronta: login com token, tela "Entrar" e botão "Sair" |
| US03 | Cadastrar tarefa | Pronta: API e tela "Nova tarefa" (regra do prazo ainda a combinar, ver [decisões](docs/decisoes.md)) |

## Escopo da Sprint 4

| US | História | Situação |
|---|---|---|
| US04 | Classificar por categoria | Pronta: criar, renomear e excluir categorias próprias (API e tela "Categorias") |
| US05 | Editar e excluir tarefa | Pronta: tocar no cartão abre "Editar tarefa"; excluir pede confirmação |
| US06 | Dividir tarefa em subtarefas | Pronta: "Adicionar subtarefa" na tela da tarefa; a soma das subtarefas aparece junto da estimativa |
| US07 | Atualizar status | Pronta: status no topo da tela da tarefa; ao concluir, grava data, hora e tempo real; filtro de status na lista |

## Escopo da Sprint 5

| US | História | Situação |
|---|---|---|
| US08 | Informar disponibilidade | Pronta: cadastrar, editar e excluir blocos semanais; horários válidos e sem sobreposição no mesmo dia |
| US09 | Ver alerta de sobrecarga | Pronta: compara tarefas abertas e tempo livre da semana atual; alerta informa o excesso |
| US10 | Receber sugestão de ordem de execução | Pronta: pontua prazo, criticidade, prioridade e complexidade; destaca atrasadas e permite ordem manual |

## Escopo da Sprint 6

| US | História | Situação |
|---|---|---|
| US11 | Gerar planejamento da semana | Pronta: distribui as tarefas abertas nos blocos da semana sem ultrapassar o prazo, lista as que ficam "sem espaço" e permite mover entre blocos |
| US12 | Consultar histórico | Pronta: registra toda mudança de status com data e hora e exibe a linha do tempo na tela da tarefa |
| US13 | Receber lembretes | Pronta: padrão de 24 horas antes do prazo, editável por tarefa; concluída ou cancelada não recebe lembrete |
| US14 | Ver relatório de desempenho | Pronta: entregas no prazo × atrasadas, tempo estimado × tempo real e distribuição por categoria |

## Documentação

| Arquivo | Conteúdo |
|---|---|
| [docs/historias.md](docs/historias.md) | Critérios de aceite das US01 a US14 e quem fez cada parte |
| [docs/api.md](docs/api.md) | Endpoints, exemplos de requisição e resposta, regras e erros |
| [docs/banco.md](docs/banco.md) | Tabelas, decisões do banco e migrations |
| [docs/banco.sql](docs/banco.sql) | Script SQL do esquema, para entrega e consulta |
| [docs/front.md](docs/front.md) | Telas, rotas, sessão e como o front chama a API |
| [docs/decisoes.md](docs/decisoes.md) | Decisões tomadas e pendências a combinar com o grupo |
| [docs/problemas.md](docs/problemas.md) | Problemas comuns ao rodar e como resolver |

## Tecnologias

- C# / .NET 10, ASP.NET Core Web API com controllers
- Entity Framework Core 10 + Npgsql
- PostgreSQL 16
- Vue 3 + Vue Router + PrimeVue 4 + Vite (front-end)
- Token JWT e BCrypt (login)

## Estrutura

```
SGT.slnx
GestaoTempo.Domain/            regras de negócio, sem dependência de banco
  Entities/                    Usuario, Categoria, Tarefa, Disponibilidade, HistoricoStatus, PlanejamentoItem
  Enums/                       StatusTarefa, Criticidade, Complexidade, Prioridade, DiaSemana
  Services/                    PlanejadorSemanal (US11)
GestaoTempo.Api/               API web
  Controllers/                 Usuarios, Autenticacao, Tarefas, Categorias, Disponibilidades, Planejamento, Relatorios
  Data/                        AppDbContext, DadosDeTeste, Migrations/
  Dtos/                        objetos de entrada e saída da API
  Services/                    UsuarioAtual, GeradorDeToken
  GestaoTempo.Api.http         testes manuais (extensão REST Client)
frontend/                      telas em Vue + PrimeVue
  src/views/                   EntrarView, CriarContaView, TarefasView, NovaTarefaView, CategoriasView, DisponibilidadeView, HistoricoView, PlanejamentoView, RelatorioView
  src/components/              StatusTarefa (US07), SubtarefasTarefa (US06) e HistoricoTarefa (US12), usados na tela da tarefa
  src/servicos/                api.js (chamadas à API) e sessao.js (token do login)
docs/                          documentação e script SQL
docker-compose.yml             PostgreSQL local (opcional)
```

## Como rodar

### Pré-requisitos

- .NET SDK 10
- Node.js 20.19 ou mais novo
- PostgreSQL 16 em `localhost:5432`, banco `sgt`, usuário `postgres` e senha `postgres`
  (valores em `GestaoTempo.Api/appsettings.Development.json`)

Sem PostgreSQL instalado, dá para subir um pelo Docker:

```
docker compose up -d
```

### API

```
dotnet run --project GestaoTempo.Api --launch-profile http
```

A API fica em `http://localhost:5224`. Em Development, ao iniciar ela aplica as migrations e, se o banco estiver sem usuários, cria o usuário de teste `teste@sgt.local` (senha `12345678`) com as 5 categorias padrão.

No VS Code: abra um arquivo `.cs` e use **Executar > Executar sem Depuração**, perfil `C#: GestaoTempo.Api [http]`. Não rode com o `.csproj` ou o `.http` aberto, porque o VS Code tenta depurar esses arquivos.

### Front-end

Com a API rodando, em outro terminal:

```
cd frontend
npm install
npm run dev
```

O `npm install` só é preciso na primeira vez. Abra `http://localhost:5173` e entre com `teste@sgt.local` / `12345678` ou crie uma conta.

### Testar a API

Abra `GestaoTempo.Api/GestaoTempo.Api.http` no VS Code (extensão REST Client) e clique em **Send Request** acima de cada teste. O resultado esperado está no título de cada um: A a G cobrem cadastro, login e token (US01 e US02), 1 a 12 cobrem as tarefas (US03), 13 a 16 cobrem as subtarefas, 17 a 26 cobrem as categorias (US04), 27 a 34 cobrem editar e excluir tarefa (US05), 35 a 53 cobrem subtarefas e status (US06 e US07), 54 a 60 cobrem disponibilidade (US08), 61 cobre o alerta semanal (US09) 62 a 76 cobrem planejamento, histórico, lembretes e relatório (US11 a US14), incluindo o filtro do relatório por período, 77 a 91 cobrem subtarefas em vários níveis, bloqueio de ciclo, exclusão em cadeia e tarefa-pai cancelada, e 92 a 103 cobrem prazo e estimativa da subtarefa dentro da tarefa principal, subtarefa cancelada e a ordem dos dias da disponibilidade.

Algo não funcionou? Veja [docs/problemas.md](docs/problemas.md).

### Verificar a compilação

Para conferir se a API compila:

```
dotnet build SGT.slnx
```

Para gerar a versão de produção do front-end:

```
cd frontend
npm run build
```

### Testes da pontuação e da ordem das tarefas

```bash
cd frontend
npm test
```

## Configuração

| Chave | Arquivo | Para que serve |
|---|---|---|
| `ConnectionStrings:Sgt` | `appsettings.Development.json` | Conexão com o PostgreSQL |
| `Jwt:Chave` | `appsettings.Development.json` | Chave de assinatura do token, com pelo menos 32 caracteres. Em produção precisa ser trocada |
| `Jwt:Emissor` | `appsettings.json` | Emissor e audiência do token |
| `Jwt:ValidadeHoras` | `appsettings.json` | Validade do token (8 horas) |

## Fluxo de trabalho do grupo

- `master`: base do grupo. Não se faz push direto nela.
- Cada tarefa: criar uma branch a partir da `master` atualizada, fazer os commits, enviar e abrir um pull request para a `master`.
- Antes de criar uma migration, faça `git pull` (ver [docs/banco.md](docs/banco.md#migrations)).
