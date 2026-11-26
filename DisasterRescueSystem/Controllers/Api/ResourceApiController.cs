using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Controllers.Api;
[ApiController]
[Route("api/resources")]
public class ResourceApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public ResourceApiController(ApplicationDbContext db) => _db = db;
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(await _db.Resources.AsNoTracking().Include(x => x.Category).Include(x => x.Agency).ToListAsync());
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) => await _db.Resources.FindAsync(id) is { } resource ? Ok(resource) : NotFound();
    [HttpPost]
    public async Task<IActionResult> Create(Resource resource) { _db.Resources.Add(resource); await _db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = resource.Id }, resource); }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Resource resource)
    { if (id != resource.Id) return BadRequest(); _db.Entry(resource).State = EntityState.Modified; await _db.SaveChangesAsync(); return NoContent(); }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    { var resource = await _db.Resources.FindAsync(id); if (resource is null) return NotFound(); _db.Resources.Remove(resource); await _db.SaveChangesAsync(); return NoContent(); }
}
