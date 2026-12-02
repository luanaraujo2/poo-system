using GestaoTempo.Api.Data;
using GestaoTempo.Api.Dtos;
using GestaoTempo.Api.Services;
using GestaoTempo.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestaoTempo.Api.Controllers;

[ApiController]
[Route("api/tarefas")]
public class TarefasController : ControllerAutenticado
{
    private const int TamanhoMaximoTitulo = 150;

    private readonly AppDbContext _db;

    public TarefasController(AppDbContext db, UsuarioAtual usuarioAtual)
        : base(usuarioAtual)
    {
        _db = db;
    }

    // US03 - Cadastrar tarefa
    [HttpPost]
    public async Task<ActionResult<TarefaResponse>> Criar(CriarTarefaRequest req)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        if (ConferirCampos(req) is { } erro)
            return BadRequest(erro);

        // A categoria precisa existir e ser do próprio usuário.
        var categoria = await _db.Categorias
            .FirstOrDefaultAsync(c => c.Id == req.CategoriaId && c.UsuarioId == usuarioId);
        if (categoria is null)
            return BadRequest(new ErroResponse("Categoria inválida."));

        var prazo = PrazoLocal(req.Prazo!.Value);

        // US06: se vier TarefaPaiId, a tarefa nasce como subtarefa dela.
        // As subtarefas que a tarefa-pai já tem vêm junto, para a soma das estimativas ficar certa.
        Tarefa? pai = null;
        if (req.TarefaPaiId is int paiId)
        {
            pai = await _db.Tarefas
                .Include(t => t.Subtarefas)
                .FirstOrDefaultAsync(t => t.Id == paiId && t.UsuarioId == usuarioId);
            if (pai is null)
                return BadRequest(new ErroResponse("Tarefa principal não encontrada."));
        }

        Tarefa tarefa;
        try
        {
            tarefa = new Tarefa(
                req.Titulo ?? string.Empty,
                string.IsNullOrWhiteSpace(req.Descricao) ? null! : req.Descricao,
                prazo,
                req.EstimativaMin,
                req.Criticidade!.Value,
                req.Complexidade!.Value,
                req.Prioridade!.Value,
                usuarioId,
                categoria.Id);
            tarefa.DefinirLembrete(req.LembreteMin);
        }
        catch (ArgumentException ex)
        {
            // Regras da classe Tarefa: título, tempo estimado, prazo e lembrete.
            return BadRequest(new ErroResponse(ex.Message));
        }

        if (pai is not null)
        {
            try
            {
                pai.AdicionarSubtarefa(tarefa);
            }
            catch (InvalidOperationException ex)
            {
                // Ex.: as subtarefas passariam da estimativa da tarefa-pai, ou ela já está concluída ou cancelada.
                return BadRequest(new ErroResponse(ex.Message));
            }
        }

        _db.Tarefas.Add(tarefa);
        await _db.SaveChangesAsync();

        var resposta = await Consultar(usuarioId, tarefa.Id).FirstAsync();
        return CreatedAtAction(nameof(Obter), new { id = tarefa.Id }, resposta);
    }

    // US05 - Editar tarefa (mesmos campos do cadastro; o status muda pela US07)
    [HttpPut("{id:int}")]
    public async Task<ActionResult<TarefaResponse>> Editar(int id, CriarTarefaRequest req)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        // As subtarefas vêm junto: a estimativa não pode ficar menor que a soma delas.
        var tarefa = await _db.Tarefas
            .Include(t => t.Subtarefas)
            .FirstOrDefaultAsync(t => t.Id == id && t.UsuarioId == usuarioId);
        if (tarefa is null)
            return NotFound(new ErroResponse("Tarefa não encontrada."));

        // Subtarefa: a tarefa-pai vem com as outras subtarefas dela, para conferir a soma e o prazo.
        if (tarefa.TarefaPaiId is int idPai)
        {
            await _db.Tarefas
                .Include(t => t.Subtarefas)
                .FirstAsync(t => t.Id == idPai && t.UsuarioId == usuarioId);
        }

        if (ConferirCampos(req) is { } erro)
            return BadRequest(erro);

        var categoriaExiste = await _db.Categorias
            .AnyAsync(c => c.Id == req.CategoriaId && c.UsuarioId == usuarioId);
        if (!categoriaExiste)
            return BadRequest(new ErroResponse("Categoria inválida."));

        try
        {
            tarefa.Editar(
                req.Titulo ?? string.Empty,
                string.IsNullOrWhiteSpace(req.Descricao) ? null! : req.Descricao,
                PrazoLocal(req.Prazo!.Value),
                req.EstimativaMin,
                req.Criticidade!.Value,
                req.Complexidade!.Value,
                req.Prioridade!.Value);
            tarefa.TrocarCategoria(req.CategoriaId);
            tarefa.DefinirLembrete(req.LembreteMin);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new ErroResponse(ex.Message));
        }

        await _db.SaveChangesAsync();
        return await Consultar(usuarioId, id).FirstAsync();
    }

    // US05 - Excluir tarefa. A tela pede confirmação antes de chamar.
    // As subtarefas (e as subtarefas delas) são excluídas junto.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        var existe = await _db.Tarefas.AnyAsync(t => t.Id == id && t.UsuarioId == usuarioId);
        if (!existe)
            return NotFound(new ErroResponse("Tarefa não encontrada."));

        // Junta a tarefa e todos os níveis de subtarefas abaixo dela.
        // "todas" guarda o que já foi visto, para um vínculo circular antigo não virar laço infinito.
        var todas = new HashSet<int> { id };
        var nivelAtual = new List<int> { id };
        while (nivelAtual.Count > 0)
        {
            var filhas = await _db.Tarefas
                .Where(t => t.UsuarioId == usuarioId && t.TarefaPaiId != null && nivelAtual.Contains(t.TarefaPaiId.Value))
                .Select(t => t.Id)
                .ToListAsync();
            nivelAtual = filhas.Where(todas.Add).ToList();
        }

        // Primeiro solta o vínculo com a tarefa-pai e depois apaga tudo de uma vez:
        // assim a ordem não importa e até um vínculo circular antigo pode ser excluído.
        await using var transacao = await _db.Database.BeginTransactionAsync();
        await _db.Tarefas
            .Where(t => t.UsuarioId == usuarioId && todas.Contains(t.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TarefaPaiId, (int?)null));
        await _db.Tarefas.Where(t => t.UsuarioId == usuarioId && todas.Contains(t.Id)).ExecuteDeleteAsync();
        await transacao.CommitAsync();

        return NoContent();
    }

    // US07 - Atualizar status. Para concluir, informe o tempo real gasto (em minutos).
    // A tarefa só é concluída se todas as subtarefas estiverem concluídas (US06).
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<TarefaResponse>> AlterarStatus(int id, AlterarStatusRequest req)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        if (req.Status is null || !Enum.IsDefined(req.Status.Value))
            return BadRequest(new ErroResponse("Informe o status: Pendente, EmAndamento, Concluida ou Cancelada."));

        var tarefa = await _db.Tarefas
            .Include(t => t.Subtarefas)
            .FirstOrDefaultAsync(t => t.Id == id && t.UsuarioId == usuarioId);
        if (tarefa is null)
            return NotFound(new ErroResponse("Tarefa não encontrada."));

        try
        {
            if (req.Status == StatusTarefa.Concluida)
                tarefa.Concluir(req.TempoRealMin ?? 0);
            else
                tarefa.AlterarStatus(req.Status.Value);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new ErroResponse(ex.Message));
        }

        if (!tarefa.EstaAberta())
        {
            var itensPlanejados = await _db.PlanejamentoItens
                .Where(p => p.TarefaId == id && p.UsuarioId == usuarioId)
                .ToListAsync();
            _db.PlanejamentoItens.RemoveRange(itensPlanejados);
        }

        await _db.SaveChangesAsync();
        return await Consultar(usuarioId, id).FirstAsync();
    }

    // Vincula duas tarefas já cadastradas, mantendo o vínculo dentro do usuário autenticado.
    [HttpPost("{idPai:int}/subtarefas/{idFilha:int}")]
    public async Task<IActionResult> AdicionarSubtarefa(int idPai, int idFilha)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        // As subtarefas que o pai já tem vêm junto, senão a soma das estimativas não as considera.
        var pai = await _db.Tarefas
            .Include(t => t.Subtarefas)
            .FirstOrDefaultAsync(t => t.Id == idPai && t.UsuarioId == usuarioId);
        var filha = await _db.Tarefas.FirstOrDefaultAsync(t => t.Id == idFilha && t.UsuarioId == usuarioId);
        if (pai is null || filha is null)
            return NotFound(new ErroResponse("Tarefa não encontrada."));

        // A classe Tarefa procura ciclos subindo pela TarefaPai. Sem carregar a cadeia inteira acima do pai,
        // um vínculo como X > Y > Z e depois X dentro de Z passava, e a exclusão ficava presa num laço.
        // Carregar os ancestrais aqui basta: o EF liga as navegações das tarefas já carregadas.
        var ancestraisVistos = new HashSet<int> { pai.Id };
        for (var atual = pai; atual.TarefaPaiId is int idAcima && ancestraisVistos.Add(idAcima);)
        {
            atual = await _db.Tarefas.FirstAsync(t => t.Id == idAcima && t.UsuarioId == usuarioId);
        }

        try
        {
            pai.AdicionarSubtarefa(filha);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ErroResponse(ex.Message));
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // US12 - Visão geral do histórico de todas as tarefas do usuário.
    [HttpGet("historico")]
    public async Task<ActionResult<List<TarefaHistoricoResponse>>> HistoricoGeral()
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        var tarefas = await (
            from t in _db.Tarefas
            join c in _db.Categorias on t.CategoriaId equals c.Id
            where t.UsuarioId == usuarioId
            select new
            {
                t.Id,
                t.Titulo,
                t.Status,
                Categoria = c.Nome,
                CategoriaCor = c.Cor,
                t.Prazo,
                t.CriadoEm,
                t.ConcluidoEm,
                t.TarefaPaiId
            })
            .ToListAsync();

        var idsTarefas = tarefas.Select(t => t.Id).ToList();
        var registros = await _db.HistoricosStatus
            .Where(h => idsTarefas.Contains(h.TarefaId))
            .OrderBy(h => h.AlteradoEm)
            .ThenBy(h => h.Id)
            .ToListAsync();

        var registrosPorTarefa = registros
            .GroupBy(h => h.TarefaId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<HistoricoStatusResponse>)g
                    .Select(h => new HistoricoStatusResponse(h.StatusAnterior, h.StatusNovo, h.AlteradoEm))
                    .ToList());

        return tarefas
            .Select(t =>
            {
                var hist = registrosPorTarefa.TryGetValue(t.Id, out var lista)
                    ? lista
                    : Array.Empty<HistoricoStatusResponse>();
                return new TarefaHistoricoResponse(
                    t.Id,
                    t.Titulo,
                    t.Status,
                    t.Categoria,
                    t.CategoriaCor,
                    t.Prazo,
                    t.CriadoEm,
                    t.ConcluidoEm,
                    t.TarefaPaiId,
                    hist);
            })
            .OrderByDescending(t => t.Historico.Count > 0 ? t.Historico[^1].AlteradoEm : t.CriadoEm)
            .ThenByDescending(t => t.TarefaId)
            .ToList();
    }

    // US12 - Histórico de status da tarefa, do registro mais antigo para o mais novo.
    [HttpGet("{id:int}/historico")]
    public async Task<ActionResult<List<HistoricoStatusResponse>>> Historico(int id)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        var existe = await _db.Tarefas.AnyAsync(t => t.Id == id && t.UsuarioId == usuarioId);
        if (!existe)
            return NotFound(new ErroResponse("Tarefa não encontrada."));

        return await _db.HistoricosStatus
            .Where(h => h.TarefaId == id)
            .OrderBy(h => h.AlteradoEm)
            .ThenBy(h => h.Id)
            .Select(h => new HistoricoStatusResponse(h.StatusAnterior, h.StatusNovo, h.AlteradoEm))
            .ToListAsync();
    }

    // US13 - Lembretes valendo agora: tarefas abertas cujo prazo está dentro da antecedência escolhida.
    [HttpGet("lembretes")]
    public async Task<ActionResult<List<LembreteResponse>>> Lembretes()
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        var agora = DateTime.Now;
        var candidatas = await _db.Tarefas
            .Where(t => t.UsuarioId == usuarioId
                && t.LembreteMin != null
                && t.LembreteDispensadoEm == null
                && (t.Status == StatusTarefa.Pendente || t.Status == StatusTarefa.EmAndamento)
                && t.Prazo > agora)
            .ToListAsync();

        // A regra de quando lembrar fica na classe Tarefa.
        return candidatas
            .Where(t => t.DeveLembrar(agora))
            .OrderBy(t => t.Prazo)
            .Select(t => new LembreteResponse(t.Id, t.Titulo, t.Prazo, t.LembreteMin!.Value, t.MomentoDoLembrete()!.Value))
            .ToList();
    }

    // US13 - Dispensa o lembrete da tarefa. Se o prazo ou a antecedência mudarem, ele volta a valer.
    [HttpPost("{id:int}/lembrete/dispensar")]
    public async Task<IActionResult> DispensarLembrete(int id)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        var tarefa = await _db.Tarefas.FirstOrDefaultAsync(t => t.Id == id && t.UsuarioId == usuarioId);
        if (tarefa is null)
            return NotFound(new ErroResponse("Tarefa não encontrada."));

        try
        {
            tarefa.DispensarLembrete();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ErroResponse(ex.Message));
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TarefaResponse>> Obter(int id)
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        var tarefa = await Consultar(usuarioId, id).FirstOrDefaultAsync();
        if (tarefa is null) return NotFound();

        return tarefa;
    }

    // US09 - Compara as tarefas principais abertas com os blocos semanais de tempo livre.
    [HttpGet("sobrecarga-semana")]
    public async Task<ActionResult<SobrecargaSemanaResponse>> SobrecargaDaSemana()
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        var hoje = DateOnly.FromDateTime(DateTime.Now);
        var diasDesdeSegunda = ((int)hoje.DayOfWeek + 6) % 7;
        var inicioSemana = hoje.AddDays(-diasDesdeSegunda);
        var fimSemana = inicioSemana.AddDays(6);
        var inicioLocal = inicioSemana.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local);
        var fimExclusivoLocal = inicioSemana.AddDays(7).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local);

        var tempoEstimadoMin = await _db.Tarefas
            .Where(t => t.UsuarioId == usuarioId
                && t.TarefaPaiId == null
                && (t.Status == StatusTarefa.Pendente || t.Status == StatusTarefa.EmAndamento)
                && t.Prazo >= inicioLocal && t.Prazo < fimExclusivoLocal)
            .SumAsync(t => (int?)t.EstimativaMin) ?? 0;

        // Os blocos da US08 se repetem semanalmente; somar todos dá a disponibilidade desta semana.
        var blocos = await _db.Disponibilidades
            .Where(d => d.UsuarioId == usuarioId)
            .Select(d => new { d.HoraInicio, d.HoraFim })
            .ToListAsync();
        var tempoLivreMin = blocos.Sum(b => (int)(b.HoraFim - b.HoraInicio).TotalMinutes);
        var sobrecargaMin = Math.Max(0, tempoEstimadoMin - tempoLivreMin);

        return new SobrecargaSemanaResponse(
            inicioSemana, fimSemana, tempoEstimadoMin, tempoLivreMin, sobrecargaMin);
    }

    // Lista as tarefas do usuário, para conferir o que foi cadastrado.
    [HttpGet]
    public async Task<ActionResult<List<TarefaResponse>>> Listar()
    {
        if (UsuarioAtual.Id is not int usuarioId)
            return NaoIdentificado();

        return await Consultar(usuarioId).ToListAsync();
    }

    // Campos que a classe Tarefa não confere sozinha (cadastro e edição).
    private static ErroResponse? ConferirCampos(CriarTarefaRequest req)
    {
        if (req.Titulo is not null && req.Titulo.Length > TamanhoMaximoTitulo)
            return new ErroResponse($"O título pode ter no máximo {TamanhoMaximoTitulo} caracteres.");
        if (req.Prazo is null)
            return new ErroResponse("O prazo é obrigatório.");
        if (req.Criticidade is null || !Enum.IsDefined(req.Criticidade.Value))
            return new ErroResponse("Informe a criticidade.");
        if (req.Complexidade is null || !Enum.IsDefined(req.Complexidade.Value))
            return new ErroResponse("Informe a complexidade.");
        if (req.Prioridade is null || !Enum.IsDefined(req.Prioridade.Value))
            return new ErroResponse("Informe a prioridade.");
        return null;
    }

    // A classe Tarefa compara o prazo com o horário local.
    private static DateTime PrazoLocal(DateTime prazo) =>
        prazo.Kind == DateTimeKind.Utc ? prazo.ToLocalTime() : prazo;

    // Tarefas do usuário (ou só uma, se informar o id), já com o nome da categoria, por ordem de prazo.
    private IQueryable<TarefaResponse> Consultar(int usuarioId, int? tarefaId = null) =>
        from t in _db.Tarefas
        join c in _db.Categorias on t.CategoriaId equals c.Id
        where t.UsuarioId == usuarioId && (tarefaId == null || t.Id == tarefaId)
        orderby t.Prazo
        select new TarefaResponse(
            t.Id, t.Titulo, t.Descricao, t.Prazo, t.EstimativaMin,
            c.Id, c.Nome, t.Criticidade, t.Complexidade, t.Prioridade, t.Status, t.CriadoEm,
            t.Subtarefas.Select(sub => sub.Id).ToList(),
            t.TarefaPaiId, t.ConcluidoEm, t.TempoRealMin,
            t.Subtarefas.Sum(sub => sub.EstimativaMin),
            t.Subtarefas.Count(sub => sub.Status == StatusTarefa.Concluida),
            t.Subtarefas.Count(sub => sub.Status == StatusTarefa.Pendente || sub.Status == StatusTarefa.EmAndamento),
            t.LembreteMin);
}
