using System.Security.Claims;
using System.Text;
using ConexaoSolidaria.Api.Dominio;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ConexaoSolidaria.Api.Seguranca;

public class GeradorDeToken(IOptions<JwtOptions> options, TimeProvider relogio)
{
    public const string ClaimPerfil = "role";

    public (string Token, DateTimeOffset ExpiraEm) Gerar(Usuario usuario)
    {
        var jwt = options.Value;
        var agora = relogio.GetUtcNow();
        var expiraEm = agora.AddMinutes(jwt.ExpiracaoMinutos);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = agora.UtcDateTime,
            NotBefore = agora.UtcDateTime,
            Expires = expiraEm.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
                new Claim(ClaimPerfil, usuario.Perfil),
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256),
        });

        return (token, expiraEm);
    }
}
