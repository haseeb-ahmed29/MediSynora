using MediSynora.Models;

namespace MediSynora.ViewModels;

public class DoctorDashboardViewModel
{
    public int TotalAppointments { get; set; }
    public int UpcomingTodayCount { get; set; }
    public int TotalPatients { get; set; }
    public double AverageRating { get; set; }
    public List<Appointment> TodayAppointments { get; set; } = new();
    public List<Appointment> RecentCompleted { get; set; } = new();
}