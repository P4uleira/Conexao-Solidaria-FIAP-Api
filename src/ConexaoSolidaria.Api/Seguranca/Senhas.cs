using System.Text;

namespace ConexaoSolidaria.Api.Seguranca;

public static class Senhas
{
    public const int TamanhoMinimo = 8;

    /// <summary>O BCrypt ignora o que passa de 72 bytes, então senhas maiores são recusadas.</summary>
    public const int BytesMaximos = 72;

    private static readonly string HashFicticio = GerarHash(Guid.NewGuid().ToString());

    public static bool TamanhoValido(string senha) =>
        senha.Length >= TamanhoMinimo && Encoding.UTF8.GetByteCount(senha) <= BytesMaximos;

    public static string GerarHash(string senha) => BCrypt.Net.BCrypt.HashPassword(senha, workFactor: 11);

    /// <summary>
    /// Com hash nulo (usuário inexistente) faz o mesmo trabalho e devolve falso, para que o
    /// tempo de resposta do login não revele quais emails existem.
    /// </summary>
    public static bool Verificar(string senha, string? hash)
    {
        var confere = BCrypt.Net.BCrypt.Verify(senha, hash ?? HashFicticio);
        return confere && hash is not null;
    }
}
