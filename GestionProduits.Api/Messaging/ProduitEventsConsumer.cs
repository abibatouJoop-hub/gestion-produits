using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using GestionProduits.Api.Data;
using GestionProduits.Api.Models;
using Microsoft.Extensions.Options;
using Serilog.Context;

namespace GestionProduits.Api.Messaging;

public class ProduitEventsConsumer : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly KafkaOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProduitEventsConsumer> _logger;

    public ProduitEventsConsumer(IOptions<KafkaOptions> options,
        IServiceScopeFactory scopeFactory, ILogger<ProduitEventsConsumer> logger)
    {
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    // Consume() est bloquant : on le sort du fil de démarrage de l'application
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
        => Task.Run(() => RunAsync(stoppingToken), stoppingToken);

    private async Task RunAsync(CancellationToken ct)
    {
        await EnsureTopicAsync();

        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,   // un nouveau groupe relit tout l'historique
            EnableAutoCommit = false                      // on valide à la main, après traitement
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, e) => _logger.LogWarning("Kafka (consommateur) : {Reason}", e.Reason))
            .Build();

        consumer.Subscribe(_options.Topic);
        _logger.LogInformation("Consommateur Kafka démarré sur {Topic} (groupe {GroupId})",
            _options.Topic, _options.GroupId);

        try
        {
            while (!ct.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result = null;
                try
                {
                    result = consumer.Consume(ct);
                    if (result?.Message is null) continue;

                    await HandleAsync(result, ct);
                    consumer.Commit(result);   // valide l'offset : le message ne sera plus relu
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Erreur de consommation Kafka : {Reason}", ex.Error.Reason);
                }
                catch (OperationCanceledException)
                {
                    throw;   // arrêt normal, géré plus bas
                }
                catch (Exception ex)
                {
                    // Base indisponible, par exemple : on rejoue le même message dans 5 s
                    _logger.LogError(ex, "Traitement impossible, nouvel essai dans 5 s");
                    if (result is not null) consumer.Seek(result.TopicPartitionOffset);
                    await Task.Delay(TimeSpan.FromSeconds(5), ct);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // arrêt demandé
        }
        finally
        {
            consumer.Close();   // quitte proprement le groupe
            _logger.LogInformation("Consommateur Kafka arrêté");
        }
    }

    private async Task HandleAsync(ConsumeResult<string, string> result, CancellationToken ct)
    {
        ProduitEvent? evt;
        try
        {
            evt = JsonSerializer.Deserialize<ProduitEvent>(result.Message.Value, JsonOptions);
        }
        catch (JsonException ex)
        {
            // Message illisible : on l'ignore plutôt que de bloquer le consommateur
            _logger.LogError(ex, "Message ignoré (JSON invalide) à l'offset {Offset}", result.Offset.Value);
            return;
        }
        if (evt is null) return;

        // La corrélation et l'utilisateur de l'appel HTTP d'origine se retrouvent dans les logs
        using (LogContext.PushProperty("CorrelationId", evt.CorrelationId))
        using (LogContext.PushProperty("UserName", evt.Utilisateur))
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            db.Audits.Add(new AuditProduit
            {
                Type = evt.Type,
                ProduitId = evt.ProduitId,
                Nom = evt.Nom,
                Utilisateur = evt.Utilisateur,
                SurvenuLe = evt.SurvenuLe,
                CorrelationId = evt.CorrelationId
            });
            await db.SaveChangesAsync(ct);

            _logger.LogInformation("Événement {EventType} traité pour le produit {ProduitId} (partition {Partition}, offset {Offset})",
                evt.Type, evt.ProduitId, result.Partition.Value, result.Offset.Value);
        }
    }

    // Crée le topic avec 3 partitions s'il n'existe pas encore
    private async Task EnsureTopicAsync()
    {
        try
        {
            using var admin = new AdminClientBuilder(
                new AdminClientConfig { BootstrapServers = _options.BootstrapServers }).Build();

            await admin.CreateTopicsAsync(
                new[] { new TopicSpecification { Name = _options.Topic, NumPartitions = 3, ReplicationFactor = 1 } },
                new CreateTopicsOptions { RequestTimeout = TimeSpan.FromSeconds(10) });

            _logger.LogInformation("Topic Kafka {Topic} créé", _options.Topic);
        }
        catch (CreateTopicsException ex) when (ex.Results.All(r => r.Error.Code == ErrorCode.TopicAlreadyExists))
        {
            _logger.LogDebug("Topic Kafka {Topic} déjà présent", _options.Topic);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de vérifier le topic {Topic} : Kafka est-il démarré ?", _options.Topic);
        }
    }
}