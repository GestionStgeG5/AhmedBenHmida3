using AuthApi.Data;
using AuthApi.Dtos;
using AuthApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CandidaturesController : ControllerBase
{
    // Statuts autorisés pour une candidature
    private static readonly string[] StatutsValides =
    {
        "En attente", "Acceptée", "Refusée", "Stage en cours"
    };

    private readonly AppDbContext _context;

    public CandidaturesController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Liste toutes les candidatures, avec le titre de l'offre associée.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var candidatures = await _context.Candidatures
            .Include(c => c.StageOffer)
            .OrderByDescending(c => c.DateCandidature)
            .Select(c => new
            {
                c.Id,
                c.Nom,
                c.Prenom,
                c.Email,
                c.Telephone,
                c.StageOfferId,
                OffreTitre = c.StageOffer != null ? c.StageOffer.Titre : null,
                c.Statut,
                c.DateCandidature
            })
            .ToListAsync();

        return Ok(candidatures);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var candidature = await _context.Candidatures
            .Include(c => c.StageOffer)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (candidature is null)
        {
            return NotFound(new { message = "Candidature introuvable" });
        }

        return Ok(candidature);
    }

    /// <summary>
    /// Crée une nouvelle candidature pour une offre de stage (statut initial "En attente").
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCandidatureRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { message = "Champs invalides", errors = ModelState });
        }

        var offreExiste = await _context.StageOffers.AnyAsync(o => o.Id == request.StageOfferId);
        if (!offreExiste)
        {
            return BadRequest(new { message = "L'offre de stage sélectionnée n'existe pas" });
        }

        var candidature = new Candidature
        {
            Nom = request.Nom.Trim(),
            Prenom = request.Prenom.Trim(),
            Email = request.Email.Trim(),
            Telephone = request.Telephone.Trim(),
            StageOfferId = request.StageOfferId,
            Statut = "En attente",
            DateCandidature = DateTime.UtcNow
        };

        _context.Candidatures.Add(candidature);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = candidature.Id }, candidature);
    }

    /// <summary>
    /// Met à jour le statut d'une candidature (ex : passer à "Acceptée" ou "Refusée").
    /// Le passage à "Stage en cours" se fait automatiquement lors de la création du stagiaire.
    /// </summary>
    [HttpPut("{id:int}/statut")]
    public async Task<IActionResult> UpdateStatut(int id, [FromBody] UpdateCandidatureStatutRequest request)
    {
        if (!StatutsValides.Contains(request.Statut))
        {
            return BadRequest(new { message = "Statut invalide" });
        }

        var candidature = await _context.Candidatures.FindAsync(id);
        if (candidature is null)
        {
            return NotFound(new { message = "Candidature introuvable" });
        }

        candidature.Statut = request.Statut;
        await _context.SaveChangesAsync();

        return Ok(candidature);
    }
}
