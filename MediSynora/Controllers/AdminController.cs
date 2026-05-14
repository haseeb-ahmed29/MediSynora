using MediSynora.Data;
using MediSynora.Models;
using MediSynora.Models.Enums;
using MediSynora.Repositories;
using MediSynora.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediSynora.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly MediSynoraDbContext _context;
    private readonly IRepository<Doctor> _doctorRepo;
    private readonly IRepository<Patient> _patientRepo;
    private readonly IAppointmentRepository _appointmentRepo;

    public AdminController(
        MediSynoraDbContext context,
        IRepository<Doctor> doctorRepo,
        IRepository<Patient> patientRepo,
        IAppointmentRepository appointmentRepo)
    {
        _context = context;
        _doctorRepo = doctorRepo;
        _patientRepo = patientRepo;
        _appointmentRepo = appointmentRepo;
    }

    public async Task<IActionResult> Dashboard()
    {
        var doctors = await _doctorRepo.GetAllAsync();
        var patients = await _patientRepo.GetAllAsync();
        var allAppts = await _appointmentRepo.GetAllAsync();
        var invoices = await _context.Invoices.ToListAsync();

        return View(new AdminDashboardViewModel
        {
            TotalDoctors = doctors.Count(),
            TotalPatients = patients.Count(),
            TotalAppointments = allAppts.Count(),
            TotalRevenue = invoices.Sum(i => i.TotalAmount),
            RecentAppointments = allAppts.OrderByDescending(a => ((DateTime)a.AppointmentDate).Ticks).Take(5).ToList(),
            Doctors = doctors.ToList(),
            Patients = patients.ToList()
        });
    }

    public async Task<IActionResult> ManageDoctors()
    {
        var doctors = await _doctorRepo.GetAllAsync();
        return View(doctors);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDoctorAvailability(int id)
    {
        var doctor = await _doctorRepo.GetByIdAsync(id);
        if (doctor != null)
        {
            doctor.IsAvailable = !doctor.IsAvailable;
            await _doctorRepo.UpdateAsync(doctor);
        }
        return RedirectToAction(nameof(ManageDoctors));
    }

    public async Task<IActionResult> ManagePatients()
    {
        var patients = await _patientRepo.GetAllAsync();
        return View(patients);
    }

    public async Task<IActionResult> AllAppointments(AppointmentStatus? status)
    {
        IEnumerable<Appointment> appointments;
        if (status.HasValue)
            appointments = await _appointmentRepo.GetFilteredAsync(null, null, status.Value);
        else
            appointments = await _appointmentRepo.GetAllAsync();

        ViewBag.CurrentFilter = status;
        ViewBag.Doctors = await _context.Doctors.OrderBy(d => d.FullName).ToListAsync();
        return View(appointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAppointment(int id, int? doctorId, string? adminNotes)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (appointment == null) return NotFound();

        if (doctorId.HasValue && await _context.Doctors.AnyAsync(d => d.Id == doctorId.Value))
        {
            appointment.DoctorId = doctorId.Value;
        }

        appointment.Status = AppointmentStatus.Approved;
        appointment.ApprovedAt = DateTime.UtcNow;
        appointment.AdminNotes = adminNotes;
        appointment.ApprovedByUserId = _context.Users.First(u => u.UserName == User.Identity!.Name).Id;

        if (!await _context.VideoCallSessions.AnyAsync(v => v.AppointmentId == appointment.Id))
        {
            _context.VideoCallSessions.Add(new VideoCallSession
            {
                AppointmentId = appointment.Id,
                Provider = "WebRTC",
                RoomName = $"medisynora-{appointment.Id}-{Guid.NewGuid():N}",
                JoinUrl = Url.Action("VideoConsultation", "Patient", new { appointmentId = appointment.Id }, Request.Scheme)
            });
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(AllAppointments));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectAppointment(int id, string? adminNotes)
    {
        var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment == null) return NotFound();

        appointment.Status = AppointmentStatus.Rejected;
        appointment.AdminNotes = adminNotes;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(AllAppointments));
    }

    public async Task<IActionResult> Reports()
    {
        var reports = await _context.MedicalReports
            .Include(r => r.Patient)
            .Include(r => r.Appointment).ThenInclude(a => a!.Doctor)
            .OrderByDescending(r => r.UploadedAt)
            .ToListAsync();
        return View(reports);
    }
}
