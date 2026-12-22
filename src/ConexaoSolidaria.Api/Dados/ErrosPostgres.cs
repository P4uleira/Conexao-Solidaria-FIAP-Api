using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ConexaoSolidaria.Api.Dados;

public static class ErrosPostgres
{
    public static bool EhViolacaoDeUnicidade(this DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
