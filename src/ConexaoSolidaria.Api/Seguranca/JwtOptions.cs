using System.ComponentModel.DataAnnotations;

namespace ConexaoSolidaria.Api.Seguranca;

public class JwtOptions
{
    public const string Secao = "Jwt";

    [Required, MinLength(32, ErrorMessage = "Jwt:Key deve ter pelo menos 32 caracteres.")]
    public string Key { get; set; } = "";

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    [Range(1, 1440)]
    public int ExpiracaoMinutos { get; set; } = 60;
}
