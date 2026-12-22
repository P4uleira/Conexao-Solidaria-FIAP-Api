using ConexaoSolidaria.Api.Seguranca;

namespace ConexaoSolidaria.Api.Tests;

public class SenhasTests
{
    [Fact]
    public void Guarda_hash_e_confere_senha()
    {
        var hash = Senhas.GerarHash("SenhaForte1");

        Assert.DoesNotContain("SenhaForte1", hash);
        Assert.True(Senhas.Verificar("SenhaForte1", hash));
        Assert.False(Senhas.Verificar("outra", hash));
        Assert.False(Senhas.Verificar("SenhaForte1", null));
    }

    [Fact]
    public void Limita_o_tamanho()
    {
        Assert.False(Senhas.TamanhoValido("1234567"));
        Assert.True(Senhas.TamanhoValido("12345678"));
        Assert.False(Senhas.TamanhoValido(new string('a', 73)));
    }
}
