using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Controllers;

public record CampanhaPublicaResponse(Guid Id, string Titulo, decimal MetaFinanceira, decimal ValorTotalArrecadado);

[ApiController]
[Route("api/transparencia")]
public class TransparenciaController(CampanhasDbContext db, TotaisArrecadados totais) : ControllerBase
{
    /// <summary>Consulta pública das campanhas ativas, com o total já processado pelo Worker.</summary>
    [HttpGet("campanhas")]
    public async Task<IReadOnlyList<CampanhaPublicaResponse>> Listar(CancellationToken ct)
    {
        var campanhas = await db.Campanhas.AsNoTracking()
            .Where(c => c.Status == StatusCampanha.Ativa)
            .OrderBy(c => c.DataFim)
            .Select(c => new { c.Id, c.Titulo, c.MetaFinanceira })
            .ToListAsync(ct);

        var arrecadado = await totais.ObterAsync(campanhas.Select(c => c.Id).ToArray(), ct);

        return campanhas
            .Select(c => new CampanhaPublicaResponse(
                c.Id, c.Titulo, c.MetaFinanceira, arrecadado.GetValueOrDefault(c.Id)))
            .ToList();
    }
}
