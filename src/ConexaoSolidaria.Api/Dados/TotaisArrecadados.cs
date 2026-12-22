using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace ConexaoSolidaria.Api.Dados;

public class TotaisIndisponiveisException(Exception causa)
    : Exception("Não foi possível consultar os valores arrecadados agora. Tente novamente em instantes.", causa);

/// <summary>
/// Leitura dos totais mantidos pelo Worker no banco doacoes_db (MongoDB).
/// A API não tem nenhum código que escreva nesse banco.
/// </summary>
public sealed class TotaisArrecadados : IDisposable
{
    private readonly MongoClient _cliente;
    private readonly IMongoDatabase _banco;
    private readonly IMongoCollection<TotalCampanha> _totais;

    public TotaisArrecadados(string connectionString)
    {
        var url = MongoUrl.Create(connectionString);
        if (string.IsNullOrEmpty(url.DatabaseName))
            throw new InvalidOperationException("ConnectionStrings__Doacoes deve incluir o nome do banco.");

        var settings = MongoClientSettings.FromUrl(url);
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(4);
        _cliente = new MongoClient(settings);
        _banco = _cliente.GetDatabase(url.DatabaseName);
        _totais = _banco.GetCollection<TotalCampanha>("totais_campanha");
    }

    /// <summary>Campanhas sem doação processada não aparecem no resultado.</summary>
    public async Task<IReadOnlyDictionary<Guid, decimal>> ObterAsync(IReadOnlyCollection<Guid> campanhas,
        CancellationToken ct)
    {
        if (campanhas.Count == 0)
            return new Dictionary<Guid, decimal>();

        try
        {
            var totais = await _totais.Find(Builders<TotalCampanha>.Filter.In(t => t.CampanhaId, campanhas))
                .ToListAsync(ct);
            return totais.ToDictionary(t => t.CampanhaId, t => t.ValorTotal);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            throw new TotaisIndisponiveisException(ex);
        }
    }

    /// <summary>Usado pelo /health/ready. Lança exceção se o banco não responder.</summary>
    public Task VerificarConexaoAsync(CancellationToken ct) =>
        _banco.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: ct);

    public void Dispose() => _cliente.Dispose();

    [BsonIgnoreExtraElements]
    private sealed class TotalCampanha
    {
        [BsonId, BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid CampanhaId { get; set; }

        [BsonElement("valorTotal"), BsonRepresentation(BsonType.Decimal128)]
        public decimal ValorTotal { get; set; }
    }
}
