using AgendaLabs.Models;
using Microsoft.EntityFrameworkCore;

namespace AgendaLabs.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Laboratory> Laboratories => Set<Laboratory>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.Registration).IsUnique();
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Laboratory>(e =>
        {
            e.HasIndex(l => l.Number).IsUnique();
            e.Ignore(l => l.DisplayName);
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(b => new { b.LaboratoryId, b.Start });

            e.HasOne(b => b.Laboratory)
                .WithMany(l => l.Bookings)
                .HasForeignKey(b => b.LaboratoryId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(b => b.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
