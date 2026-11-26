using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Controllers.Api;
[ApiController]
[Route("api/missions")]
public class MissionApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public MissionApiController(ApplicationDbContext db) => _db = db;
    [HttpGet] public async Task<IActionResult> GetAll() => Ok(await _db.RescueMissions.AsNoTracking().Include(x => x.Assignments).ToListAsync());
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) => await _db.RescueMissions.Include(x => x.Assignments).FirstOrDefaultAsync(x => x.Id == id) is { } mission ? Ok(mission) : NotFound();
    [HttpPost]
    public async Task<IActionResult> Create(RescueMission mission) { _db.RescueMissions.Add(mission); await _db.SaveChangesAsync(); return CreatedAtAction(nameof(Get), new { id = mission.Id }, mission); }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, RescueMission mission)
    { if (id != mission.Id) return BadRequest(); _db.Entry(mission).State = EntityState.Modified; await _db.SaveChangesAsync(); return NoContent(); }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    { var mission = await _db.RescueMissions.FindAsync(id); if (mission is null) return NotFound(); _db.RescueMissions.Remove(mission); await _db.SaveChangesAsync(); return NoContent(); }
}
