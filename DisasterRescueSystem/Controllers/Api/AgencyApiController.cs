using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Controllers.Api;

[ApiController]
[Route("api/agencies")]
public class AgencyApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public AgencyApiController(ApplicationDbContext db) => _db = db;
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(await _db.Agencies.AsNoTracking().ToListAsync());
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) => await _db.Agencies.FindAsync(id) is { } agency ? Ok(agency) : NotFound();
    [HttpPost]
    public async Task<IActionResult> Create(Agency agency)
    { if (!ModelState.IsValid) return ValidationProblem(ModelState); _db.Agencies.Add(agency); await _db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = agency.Id }, agency); }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Agency agency)
    {
        if (id != agency.Id) return BadRequest();
        _db.Entry(agency).State = EntityState.Modified;
        await _db.SaveChangesAsync();
        return NoContent();
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    { var agency = await _db.Agencies.FindAsync(id); if (agency is null) return NotFound(); _db.Agencies.Remove(agency); await _db.SaveChangesAsync(); return NoContent(); }
}
