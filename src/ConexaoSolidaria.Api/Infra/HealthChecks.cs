using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Mensageria;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ConexaoSolidaria.Api.Infra;

public class BancoHealthCheck(InicializadorDoBanco inicializador, CampanhasDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default) =>
        inicializador.Concluido && await db.Database.CanConnectAsync(ct)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Banco de campanhas indisponível.");
}

public class BrokerHealthCheck(PublicadorDeDoacoes publicador) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await publicador.VerificarConexaoAsync(ct);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("RabbitMQ indisponível.", ex);
        }
    }
}

public class TotaisHealthCheck(TotaisArrecadados totais) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await totais.VerificarConexaoAsync(ct);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("Banco de doações indisponível.", ex);
        }
    }
}
