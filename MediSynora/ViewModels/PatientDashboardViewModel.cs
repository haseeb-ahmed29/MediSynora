using MediSynora.Models;

namespace MediSynora.ViewModels;

public class PatientDashboardViewModel
{
    public int UpcomingAppointmentsCount { get; set; }
    public int TotalRecordsCount { get; set; }
    public int PrescriptionsCount { get; set; }
    public int PendingInvoicesCount { get; set; }
    public List<Appointment> UpcomingAppointments { get; set; } = new();
    public List<HealthRecord> RecentRecords { get; set; } = new();
    public List<Notification> RecentNotifications { get; set; } = new();
}