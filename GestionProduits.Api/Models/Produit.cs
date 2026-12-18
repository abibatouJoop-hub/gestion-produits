using System.ComponentModel.DataAnnotations;

namespace GestionProduits.Api.Models;

public class Produit
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire")]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Range(0.01, 10000000, ErrorMessage = "Prix invalide")]
    public decimal Prix { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Quantité invalide")]
    public int Quantite { get; set; }
}