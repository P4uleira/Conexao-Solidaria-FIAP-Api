using System.ComponentModel.DataAnnotations;
using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Dominio;
using ConexaoSolidaria.Api.Mensageria;
using ConexaoSolidaria.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Prometheus;

namespace ConexaoSolidaria.Api.Controllers;

public record DoacaoRequest(
    [Required(ErrorMessage = "Informe a campanha.")] Guid? IdCampanha,
    [Required(ErrorMessage = "Informe o valor da doação.")] decimal? ValorDoacao);

public record DoacaoResponse(Guid IdDoacao, string Situacao);

[ApiController]
[Route("api/doacoes")]
[Authorize(Roles = Perfis.Doador)]
public class DoacoesController(CampanhasDbContext db, IPublicadorDeDoacoes publicador, TimeProvider relogio)
    : ControllerBase
{
    private static readonly Counter Recebidas = Metrics.CreateCounter(
        "doacoes_recebidas_total", "Doações aceitas pela API e confirmadas pelo broker.");

    /// <summary>
    /// Recebe a intenção de doação e publica o evento. A API não grava nem soma o valor:
    /// quem atualiza o total é o Worker.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DoacaoResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Doar(DoacaoRequest request, CancellationToken ct)
    {
        var agora = relogio.GetUtcNow();
        var valor = request.ValorDoacao!.Value;
        Dinheiro.Validar(valor, "O valor da doação");

        var campanha = await db.Campanhas.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == request.IdCampanha!.Value, ct);
        if (campanha is null)
            return Problem("Campanha não encontrada.", statusCode: StatusCodes.Status404NotFound);
        campanha.GarantirQueRecebeDoacao(agora);

        var doadorId = Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);
        var evento = new DoacaoRecebidaEvent(Guid.CreateVersion7(), campanha.Id, doadorId, valor, agora);
        await publicador.PublicarAsync(evento, ct);
        Recebidas.Inc();

        return Accepted(new DoacaoResponse(evento.DoacaoId, "Em processamento"));
    }
}
