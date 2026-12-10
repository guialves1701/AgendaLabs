using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AgendaLabs.Models;

public enum UserRole
{
    Administrador,
    Professor
}

public static class Roles
{
    public const string Admin = nameof(UserRole.Administrador);
    public const string Professor = nameof(UserRole.Professor);
}

public enum BookingStatus
{
    Confirmado,
    Cancelado
}

public class User
{
    public int Id { get; set; }

    [StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(150)]
    public string Email { get; set; } = "";

    [StringLength(30)]
    public string Registration { get; set; } = "";

    [StringLength(200)]
    public string PasswordHash { get; set; } = "";

    public UserRole Role { get; set; } = UserRole.Professor;

    public DateTime CreatedAt { get; set; }

    public List<Booking> Bookings { get; set; } = [];
}

public class Laboratory
{
    public int Id { get; set; }

    [Display(Name = "Número")]
    [Required(ErrorMessage = "Informe o número do laboratório.")]
    [StringLength(20, ErrorMessage = "Máximo de 20 caracteres.")]
    public string Number { get; set; } = "";

    [Display(Name = "Nome / localização")]
    [StringLength(100, ErrorMessage = "Máximo de 100 caracteres.")]
    public string? Name { get; set; }

    [Display(Name = "Capacidade (alunos)")]
    [Range(1, 500, ErrorMessage = "A capacidade deve estar entre 1 e 500.")]
    public int Capacity { get; set; }

    [Display(Name = "Equipamentos disponíveis")]
    [StringLength(1000, ErrorMessage = "Máximo de 1000 caracteres.")]
    public string? Equipment { get; set; }

    [ValidateNever]
    public List<Booking> Bookings { get; set; } = [];

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? $"Lab {Number}" : $"Lab {Number} - {Name}";
}

public class Booking
{
    public int Id { get; set; }

    public int LaboratoryId { get; set; }
    public Laboratory? Laboratory { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime Start { get; set; }
    public DateTime End { get; set; }

    [StringLength(300)]
    public string Reason { get; set; } = "";

    public BookingStatus Status { get; set; } = BookingStatus.Confirmado;

    [StringLength(500)]
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAt { get; set; }

    [StringLength(100)]
    public string? CancelledBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool CanBeCancelledBy(int? userId, bool isAdmin, DateTime now) =>
        Status == BookingStatus.Confirmado && End > now && (isAdmin || UserId == userId);

    public string DisplayStatus(DateTime now) =>
        Status == BookingStatus.Cancelado ? "Cancelado"
        : End <= now ? "Concluído"
        : Start <= now ? "Em andamento"
        : "Confirmado";

    public string StatusBadgeClass(DateTime now) =>
        "badge-soft " + (
            Status == BookingStatus.Cancelado ? "bg-danger-subtle text-danger-emphasis border-danger-subtle"
            : End <= now ? "bg-secondary-subtle text-secondary-emphasis border-secondary-subtle"
            : Start <= now ? "bg-warning-subtle text-warning-emphasis border-warning-subtle"
            : "bg-success-subtle text-success-emphasis border-success-subtle");
}
