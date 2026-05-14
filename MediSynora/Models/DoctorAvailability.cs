using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediSynora.Models;

public class DoctorAvailability
{
    public int Id { get; set; }

    public int DoctorId { get; set; }

    [ForeignKey("DoctorId")]
    public Doctor Doctor { get; set; } = null!;

    [Required]
    [MaxLength(20)]
    public string DayOfWeek { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string StartTime { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string EndTime { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
