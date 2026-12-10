using System.Globalization;
using System.Security.Claims;
using AgendaLabs.Data;
using AgendaLabs.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

AppClock.Configure(config["App:TimeZone"]);

// ---------- Banco de dados (SQLite por padrão, SQL Server opcional) ----------
var provider = config["Database:Provider"] ?? "Sqlite";
var connectionString = config.GetConnectionString("Default") ?? "Data Source=agendalabs.db";

if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connectionString));
}
else
{
    connectionString = DbInitializer.ResolveSqliteConnectionString(connectionString, builder.Environment.ContentRootPath);
    builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));
}

// ---------- Autenticação por cookie (sem Identity) ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.LogoutPath = "/Account/Logout";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.Cookie.Name = "AgendaLabs.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;

        // Revalida o usuário a cada requisição: removido ou alterado (papel/senha) => desloga.
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var userId = ctx.Principal?.GetUserId();
            var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var user = userId is null ? null : await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

            if (user is null || ctx.Principal!.FindFirstValue(UserPrincipal.StampClaim) != UserPrincipal.Stamp(user))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddControllersWithViews(o =>
{
    // Tudo exige login, exceto o que tiver [AllowAnonymous]
    o.Filters.Add(new AuthorizeFilter(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    var m = o.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Campo obrigatório.");
    m.SetMissingBindRequiredValueAccessor(_ => "Campo obrigatório.");
    m.SetAttemptedValueIsInvalidAccessor((v, _) => $"O valor '{v}' é inválido.");
    m.SetValueIsInvalidAccessor(v => $"O valor '{v}' é inválido.");
    m.SetValueMustBeANumberAccessor(_ => "Informe um número válido.");
    m.SetUnknownValueIsInvalidAccessor(_ => "Valor inválido.");
});

// E-mail via Azure Communication Services
builder.Services.Configure<EmailSettings>(config.GetSection("Email"));
builder.Services.AddSingleton<IEmailSender, AcsEmailSender>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
app.UseHttpsRedirection();

var culture = new CultureInfo("pt-BR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture]
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

DbInitializer.Initialize(app.Services, config);

app.Run();
