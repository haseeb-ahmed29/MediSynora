using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MediSynora.Models.Enums;

namespace MediSynora.Models;

public class Invoice
{
    public int Id { get; set; }

    [MaxLength(30)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public int AppointmentId { get; set; }

    [ForeignKey("AppointmentId")]
    public Appointment Appointment { get; set; } = null!;

    public int PatientId { get; set; }

    [ForeignKey("PatientId")]
    public Patient Patient { get; set; } = null!;

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; }

    [MaxLength(200)]
    public string? InsuranceProvider { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal InsuredAmount { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}