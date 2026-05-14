using System.ComponentModel.DataAnnotations;

namespace MediSynora.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Full name is required")]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select a role")]
    public string Role { get; set; } = "Patient";

    public string? Specialty { get; set; }
    public int? ExperienceYears { get; set; }
    public decimal? ConsultationFee { get; set; }
    public string? Location { get; set; }
    public string? Bio { get; set; }

    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? BloodGroup { get; set; }
    public string? InsuranceProvider { get; set; }
}