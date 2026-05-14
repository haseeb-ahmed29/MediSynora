using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediSynora.Models;

public class VideoCallSession
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    [ForeignKey("AppointmentId")]
    public Appointment Appointment { get; set; } = null!;

    [MaxLength(120)]
    public string Provider { get; set; } = "WebRTC";

    [MaxLength(160)]
    public string RoomName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? JoinUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }
}
