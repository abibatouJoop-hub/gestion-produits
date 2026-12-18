using System;

namespace GestionProduits.Api.Messaging;

public static class ProduitEventTypes
{
    public const string Cree = "ProduitCree";
    public const string Modifie = "ProduitModifie";
    public const string Supprime = "ProduitSupprime";
}

public record ProduitEvent(
    string Type,
    int ProduitId,
    string Nom,
    decimal Prix,
    int Quantite,
    string Utilisateur,
    DateTime SurvenuLe,
    string CorrelationId);