using ConexaoSolidaria.Api.Dominio;

namespace ConexaoSolidaria.Api.Tests;

public class CpfTests
{
    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("52998224725")]
    [InlineData(" 52998224725 ")]
    public void Aceita_cpf_valido_e_guarda_so_digitos(string entrada)
    {
        Assert.True(Cpf.TentarNormalizar(entrada, out var cpf));
        Assert.Equal("52998224725", cpf);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("52998224724")]
    [InlineData("11111111111")]
    [InlineData("5299822472")]
    [InlineData("529-982-247.25")]
    [InlineData("5299822472a")]
    public void Recusa_cpf_invalido(string? entrada) =>
        Assert.False(Cpf.TentarNormalizar(entrada, out _));
}
