namespace ConexaoSolidaria.Api.Dominio;

public enum StatusCampanha
{
    Ativa,
    Concluida,
    Cancelada,
}

public class Campanha
{
    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = "";
    public string Descricao { get; private set; } = "";
    public DateTimeOffset DataInicio { get; private set; }
    public DateTimeOffset DataFim { get; private set; }
    public decimal MetaFinanceira { get; private set; }
    public StatusCampanha Status { get; private set; }

    private Campanha() { }

    public static Campanha Criar(string titulo, string descricao, DateTimeOffset inicio, DateTimeOffset fim,
        decimal meta, StatusCampanha status, DateTimeOffset agora)
    {
        if (fim < agora)
            throw new RegraDeNegocioException("A data de término não pode estar no passado.");

        var campanha = new Campanha { Id = Guid.CreateVersion7() };
        campanha.Aplicar(titulo, descricao, inicio, fim, meta, status);
        return campanha;
    }

    /// <summary>
    /// Uma campanha já vencida ainda pode ser concluída ou cancelada, mas não pode
    /// continuar ou voltar a ficar ativa com a data de término no passado.
    /// </summary>
    public void Editar(string titulo, string descricao, DateTimeOffset inicio, DateTimeOffset fim,
        decimal meta, StatusCampanha status, DateTimeOffset agora)
    {
        if (status == StatusCampanha.Ativa && fim < agora)
            throw new RegraDeNegocioException("A data de término de uma campanha ativa não pode estar no passado.");

        Aplicar(titulo, descricao, inicio, fim, meta, status);
    }

    public void GarantirQueRecebeDoacao(DateTimeOffset agora)
    {
        if (Status != StatusCampanha.Ativa)
            throw new RegraDeNegocioException("A campanha não está ativa e não recebe doações.");
        if (DataFim < agora)
            throw new RegraDeNegocioException("A campanha já foi encerrada e não recebe doações.");
    }

    private void Aplicar(string titulo, string descricao, DateTimeOffset inicio, DateTimeOffset fim,
        decimal meta, StatusCampanha status)
    {
        if (fim <= inicio)
            throw new RegraDeNegocioException("A data de término deve ser posterior à data de início.");
        Dinheiro.Validar(meta, "A meta financeira");

        Titulo = titulo.Trim();
        Descricao = descricao.Trim();
        DataInicio = inicio.ToUniversalTime();
        DataFim = fim.ToUniversalTime();
        MetaFinanceira = meta;
        Status = status;
    }
}
