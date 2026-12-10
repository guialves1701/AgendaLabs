using AgendaLabs.Data;
using AgendaLabs.Models;
using AgendaLabs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgendaLabs.Controllers;

public class LabsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = AppClock.Now;
        var labs = await db.Laboratories.AsNoTracking().OrderBy(l => l.Number).ToListAsync();

        ViewData["UpcomingCounts"] = await db.Bookings
            .Where(b => b.Status == BookingStatus.Confirmado && b.End > now)
            .GroupBy(b => b.LaboratoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        return View(labs);
    }

    public async Task<IActionResult> Details(int id)
    {
        var lab = await db.Laboratories.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (lab is null) return NotFound();

        var now = AppClock.Now;
        ViewData["Upcoming"] = await db.Bookings
            .AsNoTracking()
            .Include(b => b.User)
            .Where(b => b.LaboratoryId == id && b.Status == BookingStatus.Confirmado && b.End > now)
            .OrderBy(b => b.Start)
            .Take(20)
            .ToListAsync();

        return View(lab);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    public IActionResult Create() => View(new Laboratory { Capacity = 30 });

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create([Bind("Number,Name,Capacity,Equipment")] Laboratory lab)
    {
        lab.Number = (lab.Number ?? "").Trim();
        if (await db.Laboratories.AnyAsync(l => l.Number == lab.Number))
            ModelState.AddModelError(nameof(lab.Number), "Já existe um laboratório com este número.");

        if (!ModelState.IsValid) return View(lab);

        db.Laboratories.Add(lab);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Laboratório {lab.Number} cadastrado.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var lab = await db.Laboratories.FindAsync(id);
        return lab is null ? NotFound() : View(lab);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind("Number,Name,Capacity,Equipment")] Laboratory input)
    {
        var lab = await db.Laboratories.FindAsync(id);
        if (lab is null) return NotFound();

        input.Id = id;
        input.Number = (input.Number ?? "").Trim();
        if (await db.Laboratories.AnyAsync(l => l.Number == input.Number && l.Id != id))
            ModelState.AddModelError(nameof(input.Number), "Já existe um laboratório com este número.");

        if (!ModelState.IsValid) return View(input);

        lab.Number = input.Number;
        lab.Name = input.Name;
        lab.Capacity = input.Capacity;
        lab.Equipment = input.Equipment;
        await db.SaveChangesAsync();

        TempData["Success"] = $"Laboratório {lab.Number} atualizado.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var lab = await db.Laboratories.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (lab is null) return NotFound();

        var now = AppClock.Now;
        ViewData["UpcomingCount"] = await db.Bookings
            .CountAsync(b => b.LaboratoryId == id && b.Status == BookingStatus.Confirmado && b.End > now);
        return View(lab);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var lab = await db.Laboratories.FindAsync(id);
        if (lab is null) return NotFound();

        var now = AppClock.Now;
        if (await db.Bookings.AnyAsync(b => b.LaboratoryId == id && b.Status == BookingStatus.Confirmado && b.End > now))
        {
            TempData["Error"] = "Não é possível excluir: o laboratório possui agendamentos futuros. Cancele-os antes.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        db.Laboratories.Remove(lab);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Laboratório {lab.Number} excluído.";
        return RedirectToAction(nameof(Index));
    }
}
