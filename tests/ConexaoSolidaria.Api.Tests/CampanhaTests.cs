using ConexaoSolidaria.Api.Dominio;

namespace ConexaoSolidaria.Api.Tests;

public class CampanhaTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static Campanha Criar(DateTimeOffset? inicio = null, DateTimeOffset? fim = null, decimal meta = 1000m,
        StatusCampanha status = StatusCampanha.Ativa) =>
        Campanha.Criar("Natal", "Brinquedos", inicio ?? Agora, fim ?? Agora.AddDays(30), meta, status, Agora);

    private static void Editar(Campanha c, DateTimeOffset fim, StatusCampanha status, DateTimeOffset agora) =>
        c.Editar("Natal", "Brinquedos", Agora, fim, 1000m, status, agora);

    [Fact]
    public void Nao_cria_com_termino_no_passado() =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(inicio: Agora.AddDays(-10), fim: Agora.AddSeconds(-1)));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.001)]
    public void Nao_cria_com_meta_invalida(double meta) =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(meta: (decimal)meta));

    [Fact]
    public void Nao_cria_com_termino_antes_do_inicio() =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(inicio: Agora.AddDays(5), fim: Agora.AddDays(4)));

    [Fact]
    public void Campanha_vencida_pode_ser_concluida_mas_nao_continuar_ativa()
    {
        var campanha = Criar(fim: Agora.AddDays(1));
        var depois = Agora.AddDays(2);

        Assert.Throws<RegraDeNegocioException>(() =>
            Editar(campanha, campanha.DataFim, StatusCampanha.Ativa, depois));
        Editar(campanha, campanha.DataFim, StatusCampanha.Concluida, depois);

        Assert.Equal(StatusCampanha.Concluida, campanha.Status);
    }

    [Fact]
    public void Ativa_dentro_do_prazo_recebe_doacao() => Criar().GarantirQueRecebeDoacao(Agora);

    [Theory]
    [InlineData(StatusCampanha.Concluida)]
    [InlineData(StatusCampanha.Cancelada)]
    public void Encerrada_ou_cancelada_nao_recebe_doacao(StatusCampanha status) =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(status: status).GarantirQueRecebeDoacao(Agora));

    [Fact]
    public void Ativa_com_prazo_vencido_nao_recebe_doacao() =>
        Assert.Throws<RegraDeNegocioException>(() =>
            Criar(fim: Agora.AddDays(1)).GarantirQueRecebeDoacao(Agora.AddDays(2)));
}
