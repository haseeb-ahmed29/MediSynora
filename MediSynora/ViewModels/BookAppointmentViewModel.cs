using System.ComponentModel.DataAnnotations;
using MediSynora.Models.Enums;

namespace MediSynora.ViewModels;

public class BookAppointmentViewModel
{
    public int DoctorId { get; set; }

    [Required(ErrorMessage = "Reason is required")]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(1200)]
    public string? Symptoms { get; set; }

    [Required(ErrorMessage = "Select a date")]
    [DataType(DataType.Date)]
    public DateTime AppointmentDate { get; set; }

    [Required(ErrorMessage = "Select a time slot")]
    public string TimeSlot { get; set; } = string.Empty;

    public ConsultationType ConsultationType { get; set; } = ConsultationType.VideoCall;

    public string? InsuranceProvider { get; set; }

    public string? DoctorName { get; set; }
    public string? DoctorSpecialty { get; set; }
    public decimal DoctorFee { get; set; }
    public List<string> AvailableTimeSlots { get; set; } = new();
}
