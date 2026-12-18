using System;

namespace GestionProduits.Api.Models;

public class AuditProduit
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public int ProduitId { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Utilisateur { get; set; } = string.Empty;
    public DateTime SurvenuLe { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
}