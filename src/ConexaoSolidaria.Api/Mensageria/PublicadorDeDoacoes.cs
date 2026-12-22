using System.Text.Json;
using ConexaoSolidaria.Contracts;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace ConexaoSolidaria.Api.Mensageria;

public class BrokerIndisponivelException(Exception causa)
    : Exception("Não foi possível registrar a doação agora. Tente novamente em instantes.", causa);

public interface IPublicadorDeDoacoes
{
    /// <summary>Só retorna depois que o broker confirma ter guardado a mensagem.</summary>
    Task PublicarAsync(DoacaoRecebidaEvent evento, CancellationToken ct);
}

public sealed class PublicadorDeDoacoes(IOptions<RabbitMqOptions> options) : IPublicadorDeDoacoes, IAsyncDisposable
{
    private static readonly TimeSpan TempoLimite = TimeSpan.FromSeconds(10);

    private readonly SemaphoreSlim _trava = new(1, 1);
    private IConnection? _conexao;

    public async Task PublicarAsync(DoacaoRecebidaEvent evento, CancellationToken ct)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TempoLimite);

        try
        {
            var conexao = await ObterConexaoAsync(limite.Token);
            await using var canal = await conexao.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                limite.Token);

            var propriedades = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                MessageId = evento.DoacaoId.ToString(),
                Type = nameof(DoacaoRecebidaEvent),
            };

            // Com "mandatory" e confirmação ligados, esta chamada lança exceção se a
            // mensagem não chegar a nenhuma fila ou se o broker a recusar.
            await canal.BasicPublishAsync(
                TopologiaDoacoes.Exchange,
                routingKey: "",
                mandatory: true,
                basicProperties: propriedades,
                body: JsonSerializer.SerializeToUtf8Bytes(evento, JsonSerializerOptions.Web),
                cancellationToken: limite.Token);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            throw new BrokerIndisponivelException(ex);
        }
    }

    /// <summary>Usado pelo /health/ready. Lança exceção se o broker não responder.</summary>
    public async Task VerificarConexaoAsync(CancellationToken ct) => await ObterConexaoAsync(ct);

    private async Task<IConnection> ObterConexaoAsync(CancellationToken ct)
    {
        if (_conexao is { IsOpen: true } aberta)
            return aberta;

        await _trava.WaitAsync(ct);
        try
        {
            if (_conexao is { IsOpen: true } abertaPorOutro)
                return abertaPorOutro;

            if (_conexao is not null)
            {
                await _conexao.DisposeAsync();
                _conexao = null;
            }

            var nova = await options.Value.CriarFactory("conexao-solidaria-api").CreateConnectionAsync(ct);
            try
            {
                await using var canal = await nova.CreateChannelAsync(cancellationToken: ct);
                await TopologiaDoacoes.DeclararAsync(canal, ct);
            }
            catch
            {
                await nova.DisposeAsync();
                throw;
            }

            _conexao = nova;
            return nova;
        }
        finally
        {
            _trava.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_conexao is not null)
            await _conexao.DisposeAsync();
        _trava.Dispose();
    }
}
