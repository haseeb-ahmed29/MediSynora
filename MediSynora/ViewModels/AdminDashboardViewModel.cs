using MediSynora.Models;

namespace MediSynora.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalDoctors { get; set; }
    public int TotalPatients { get; set; }
    public int TotalAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<Appointment> RecentAppointments { get; set; } = new();
    public List<Doctor> Doctors { get; set; } = new();
    public List<Patient> Patients { get; set; } = new();
}