using System.Globalization;

namespace ConexaoSolidaria.Web.Servicos;

public static class Formatos
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static string Reais(decimal valor) => valor.ToString("C", Brasil);

    public static string Dia(DateTimeOffset data) => DiaLocal(data).ToString("dd/MM/yyyy", Brasil);

    public static DateOnly DiaLocal(DateTimeOffset data) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(data, Fuso).DateTime);

    public static DateTimeOffset InicioDoDia(DateOnly dia) => NoFuso(dia.ToDateTime(TimeOnly.MinValue));

    /// <summary>A campanha recebe doações até o último segundo do dia de término.</summary>
    public static DateTimeOffset FimDoDia(DateOnly dia) => NoFuso(dia.ToDateTime(new TimeOnly(23, 59, 59)));

    /// <summary>Percentual da meta, arredondado para baixo: só mostra 100 quando a meta foi atingida.</summary>
    public static int Percentual(decimal total, decimal meta) =>
        meta <= 0 ? 0 : (int)Math.Min(Math.Floor(total / meta * 100), int.MaxValue);

    /// <summary>Só aceita caminhos deste site, para o login não redirecionar a outro endereço.</summary>
    public static string CaminhoLocal(string? url) =>
        url is ['/', ..] && !url.StartsWith("//") && !url.Contains('\\') && !url.Any(char.IsControl) ? url : "/";

    private static DateTimeOffset NoFuso(DateTime local) => new(local, Fuso.GetUtcOffset(local));
}
