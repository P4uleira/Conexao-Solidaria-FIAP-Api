using System.ComponentModel.DataAnnotations;
using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Dominio;
using ConexaoSolidaria.Api.Seguranca;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Controllers;

public record CadastroDoadorRequest(
    [Required(ErrorMessage = "Informe o nome completo."), StringLength(150)] string? NomeCompleto,
    [Required(ErrorMessage = "Informe o email."), EmailAddress(ErrorMessage = "Email inválido."), StringLength(254)]
    string? Email,
    [Required(ErrorMessage = "Informe o CPF.")] string? Cpf,
    [Required(ErrorMessage = "Informe a senha.")] string? Senha);

public record DoadorResponse(Guid Id, string NomeCompleto, string Email);

[ApiController]
[Route("api/doadores")]
public class DoadoresController(CampanhasDbContext db) : ControllerBase
{
    /// <summary>Cadastro público. O perfil criado é sempre Doador.</summary>
    [HttpPost]
    [ProducesResponseType<DoadorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cadastrar(CadastroDoadorRequest request, CancellationToken ct)
    {
        if (!Cpf.TentarNormalizar(request.Cpf, out var cpf))
            ModelState.AddModelError(nameof(request.Cpf), "CPF inválido.");
        if (!Senhas.TamanhoValido(request.Senha!))
            ModelState.AddModelError(nameof(request.Senha),
                $"A senha deve ter pelo menos {Senhas.TamanhoMinimo} caracteres e no máximo {Senhas.BytesMaximos} bytes.");
        if (!ModelState.IsValid)
            return ValidationProblem();

        var doador = Usuario.NovoDoador(request.NomeCompleto!, request.Email!, cpf, Senhas.GerarHash(request.Senha!));
        db.Usuarios.Add(doador);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.EhViolacaoDeUnicidade())
        {
            return Problem("Já existe um cadastro com este email.", statusCode: StatusCodes.Status409Conflict);
        }

        return StatusCode(StatusCodes.Status201Created,
            new DoadorResponse(doador.Id, doador.NomeCompleto, doador.Email));
    }
}
