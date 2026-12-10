using AgendaLabs.Models;
using AgendaLabs.Services;
using Microsoft.Data.Sqlite;

namespace AgendaLabs.Data;

public static class DbInitializer
{
    /// <summary>
    /// Caminhos relativos do SQLite vão para App_Data (local) ou %HOME%/data (Azure App Service),
    /// pasta que é persistente e gravável mesmo com "Run From Package".
    /// </summary>
    public static string ResolveSqliteConnectionString(string connectionString, string contentRoot)
    {
        var csb = new SqliteConnectionStringBuilder(connectionString);

        if (csb.DataSource != ":memory:" && !Path.IsPathRooted(csb.DataSource))
        {
            var home = Environment.GetEnvironmentVariable("HOME");
            var onAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"))
                          && !string.IsNullOrEmpty(home);
            var baseDir = onAzure ? Path.Combine(home!, "data") : Path.Combine(contentRoot, "App_Data");
            csb.DataSource = Path.Combine(baseDir, csb.DataSource);
        }

        var dir = Path.GetDirectoryName(csb.DataSource);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        return csb.ToString();
    }

    public static void Initialize(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Database.EnsureCreated();

        if (db.Users.Any()) return;

        db.Users.Add(new User
        {
            Name = config["Seed:AdminName"] ?? "Administrador",
            Email = (config["Seed:AdminEmail"] ?? "admin@agendalabs.com").Trim().ToLowerInvariant(),
            Registration = config["Seed:AdminRegistration"] ?? "ADM001",
            PasswordHash = PasswordHasher.Hash(config["Seed:AdminPassword"] ?? "Admin@123"),
            Role = UserRole.Administrador,
            CreatedAt = AppClock.Now
        });

        if (!db.Laboratories.Any())
        {
            db.Laboratories.AddRange(
                new Laboratory { Number = "101", Name = "Bloco A", Capacity = 30, Equipment = "30 computadores i5, projetor, quadro branco" },
                new Laboratory { Number = "102", Name = "Bloco A", Capacity = 25, Equipment = "25 computadores, projetor, ar-condicionado" },
                new Laboratory { Number = "201", Name = "Bloco B - Redes", Capacity = 20, Equipment = "20 computadores, switches e roteadores Cisco, rack de testes" });
        }

        db.SaveChanges();
    }
}
