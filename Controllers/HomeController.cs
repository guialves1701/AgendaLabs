using System.Diagnostics;
using AgendaLabs.Data;
using AgendaLabs.Models;
using AgendaLabs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgendaLabs.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = AppClock.Now;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var userId = User.GetUserId();

        var myUpcoming = db.Bookings
            .Where(b => b.UserId == userId && b.Status == BookingStatus.Confirmado && b.End > now);

        var model = new DashboardViewModel
        {
            LabCount = await db.Laboratories.CountAsync(),
            UserCount = User.IsAdmin() ? await db.Users.CountAsync() : null,
            MyUpcomingCount = await myUpcoming.CountAsync(),
            MyUpcoming = await myUpcoming
                .Include(b => b.Laboratory)
                .OrderBy(b => b.Start)
                .Take(5)
                .ToListAsync(),
            Today = await db.Bookings
                .Include(b => b.Laboratory)
                .Include(b => b.User)
                .Where(b => b.Status == BookingStatus.Confirmado && b.Start >= today && b.Start < tomorrow)
                .OrderBy(b => b.Start)
                .ToListAsync()
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Status(int code)
    {
        ViewData["Code"] = code;
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
