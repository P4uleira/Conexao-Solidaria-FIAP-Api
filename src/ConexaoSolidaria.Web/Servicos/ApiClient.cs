using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConexaoSolidaria.Web.Servicos;

/// <summary>Erro que pode ser mostrado ao usuário como está.</summary>
public class ApiException(string mensagem) : Exception(mensagem);

public class SessaoExpiradaException : Exception;

public class ApiClient(HttpClient http, IHttpContextAccessor contexto, ILogger<ApiClient> logger)
{
    public const string ClaimToken = "token";

    private const string Indisponivel = "O serviço está indisponível no momento. Tente de novo em instantes.";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Task<List<CampanhaPublica>> CampanhasAtivasAsync() =>
        LerAsync<List<CampanhaPublica>>(HttpMethod.Get, "api/transparencia/campanhas");

    public async Task<Sessao> EntrarAsync(string email, string senha)
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "api/auth/login", new { email, senha }, comToken: false);
        return await CorpoAsync<Sessao>(resposta);
    }

    public async Task CadastrarDoadorAsync(string nomeCompleto, string email, string cpf, string senha)
    {
        using var _ = await EnviarAsync(HttpMethod.Post, "api/doadores",
            new { nomeCompleto, email, cpf, senha }, comToken: false);
    }

    public async Task DoarAsync(Guid idCampanha, decimal valorDoacao)
    {
        using var _ = await EnviarAsync(HttpMethod.Post, "api/doacoes", new { idCampanha, valorDoacao });
    }

    public Task<List<Campanha>> CampanhasAsync() => LerAsync<List<Campanha>>(HttpMethod.Get, "api/campanhas");

    public Task<Campanha> CampanhaAsync(Guid id) => LerAsync<Campanha>(HttpMethod.Get, $"api/campanhas/{id}");

    public Task CriarCampanhaAsync(DadosCampanha dados) =>
        LerAsync<Campanha>(HttpMethod.Post, "api/campanhas", dados);

    public Task EditarCampanhaAsync(Guid id, DadosCampanha dados) =>
        LerAsync<Campanha>(HttpMethod.Put, $"api/campanhas/{id}", dados);

    private async Task<T> LerAsync<T>(HttpMethod metodo, string rota, object? corpo = null)
    {
        using var resposta = await EnviarAsync(metodo, rota, corpo);
        return await CorpoAsync<T>(resposta);
    }

    private static async Task<T> CorpoAsync<T>(HttpResponseMessage resposta) =>
        await resposta.Content.ReadFromJsonAsync<T>(Json) ?? throw new ApiException(Indisponivel);

    private async Task<HttpResponseMessage> EnviarAsync(
        HttpMethod metodo, string rota, object? corpo = null, bool comToken = true)
    {
        using var pedido = new HttpRequestMessage(metodo, rota);
        if (corpo is not null)
            pedido.Content = JsonContent.Create(corpo, options: Json);

        var token = comToken ? contexto.HttpContext?.User.FindFirst(ClaimToken)?.Value : null;
        if (token is not null)
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage resposta;
        try
        {
            resposta = await http.SendAsync(pedido);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Falha ao chamar a API.");
            throw new ApiException(Indisponivel);
        }

        if (resposta.IsSuccessStatusCode)
            return resposta;

        using (resposta)
        {
            if (resposta.StatusCode == HttpStatusCode.Unauthorized && token is not null)
                throw new SessaoExpiradaException();
            throw new ApiException(await MensagemAsync(resposta));
        }
    }

    private static async Task<string> MensagemAsync(HttpResponseMessage resposta)
    {
        if (resposta.StatusCode is HttpStatusCode.NotFound)
            return "Campanha não encontrada.";
        if (resposta.StatusCode is HttpStatusCode.Forbidden)
            return "Seu perfil não permite esta ação.";

        try
        {
            var problema = await resposta.Content.ReadFromJsonAsync<Problema>(Json);
            if (problema?.Errors is { Count: > 0 } erros)
                return string.Join(" ", erros.Values.SelectMany(m => m));
            // O login usa o detalhe; erros 500 não trazem detalhe e caem na mensagem padrão.
            return problema?.Detail ?? Indisponivel;
        }
        catch (JsonException)
        {
            return Indisponivel;
        }
    }

    private record Problema(string? Detail, Dictionary<string, string[]>? Errors);
}
