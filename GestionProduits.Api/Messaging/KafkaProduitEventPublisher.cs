using System;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace GestionProduits.Api.Messaging;

public interface IProduitEventPublisher
{
    void Publish(ProduitEvent evt);
}

public sealed class KafkaProduitEventPublisher : IProduitEventPublisher, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IProducer<string, string> _producer;
    private readonly string _topic;
    private readonly ILogger<KafkaProduitEventPublisher> _logger;

    public KafkaProduitEventPublisher(IOptions<KafkaOptions> options, ILogger<KafkaProduitEventPublisher> logger)
    {
        _topic = options.Value.Topic;
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            Acks = Acks.All,            // le broker confirme l'écriture
            EnableIdempotence = true,   // pas de doublon en cas de nouvel essai réseau
            MessageTimeoutMs = 10000    // abandon après 10 s si Kafka est indisponible
        };

        _producer = new ProducerBuilder<string, string>(config)
            .SetErrorHandler((_, e) => _logger.LogWarning("Kafka (producteur) : {Reason}", e.Reason))
            .Build();
    }

    // Envoi asynchrone : la requête HTTP n'attend pas Kafka
    public void Publish(ProduitEvent evt)
    {
        var message = new Message<string, string>
        {
            Key = evt.ProduitId.ToString(),
            Value = JsonSerializer.Serialize(evt, JsonOptions)
        };

        try
        {
            _producer.Produce(_topic, message, report =>
            {
                if (report.Error.IsError)
                    _logger.LogError("Échec d'envoi de {EventType} pour le produit {ProduitId} (corrélation {CorrelationId}) : {Reason}",
                        evt.Type, evt.ProduitId, evt.CorrelationId, report.Error.Reason);
                else
                    _logger.LogInformation("Événement {EventType} publié pour le produit {ProduitId} (corrélation {CorrelationId}, partition {Partition}, offset {Offset})",
                        evt.Type, evt.ProduitId, evt.CorrelationId, report.Partition.Value, report.Offset.Value);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Impossible de publier {EventType} pour le produit {ProduitId}", evt.Type, evt.ProduitId);
        }
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));   // vide le tampon à l'arrêt
        _producer.Dispose();
    }
}