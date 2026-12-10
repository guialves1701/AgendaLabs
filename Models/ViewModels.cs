using System.ComponentModel.DataAnnotations;

namespace AgendaLabs.Models;

public class LoginViewModel
{
    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = "";

    [Display(Name = "Senha")]
    [Required(ErrorMessage = "Informe a senha.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Manter conectado")]
    public bool RememberMe { get; set; }
}

public class ChangePasswordViewModel
{
    [Display(Name = "Senha atual")]
    [Required(ErrorMessage = "Informe a senha atual.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Display(Name = "Nova senha")]
    [Required(ErrorMessage = "Informe a nova senha.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 100 caracteres.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Display(Name = "Confirmar nova senha")]
    [Required(ErrorMessage = "Confirme a nova senha.")]
    [Compare(nameof(NewPassword), ErrorMessage = "As senhas não conferem.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public class UserFormViewModel
{
    public int? Id { get; set; }

    [Display(Name = "Nome")]
    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(100, ErrorMessage = "Máximo de 100 caracteres.")]
    public string Name { get; set; } = "";

    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(150, ErrorMessage = "Máximo de 150 caracteres.")]
    public string Email { get; set; } = "";

    [Display(Name = "Matrícula")]
    [Required(ErrorMessage = "Informe a matrícula.")]
    [StringLength(30, ErrorMessage = "Máximo de 30 caracteres.")]
    public string Registration { get; set; } = "";

    [Display(Name = "Papel")]
    public UserRole Role { get; set; } = UserRole.Professor;

    [Display(Name = "Senha")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "A senha deve ter entre 6 e 100 caracteres.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Display(Name = "Confirmar senha")]
    [Compare(nameof(Password), ErrorMessage = "As senhas não conferem.")]
    [DataType(DataType.Password)]
    public string? ConfirmPassword { get; set; }
}

public class BookingFormViewModel
{
    [Display(Name = "Laboratório")]
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um laboratório.")]
    public int LaboratoryId { get; set; }

    [Display(Name = "Data")]
    [Required(ErrorMessage = "Informe a data.")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Início")]
    [Required(ErrorMessage = "Informe o horário de início.")]
    public TimeOnly? StartTime { get; set; }

    [Display(Name = "Fim")]
    [Required(ErrorMessage = "Informe o horário de término.")]
    public TimeOnly? EndTime { get; set; }

    [Display(Name = "Motivo (aula / evento)")]
    [Required(ErrorMessage = "Informe o motivo do agendamento.")]
    [StringLength(300, MinimumLength = 3, ErrorMessage = "O motivo deve ter entre 3 e 300 caracteres.")]
    public string Reason { get; set; } = "";
}

public class CancelBookingViewModel
{
    public int Id { get; set; }

    [Display(Name = "Justificativa do cancelamento")]
    [Required(ErrorMessage = "A justificativa é obrigatória.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "A justificativa deve ter entre 5 e 500 caracteres.")]
    public string Justification { get; set; } = "";
}

public class DashboardViewModel
{
    public int LabCount { get; set; }
    public int? UserCount { get; set; }
    public int MyUpcomingCount { get; set; }
    public List<Booking> MyUpcoming { get; set; } = [];
    public List<Booking> Today { get; set; } = [];
}
