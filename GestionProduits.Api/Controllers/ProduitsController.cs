using GestionProduits.Api.Data;
using GestionProduits.Api.Messaging;
using GestionProduits.Api.Middleware;
using GestionProduits.Api.Models;
using GestionProduits.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Api.Controllers;

[Authorize]                       // toute l'API exige un jeton Keycloak valide
[ApiController]
[Route("api/[controller]")]
public class ProduitsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProduitsController> _logger;
    private readonly IProduitEventPublisher _events;

    // Un SEUL constructeur
    public ProduitsController(AppDbContext context, ILogger<ProduitsController> logger,
        IProduitEventPublisher events)
    {
        _context = context;
        _logger = logger;
        _events = events;
    }

    private string Utilisateur => User.Identity?.Name ?? "inconnu";

    private void Publier(string type, Produit p) => _events.Publish(new ProduitEvent(
        type, p.Id, p.Nom, p.Prix, p.Quantite, Utilisateur, DateTime.UtcNow,
        HttpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString()));

    [HttpGet]
    [Authorize(Policy = Policies.UserOrAdmin)]
    public async Task<ActionResult<IEnumerable<Produit>>> GetProduits()
        => await _context.Produits.AsNoTracking().ToListAsync();

    [HttpGet("{id}")]
    [Authorize(Policy = Policies.UserOrAdmin)]
    public async Task<ActionResult<Produit>> GetProduit(int id)
    {
        var produit = await _context.Produits.FindAsync(id);
        if (produit is null)
        {
            _logger.LogWarning("Produit {ProduitId} introuvable", id);
            return NotFound($"Produit {id} introuvable");
        }
        return produit;
    }

    [HttpPost]
    [Authorize(Policy = Policies.UserOrAdmin)]
    public async Task<ActionResult<Produit>> CreateProduit(Produit produit)
    {
        _context.Produits.Add(produit);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Produit {ProduitId} créé : {Nom} au prix de {Prix} par {Utilisateur}",
            produit.Id, produit.Nom, produit.Prix, Utilisateur);
        Publier(ProduitEventTypes.Cree, produit);
        return CreatedAtAction(nameof(GetProduit), new { id = produit.Id }, produit);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.UserOrAdmin)]
    public async Task<IActionResult> UpdateProduit(int id, Produit produit)
    {
        if (id != produit.Id) return BadRequest("Id incohérent");
        if (!await _context.Produits.AnyAsync(p => p.Id == id))
        {
            _logger.LogWarning("Modification impossible : produit {ProduitId} introuvable", id);
            return NotFound();
        }

        _context.Entry(produit).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        _logger.LogInformation("Produit {ProduitId} modifié par {Utilisateur}", id, Utilisateur);
        Publier(ProduitEventTypes.Modifie, produit);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> DeleteProduit(int id)
    {
        var produit = await _context.Produits.FindAsync(id);
        if (produit is null)
        {
            _logger.LogWarning("Suppression impossible : produit {ProduitId} introuvable", id);
            return NotFound();
        }

        _context.Produits.Remove(produit);
        await _context.SaveChangesAsync();

        // Trace d'audit : qui a supprimé quoi
        _logger.LogWarning("Produit {ProduitId} ({Nom}) supprimé par {Utilisateur}",
            id, produit.Nom, Utilisateur);
        Publier(ProduitEventTypes.Supprime, produit);
        return NoContent();
    }
}