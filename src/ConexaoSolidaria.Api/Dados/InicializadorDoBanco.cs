using ConexaoSolidaria.Api.Dominio;
using ConexaoSolidaria.Api.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConexaoSolidaria.Api.Dados;

public class GestorInicialOptions
{
    public const string Secao = "GestorInicial";

    public string Email { get; set; } = "";
    public string Senha { get; set; } = "";
}

/// <summary>
/// Aplica as migrações e cria o primeiro GestorONG. Tenta de novo até o banco responder,
/// porque os contêineres podem subir em qualquer ordem.
/// </summary>
public class InicializadorDoBanco(
    IServiceScopeFactory scopes,
    IOptions<GestorInicialOptions> gestor,
    ILogger<InicializadorDoBanco> logger) : BackgroundService
{
    public bool Concluido { get; private set; }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!Concluido)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<CampanhasDbContext>();
                await db.Database.MigrateAsync(ct);
                await CriarGestorInicialAsync(db, ct);
                Concluido = true;
                logger.LogInformation("Banco de campanhas pronto.");
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Banco de campanhas indisponível. Nova tentativa em 3 segundos.");
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }

    private async Task CriarGestorInicialAsync(CampanhasDbContext db, CancellationToken ct)
    {
        var (email, senha) = (gestor.Value.Email, gestor.Value.Senha);
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            logger.LogWarning("GestorInicial não configurado. Nenhum gestor foi criado.");
            return;
        }

        var emailNormalizado = Usuario.NormalizarEmail(email);
        if (await db.Usuarios.AnyAsync(u => u.Email == emailNormalizado, ct))
            return;

        db.Usuarios.Add(Usuario.NovoGestor("Gestor inicial", email, Senhas.GerarHash(senha)));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.EhViolacaoDeUnicidade())
        {
            // Outra réplica criou o gestor ao mesmo tempo.
        }
    }
}
