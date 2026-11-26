using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Controllers;

public class AgencyController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;
    public AgencyController(ApplicationDbContext db, IWebHostEnvironment environment)
    { _db = db; _environment = environment; }

    [HttpGet] public IActionResult Register() => View(new Agency());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(Agency agency, IFormFile? certificate)
    {
        if (!ModelState.IsValid) return View(agency);
        if (certificate is not null)
        {
            var folder = Path.Combine(_environment.WebRootPath, "uploads");
            Directory.CreateDirectory(folder);
            var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(certificate.FileName)}";
            await using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
            await certificate.CopyToAsync(stream);
            agency.RegistrationCertificatePath = $"/uploads/{fileName}";
        }
        agency.Status = AgencyStatus.Pending;
        _db.Agencies.Add(agency);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Registration submitted successfully. It is pending administrator approval.";
        return RedirectToAction(nameof(Register));
    }

    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Index() => View(await _db.Agencies.OrderByDescending(x => x.Id).ToListAsync());

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int id, AgencyStatus status)
    {
        var agency = await _db.Agencies.FindAsync(id);
        if (agency is null) return NotFound();
        agency.Status = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Agency status changed to {status}.";
        return RedirectToAction(nameof(Index));
    }
}
