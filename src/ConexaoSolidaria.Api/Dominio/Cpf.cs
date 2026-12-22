namespace ConexaoSolidaria.Api.Dominio;

public static class Cpf
{
    /// <summary>
    /// Aceita 000.000.000-00 ou só dígitos, confere os dígitos verificadores
    /// e devolve o CPF com 11 dígitos.
    /// </summary>
    public static bool TentarNormalizar(string? entrada, out string cpf)
    {
        cpf = "";
        var texto = entrada?.Trim() ?? "";

        if (texto.Length == 14 && texto[3] == '.' && texto[7] == '.' && texto[11] == '-')
            texto = string.Concat(texto.AsSpan(0, 3), texto.AsSpan(4, 3), texto.AsSpan(8, 3), texto.AsSpan(12, 2));

        if (texto.Length != 11 || !texto.All(char.IsAsciiDigit) || texto.Distinct().Count() == 1)
            return false;

        if (Digito(texto, 9) != texto[9] || Digito(texto, 10) != texto[10])
            return false;

        cpf = texto;
        return true;
    }

    private static char Digito(string cpf, int quantidade)
    {
        var soma = 0;
        for (var i = 0; i < quantidade; i++)
            soma += (cpf[i] - '0') * (quantidade + 1 - i);

        var resto = soma % 11;
        return (char)('0' + (resto < 2 ? 0 : 11 - resto));
    }
}
