using ConexaoSolidaria.Web.Servicos;

namespace ConexaoSolidaria.Web.Tests;

public class FormatosTests
{
    [Theory]
    [InlineData("/doar/1", "/doar/1")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://exemplo.com", "/")]
    [InlineData("//exemplo.com", "/")]
    [InlineData("/\\exemplo.com", "/")]
    [InlineData("/\t/exemplo.com", "/")]
    public void Login_so_volta_para_caminhos_deste_site(string? url, string esperado) =>
        Assert.Equal(esperado, Formatos.CaminhoLocal(url));

    [Fact]
    public void Datas_do_formulario_valem_o_dia_inteiro_em_Sao_Paulo()
    {
        var dia = new DateOnly(2026, 12, 31);

        Assert.Equal(DateTimeOffset.Parse("2026-12-31T03:00:00Z"), Formatos.InicioDoDia(dia));
        Assert.Equal(DateTimeOffset.Parse("2027-01-01T02:59:59Z"), Formatos.FimDoDia(dia));
        Assert.Equal(dia, Formatos.DiaLocal(Formatos.FimDoDia(dia)));
    }

    [Theory]
    [InlineData(0, 5000, 0)]
    [InlineData(4999.99, 5000, 99)]
    [InlineData(5000, 5000, 100)]
    [InlineData(7500, 5000, 150)]
    public void Percentual_so_chega_a_100_com_a_meta_atingida(decimal total, decimal meta, int esperado) =>
        Assert.Equal(esperado, Formatos.Percentual(total, meta));
}
