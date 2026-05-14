using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediSynora.Models.Enums;

namespace MediSynora.Models;

public class Appointment
{
    public int Id { get; set; }

    public int DoctorId { get; set; }

    [ForeignKey("DoctorId")]
    public Doctor Doctor { get; set; } = null!;

    public int PatientId { get; set; }

    [ForeignKey("PatientId")]
    public Patient Patient { get; set; } = null!;

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(1200)]
    public string? Symptoms { get; set; }

    public DateTime AppointmentDate { get; set; }

    [MaxLength(20)]
    public string TimeSlot { get; set; } = string.Empty;

    public ConsultationType ConsultationType { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Upcoming;

    [MaxLength(500)]
    public string? AdminNotes { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? ApprovedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Prescription? Prescription { get; set; }
    public Invoice? Invoice { get; set; }
    public ICollection<MedicalReport> MedicalReports { get; set; } = new List<MedicalReport>();
    public VideoCallSession? VideoCallSession { get; set; }
}
