using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Controllers;

[Authorize(Roles = "SuperAdmin,RescueAgency")]
public class ResourceController : Controller
{
    private readonly ApplicationDbContext _db;
    public ResourceController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(await _db.Resources.Include(x => x.Agency).Include(x => x.Category).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.AgencyId = new SelectList(await _db.Agencies.ToListAsync(), "Id", "Name");
        ViewBag.CategoryId = new SelectList(await _db.ResourceCategories.ToListAsync(), "Id", "Name");
        return View(new Resource());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Resource resource)
    {
        if (!ModelState.IsValid) return await Create();
        _db.Resources.Add(resource);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Resource inventory updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var resource = await _db.Resources.FindAsync(id);
        if (resource is null) return NotFound();
        _db.Resources.Remove(resource);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
