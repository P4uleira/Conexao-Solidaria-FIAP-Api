namespace ConexaoSolidaria.Api.Dominio;

public static class Dinheiro
{
    public const decimal Maximo = 1_000_000_000m;

    public static void Validar(decimal valor, string campo)
    {
        if (valor <= 0)
            throw new RegraDeNegocioException($"{campo} deve ser maior que zero.");
        if (valor > Maximo)
            throw new RegraDeNegocioException($"{campo} deve ser de no máximo {Maximo:0}.");
        if (decimal.Round(valor, 2) != valor)
            throw new RegraDeNegocioException($"{campo} deve ter no máximo duas casas decimais.");
    }
}
