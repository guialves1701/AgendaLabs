using System.Net;
using System.Security.Claims;
using AgendaLabs.Data;
using AgendaLabs.Models;
using AgendaLabs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AgendaLabs.Controllers;

// Professores e administradores podem agendar (qualquer usuário logado tem um desses papéis).
public class BookingsController(AppDbContext db, IEmailSender email) : Controller
{
    public async Task<IActionResult> Index(int? labId, DateOnly? date, bool mine = false, string period = "proximos")
    {
        var now = AppClock.Now;
        var userId = User.GetUserId();

        var query = db.Bookings.AsNoTracking()
            .Include(b => b.Laboratory)
            .Include(b => b.User)
            .AsQueryable();

        if (mine) query = query.Where(b => b.UserId == userId);
        if (labId is > 0) query = query.Where(b => b.LaboratoryId == labId);
        if (date is { } d)
        {
            var dayStart = d.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            query = query.Where(b => b.Start >= dayStart && b.Start < dayEnd);
        }

        query = period switch
        {
            "historico" => query.Where(b => b.Status == BookingStatus.Cancelado || b.End <= now).OrderByDescending(b => b.Start),
            "todos" => query.OrderByDescending(b => b.Start),
            _ => query.Where(b => b.Status == BookingStatus.Confirmado && b.End > now).OrderBy(b => b.Start)
        };

        ViewData["LabId"] = labId;
        ViewData["Date"] = date;
        ViewData["Mine"] = mine;
        ViewData["Period"] = period;
        await LoadLabsAsync(labId);

        return View(await query.Take(300).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var booking = await db.Bookings.AsNoTracking()
            .Include(b => b.Laboratory)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == id);

        return booking is null ? NotFound() : View(booking);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? labId, DateOnly? date)
    {
        var model = new BookingFormViewModel
        {
            LaboratoryId = labId ?? 0,
            Date = date ?? DateOnly.FromDateTime(AppClock.Today.AddDays(1)),
            StartTime = new TimeOnly(8, 0),
            EndTime = new TimeOnly(10, 0)
        };

        await LoadLabsAsync(model.LaboratoryId);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(BookingFormViewModel model)
    {
        var lab = await db.Laboratories.FindAsync(model.LaboratoryId);
        if (lab is null)
            ModelState.AddModelError(nameof(model.LaboratoryId), "Selecione um laboratório válido.");

        DateTime start = default, end = default;

        if (ModelState.IsValid)
        {
            start = model.Date!.Value.ToDateTime(model.StartTime!.Value);
            end = model.Date!.Value.ToDateTime(model.EndTime!.Value);

            if (end <= start)
            {
                ModelState.AddModelError(nameof(model.EndTime), "O horário de término deve ser depois do início.");
            }
            else if (start <= AppClock.Now)
            {
                ModelState.AddModelError(nameof(model.StartTime), "Não é possível agendar em data/horário passado.");
            }
            else
            {
                // Sobreposição: começa antes do fim do outro E termina depois do início do outro.
                var conflict = await db.Bookings
                    .Include(b => b.User)
                    .Where(b => b.LaboratoryId == model.LaboratoryId
                                && b.Status == BookingStatus.Confirmado
                                && b.Start < end && start < b.End)
                    .OrderBy(b => b.Start)
                    .FirstOrDefaultAsync();

                if (conflict is not null)
                {
                    ModelState.AddModelError(string.Empty,
                        $"Conflito de horário: o {lab!.DisplayName} já está reservado das {conflict.Start:HH:mm} às {conflict.End:HH:mm} " +
                        $"por {conflict.User?.Name} ({conflict.Reason}).");
                }
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadLabsAsync(model.LaboratoryId);
            return View(model);
        }

        var booking = new Booking
        {
            LaboratoryId = lab!.Id,
            UserId = User.GetUserId()!.Value,
            Start = start,
            End = end,
            Reason = model.Reason.Trim(),
            Status = BookingStatus.Confirmado,
            CreatedAt = AppClock.Now
        };

        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var userEmail = User.FindFirstValue(ClaimTypes.Email);
        if (!string.IsNullOrEmpty(userEmail))
        {
            await email.SendAsync(userEmail, $"Agendamento confirmado - {lab.DisplayName}",
                BookingEmail(User.Identity!.Name!, "Seu agendamento foi <b>confirmado</b>.", booking, lab));
        }

        TempData["Success"] = $"Agendamento confirmado: {lab.DisplayName} em {start:dd/MM/yyyy}, das {start:HH:mm} às {end:HH:mm}.";
        return RedirectToAction(nameof(Details), new { id = booking.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Cancel(int id)
    {
        var booking = await LoadBookingAsync(id);
        if (booking is null) return NotFound();

        var check = CheckCanCancel(booking);
        if (check is not null) return check;

        ViewData["Booking"] = booking;
        return View(new CancelBookingViewModel { Id = id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(CancelBookingViewModel model)
    {
        var booking = await LoadBookingAsync(model.Id);
        if (booking is null) return NotFound();

        var check = CheckCanCancel(booking);
        if (check is not null) return check;

        if (!ModelState.IsValid)
        {
            ViewData["Booking"] = booking;
            return View(model);
        }

        booking.Status = BookingStatus.Cancelado;
        booking.CancellationReason = model.Justification.Trim();
        booking.CancelledAt = AppClock.Now;
        booking.CancelledBy = User.Identity!.Name;
        await db.SaveChangesAsync();

        await email.SendAsync(booking.User!.Email, $"Agendamento cancelado - {booking.Laboratory!.DisplayName}",
            BookingEmail(booking.User.Name,
                $"Seu agendamento foi <b>cancelado</b> por {WebUtility.HtmlEncode(booking.CancelledBy)}.",
                booking, booking.Laboratory,
                $"<li><b>Justificativa:</b> {WebUtility.HtmlEncode(booking.CancellationReason)}</li>"));

        TempData["Success"] = $"Agendamento de {booking.Start:dd/MM/yyyy} ({booking.Start:HH:mm}-{booking.End:HH:mm}) cancelado.";
        return RedirectToAction(nameof(Details), new { id = booking.Id });
    }

    /// <summary>Agenda do laboratório em um dia (carregada via fetch na tela de novo agendamento).</summary>
    [HttpGet]
    public async Task<IActionResult> DayAgenda(int labId, DateOnly date)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var bookings = await db.Bookings.AsNoTracking()
            .Include(b => b.User)
            .Where(b => b.LaboratoryId == labId && b.Status == BookingStatus.Confirmado
                        && b.Start < dayEnd && b.End > dayStart)
            .OrderBy(b => b.Start)
            .ToListAsync();

        return PartialView("_DayAgenda", bookings);
    }

    private Task<Booking?> LoadBookingAsync(int id) =>
        db.Bookings
            .Include(b => b.Laboratory)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == id);

    private IActionResult? CheckCanCancel(Booking booking)
    {
        var userId = User.GetUserId();
        var isAdmin = User.IsAdmin();

        if (!isAdmin && booking.UserId != userId)
            return Forbid();

        if (!booking.CanBeCancelledBy(userId, isAdmin, AppClock.Now))
        {
            TempData["Error"] = "Este agendamento não pode mais ser cancelado (já cancelado ou encerrado).";
            return RedirectToAction(nameof(Details), new { id = booking.Id });
        }

        return null;
    }

    private async Task LoadLabsAsync(int? selected)
    {
        var labs = await db.Laboratories.AsNoTracking().OrderBy(l => l.Number).ToListAsync();
        ViewData["Labs"] = new SelectList(
            labs.Select(l => new { l.Id, Text = $"{l.DisplayName} ({l.Capacity} lugares)" }),
            "Id", "Text", selected);
    }

    private static string BookingEmail(string name, string intro, Booking b, Laboratory lab, string? extra = null) =>
        $"<p>Olá, {WebUtility.HtmlEncode(name)}!</p>" +
        $"<p>{intro}</p>" +
        "<ul>" +
        $"<li><b>Laboratório:</b> {WebUtility.HtmlEncode(lab.DisplayName)}</li>" +
        $"<li><b>Data:</b> {b.Start:dd/MM/yyyy}</li>" +
        $"<li><b>Horário:</b> {b.Start:HH:mm} às {b.End:HH:mm}</li>" +
        $"<li><b>Motivo:</b> {WebUtility.HtmlEncode(b.Reason)}</li>" +
        extra +
        "</ul><p>— AgendaLabs</p>";
}
