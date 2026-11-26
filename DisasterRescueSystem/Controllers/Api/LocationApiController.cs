using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Controllers.Api;
[ApiController]
[Route("api/locations")]
public class LocationApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public LocationApiController(ApplicationDbContext db) => _db = db;
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(await _db.AgencyLocations.AsNoTracking().ToListAsync());
    [HttpPost]
    public async Task<IActionResult> Create(AgencyLocation location) { location.UpdatedAt = DateTime.UtcNow; _db.AgencyLocations.Add(location); await _db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = location.Id }, location); }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) => await _db.AgencyLocations.FindAsync(id) is { } location ? Ok(location) : NotFound();
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, AgencyLocation location)
    { if (id != location.Id) return BadRequest(); location.UpdatedAt = DateTime.UtcNow; _db.Entry(location).State = EntityState.Modified; await _db.SaveChangesAsync(); return NoContent(); }
}
