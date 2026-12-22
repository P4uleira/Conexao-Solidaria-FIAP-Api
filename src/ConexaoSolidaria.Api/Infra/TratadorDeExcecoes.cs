using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Dominio;
using ConexaoSolidaria.Api.Mensageria;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConexaoSolidaria.Api.Infra;

/// <summary>Converte exceções conhecidas em ProblemDetails. As demais viram 500 sem expor detalhes.</summary>
public class TratadorDeExcecoes(IProblemDetailsService problemDetails, ILogger<TratadorDeExcecoes> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception excecao, CancellationToken ct)
    {
        var (status, titulo) = excecao switch
        {
            RegraDeNegocioException => (StatusCodes.Status422UnprocessableEntity, "Regra de negócio violada"),
            BrokerIndisponivelException => (StatusCodes.Status503ServiceUnavailable, "Serviço indisponível"),
            TotaisIndisponiveisException => (StatusCodes.Status503ServiceUnavailable, "Serviço indisponível"),
            _ => (0, ""),
        };
        if (status == 0)
            return false;

        if (status == StatusCodes.Status503ServiceUnavailable)
            logger.LogError(excecao, "Dependência indisponível.");

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails { Status = status, Title = titulo, Detail = excecao.Message },
        });
    }
}
