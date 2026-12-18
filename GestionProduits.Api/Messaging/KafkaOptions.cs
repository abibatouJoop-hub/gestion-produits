namespace GestionProduits.Api.Messaging;

public class KafkaOptions
{
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string Topic { get; set; } = "produits-events";
    public string GroupId { get; set; } = "gestion-produits-audit";
}