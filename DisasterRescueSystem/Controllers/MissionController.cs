using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Controllers;

[Authorize]
public class MissionController : Controller
{
    private readonly ApplicationDbContext _db;
    public MissionController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(await _db.RescueMissions.Include(x => x.Assignments).ThenInclude(x => x.Agency).OrderByDescending(x => x.AssignmentDate).ToListAsync());

    [Authorize(Roles = "SuperAdmin,EmergencyAuthority")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.AgencyId = new SelectList(await _db.Agencies.Where(x => x.Status == AgencyStatus.Approved).ToListAsync(), "Id", "Name");
        ViewBag.Disasters = new SelectList(await _db.DisasterAlerts.Where(x => x.IsActive).ToListAsync(), "Id", "Title");
        return View(new RescueMission());
    }

    [Authorize(Roles = "SuperAdmin,EmergencyAuthority")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RescueMission mission, int agencyId)
    {
        if (!ModelState.IsValid) return await Create();
        mission.Status = MissionStatus.Assigned;
        _db.RescueMissions.Add(mission);
        await _db.SaveChangesAsync();
        _db.MissionAssignments.Add(new MissionAssignment { RescueMissionId = mission.Id, AgencyId = agencyId });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Mission created and agency assigned.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, MissionStatus status)
    {
        var mission = await _db.RescueMissions.FindAsync(id);
        if (mission is null) return NotFound();
        mission.Status = status;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
