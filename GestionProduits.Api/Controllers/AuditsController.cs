using System.Collections.Generic;
using System.Threading.Tasks;
using GestionProduits.Api.Data;
using GestionProduits.Api.Models;
using GestionProduits.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionProduits.Api.Controllers;

[Authorize(Policy = Policies.AdminOnly)]
[ApiController]
[Route("api/[controller]")]
public class AuditsController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AuditProduit>>> Get()
        => await context.Audits.AsNoTracking().OrderByDescending(a => a.Id).Take(100).ToListAsync();
}