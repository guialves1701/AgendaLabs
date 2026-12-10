using System.Net;
using AgendaLabs.Data;
using AgendaLabs.Models;
using AgendaLabs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgendaLabs.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UsersController(AppDbContext db, IEmailSender email) : Controller
{
    public async Task<IActionResult> Index(string? search)
    {
        var query = db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => u.Name.ToLower().Contains(s) || u.Email.Contains(s) || u.Registration.ToLower().Contains(s));
        }

        ViewData["Search"] = search;
        return View(await query.OrderBy(u => u.Name).ToListAsync());
    }

    [HttpGet]
    public IActionResult Create() => View(new UserFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Informe uma senha.");

        await ValidateUniqueAsync(model);
        if (!ModelState.IsValid) return View(model);

        var user = new User
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim().ToLowerInvariant(),
            Registration = model.Registration.Trim(),
            Role = model.Role,
            PasswordHash = PasswordHasher.Hash(model.Password!),
            CreatedAt = AppClock.Now
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        await email.SendAsync(user.Email, "Sua conta no AgendaLabs foi criada",
            $"<p>Olá, {WebUtility.HtmlEncode(user.Name)}!</p>" +
            $"<p>Uma conta de <b>{user.Role}</b> foi criada para você no AgendaLabs.</p>" +
            "<p>Use este e-mail e a senha informada pelo administrador para entrar. Recomendamos alterar a senha no primeiro acesso.</p>");

        TempData["Success"] = $"Usuário {user.Name} cadastrado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        return View(new UserFormViewModel
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Registration = user.Registration,
            Role = user.Role
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        model.Id = id;
        await ValidateUniqueAsync(model);

        if (id == User.GetUserId() && model.Role != UserRole.Administrador)
            ModelState.AddModelError(nameof(model.Role), "Você não pode remover o seu próprio papel de administrador.");

        if (!ModelState.IsValid) return View(model);

        user.Name = model.Name.Trim();
        user.Email = model.Email.Trim().ToLowerInvariant();
        user.Registration = model.Registration.Trim();
        user.Role = model.Role;
        if (!string.IsNullOrWhiteSpace(model.Password))
            user.PasswordHash = PasswordHasher.Hash(model.Password);

        await db.SaveChangesAsync();

        TempData["Success"] = $"Usuário {user.Name} atualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        ViewData["BookingCount"] = await db.Bookings.CountAsync(b => b.UserId == id);
        return View(user);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();

        if (id == User.GetUserId())
        {
            TempData["Error"] = "Você não pode remover a sua própria conta.";
            return RedirectToAction(nameof(Index));
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Usuário {user.Name} removido.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueAsync(UserFormViewModel model)
    {
        var emailNorm = (model.Email ?? "").Trim().ToLowerInvariant();
        var reg = (model.Registration ?? "").Trim();

        if (await db.Users.AnyAsync(u => u.Email == emailNorm && u.Id != model.Id))
            ModelState.AddModelError(nameof(model.Email), "Já existe um usuário com este e-mail.");

        if (await db.Users.AnyAsync(u => u.Registration == reg && u.Id != model.Id))
            ModelState.AddModelError(nameof(model.Registration), "Já existe um usuário com esta matrícula.");
    }
}
