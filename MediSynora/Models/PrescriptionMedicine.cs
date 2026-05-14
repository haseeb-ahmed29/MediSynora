using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediSynora.Models;

public class PrescriptionMedicine
{
    public int Id { get; set; }

    public int PrescriptionId { get; set; }

    [ForeignKey("PrescriptionId")]
    public Prescription Prescription { get; set; } = null!;

    [Required]
    [MaxLength(200)]
    public string MedicineName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Dosage { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Duration { get; set; } = string.Empty;
}