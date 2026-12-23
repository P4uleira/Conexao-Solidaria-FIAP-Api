namespace ConexaoSolidaria.Web.Servicos;

public enum StatusCampanha
{
    Ativa,
    Concluida,
    Cancelada,
}

public record CampanhaPublica(Guid Id, string Titulo, decimal MetaFinanceira, decimal ValorTotalArrecadado);

public record Campanha(
    Guid Id, string Titulo, string Descricao, DateTimeOffset DataInicio, DateTimeOffset DataFim,
    decimal MetaFinanceira, StatusCampanha Status);

public record DadosCampanha(
    string Titulo, string Descricao, DateTimeOffset DataInicio, DateTimeOffset DataFim,
    decimal MetaFinanceira, StatusCampanha Status);

public record Sessao(string Token, DateTimeOffset ExpiraEm, string Perfil);

public static class Perfis
{
    public const string GestorOng = "GestorONG";
    public const string Doador = "Doador";
}
