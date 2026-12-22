using System.ComponentModel.DataAnnotations;
using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Dominio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Controllers;

public record CampanhaRequest(
    [Required(ErrorMessage = "Informe o título."), StringLength(150)] string? Titulo,
    [Required(ErrorMessage = "Informe a descrição."), StringLength(2000)] string? Descricao,
    [Required(ErrorMessage = "Informe a data de início.")] DateTimeOffset? DataInicio,
    [Required(ErrorMessage = "Informe a data de término.")] DateTimeOffset? DataFim,
    [Required(ErrorMessage = "Informe a meta financeira.")] decimal? MetaFinanceira,
    [Required(ErrorMessage = "Informe o status: Ativa, Concluida ou Cancelada.")] StatusCampanha? Status);

public record CampanhaResponse(
    Guid Id, string Titulo, string Descricao, DateTimeOffset DataInicio, DateTimeOffset DataFim,
    decimal MetaFinanceira, StatusCampanha Status)
{
    public static CampanhaResponse De(Campanha c) =>
        new(c.Id, c.Titulo, c.Descricao, c.DataInicio, c.DataFim, c.MetaFinanceira, c.Status);
}

[ApiController]
[Route("api/campanhas")]
[Authorize(Roles = Perfis.GestorOng)]
public class CampanhasController(CampanhasDbContext db, TimeProvider relogio) : ControllerBase
{
    /// <summary>Cria uma campanha.</summary>
    [HttpPost]
    [ProducesResponseType<CampanhaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Criar(CampanhaRequest r, CancellationToken ct)
    {
        var campanha = Campanha.Criar(r.Titulo!, r.Descricao!, r.DataInicio!.Value, r.DataFim!.Value,
            r.MetaFinanceira!.Value, r.Status!.Value, relogio.GetUtcNow());

        db.Campanhas.Add(campanha);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Obter), new { id = campanha.Id }, CampanhaResponse.De(campanha));
    }

    /// <summary>Edita uma campanha. Todos os campos são substituídos.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<CampanhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Editar(Guid id, CampanhaRequest r, CancellationToken ct)
    {
        var campanha = await db.Campanhas.FindAsync([id], ct);
        if (campanha is null)
            return NotFound();

        campanha.Editar(r.Titulo!, r.Descricao!, r.DataInicio!.Value, r.DataFim!.Value,
            r.MetaFinanceira!.Value, r.Status!.Value, relogio.GetUtcNow());

        await db.SaveChangesAsync(ct);
        return Ok(CampanhaResponse.De(campanha));
    }

    /// <summary>Lista todas as campanhas, em qualquer status.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<CampanhaResponse>> Listar(CancellationToken ct)
    {
        var campanhas = await db.Campanhas.AsNoTracking().OrderBy(c => c.DataFim).ToListAsync(ct);
        return campanhas.Select(CampanhaResponse.De).ToList();
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CampanhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var campanha = await db.Campanhas.FindAsync([id], ct);
        return campanha is null ? NotFound() : Ok(CampanhaResponse.De(campanha));
    }
}
