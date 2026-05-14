using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MediSynora.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    public string? Role { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Patient? PatientProfile { get; set; }
    public Doctor? DoctorProfile { get; set; }
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<ChatMessage> SentMessages { get; set; } = new List<ChatMessage>();
}