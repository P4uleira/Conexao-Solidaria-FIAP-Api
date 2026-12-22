namespace ConexaoSolidaria.Api.Dominio;

/// <summary>Violação de regra de negócio. A API responde 422 com a mensagem.</summary>
public class RegraDeNegocioException(string mensagem) : Exception(mensagem);
