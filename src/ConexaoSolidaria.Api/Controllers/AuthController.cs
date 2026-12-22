using System.ComponentModel.DataAnnotations;
using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Dominio;
using ConexaoSolidaria.Api.Seguranca;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Controllers;

public record LoginRequest(
    [Required(ErrorMessage = "Informe o email.")] string? Email,
    [Required(ErrorMessage = "Informe a senha.")] string? Senha);

public record LoginResponse(string Token, string Tipo, DateTimeOffset ExpiraEm, string Perfil);

[ApiController]
[Route("api/auth")]
public class AuthController(CampanhasDbContext db, GeradorDeToken tokens) : ControllerBase
{
    /// <summary>Autentica um GestorONG ou Doador e devolve o token JWT.</summary>
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var email = Usuario.NormalizarEmail(request.Email!);
        var usuario = await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, ct);

        if (!Senhas.Verificar(request.Senha!, usuario?.SenhaHash))
            return Problem("Email ou senha inválidos.", statusCode: StatusCodes.Status401Unauthorized);

        var (token, expiraEm) = tokens.Gerar(usuario!);
        return Ok(new LoginResponse(token, "Bearer", expiraEm, usuario!.Perfil));
    }
}
