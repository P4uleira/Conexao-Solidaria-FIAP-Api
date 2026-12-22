namespace ConexaoSolidaria.Api.Dominio;

public static class Perfis
{
    public const string GestorOng = "GestorONG";
    public const string Doador = "Doador";
}

public class Usuario
{
    public Guid Id { get; private set; }
    public string NomeCompleto { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string? Cpf { get; private set; }
    public string SenhaHash { get; private set; } = "";
    public string Perfil { get; private set; } = "";

    private Usuario() { }

    public static Usuario NovoDoador(string nome, string email, string cpf, string senhaHash) =>
        Novo(nome, email, cpf, senhaHash, Perfis.Doador);

    public static Usuario NovoGestor(string nome, string email, string senhaHash) =>
        Novo(nome, email, null, senhaHash, Perfis.GestorOng);

    public static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

    private static Usuario Novo(string nome, string email, string? cpf, string senhaHash, string perfil) => new()
    {
        Id = Guid.CreateVersion7(),
        NomeCompleto = nome.Trim(),
        Email = NormalizarEmail(email),
        Cpf = cpf,
        SenhaHash = senhaHash,
        Perfil = perfil,
    };
}
