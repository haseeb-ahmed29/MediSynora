using MediSynora.Data;
using MediSynora.Models;
using MediSynora.Models.Enums;
using MediSynora.Repositories;
using MediSynora.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediSynora.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorController : Controller
{
    private readonly MediSynoraDbContext _context;
    private readonly IAppointmentRepository _appointmentRepo;

    public DoctorController(
        MediSynoraDbContext context,
        IAppointmentRepository appointmentRepo)
    {
        _context = context;
        _appointmentRepo = appointmentRepo;
    }

    private async Task<Doctor?> GetDoctorAsync()
    {
        var userId = _context.Users.First(u => u.UserName == User.Identity!.Name).Id;
        return await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
    }

    private string GetCurrentUserId()
    {
        return _context.Users.First(u => u.UserName == User.Identity!.Name).Id;
    }

    public async Task<IActionResult> Dashboard()
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var allAppts = await _appointmentRepo.GetByDoctorIdAsync(doctor.Id);
        var patientIds = allAppts.Select(a => a.PatientId).Distinct().ToList();

        return View(new DoctorDashboardViewModel
        {
            TotalAppointments = allAppts.Count(),
            UpcomingTodayCount = allAppts.Count(a => a.Status == AppointmentStatus.Upcoming),
            TotalPatients = patientIds.Count,
            AverageRating = doctor.Rating,
            TodayAppointments = allAppts.Where(a => a.Status == AppointmentStatus.Upcoming).ToList(),
            RecentCompleted = allAppts.Where(a => a.Status == AppointmentStatus.Completed).Take(5).ToList()
        });
    }

    public async Task<IActionResult> Appointments(AppointmentStatus? status)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        IEnumerable<Appointment> appointments;
        if (status.HasValue)
            appointments = await _appointmentRepo.GetFilteredAsync(null, doctor.Id, status.Value);
        else
            appointments = await _appointmentRepo.GetByDoctorIdAsync(doctor.Id);

        ViewBag.CurrentFilter = status;
        return View(appointments);
    }

    public async Task<IActionResult> Profile()
    {
        var doctor = await _context.Doctors
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.User.UserName == User.Identity!.Name);
        if (doctor == null) return NotFound();

        return View(doctor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(string specialty, int experienceYears, decimal consultationFee, string? bio, string? languages, IFormFile? profileImage)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        doctor.Specialty = specialty;
        doctor.ExperienceYears = experienceYears;
        doctor.ConsultationFee = consultationFee;
        doctor.Bio = bio;
        doctor.Languages = languages;

        if (profileImage != null && profileImage.Length > 0)
        {
            var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp" };
            if (allowedTypes.Contains(profileImage.ContentType))
            {
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "doctors");
                Directory.CreateDirectory(uploadsDir);
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(profileImage.FileName)}";
                var filePath = Path.Combine(uploadsDir, fileName);
                await using var stream = new FileStream(filePath, FileMode.Create);
                await profileImage.CopyToAsync(stream);
                doctor.ProfileImageUrl = $"/uploads/doctors/{fileName}";
            }
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(string dayOfWeek, string startTime, string endTime)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        _context.DoctorAvailabilities.Add(new DoctorAvailability
        {
            DoctorId = doctor.Id,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime,
            IsActive = true
        });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var availability = await _context.DoctorAvailabilities.FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);
        if (availability != null)
        {
            _context.DoctorAvailabilities.Remove(availability);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> Reports(int appointmentId)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.DoctorId == doctor.Id);
        if (appointment == null) return NotFound();

        var reports = await _context.MedicalReports
            .Where(r => r.PatientId == appointment.PatientId && (r.AppointmentId == null || r.AppointmentId == appointmentId))
            .OrderByDescending(r => r.UploadedAt)
            .ToListAsync();

        ViewBag.Appointment = appointment;
        return View(reports);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteAppointment(int id)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);
        if (appointment == null) return NotFound();

        appointment.Status = AppointmentStatus.Completed;
        await _context.SaveChangesAsync();

        var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.AppointmentId == id);
        if (invoice != null)
        {
            invoice.Status = InvoiceStatus.Paid;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Appointments));
    }

    public async Task<IActionResult> MyPatients()
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var patientIds = await _context.Appointments
            .Where(a => a.DoctorId == doctor.Id).Select(a => a.PatientId).Distinct().ToListAsync();

        var patients = await _context.Patients
            .Where(p => patientIds.Contains(p.Id)).ToListAsync();

        return View(patients);
    }

    [HttpGet]
    public async Task<IActionResult> CreatePrescription(int appointmentId)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.DoctorId == doctor.Id);
        if (appointment == null) return NotFound();

        ViewBag.Appointment = appointment;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePrescription(int appointmentId, string diagnosis, string notes,
        DateTime? followUpDate, List<string> medicineNames, List<string> dosages, List<string> durations)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        if (string.IsNullOrWhiteSpace(diagnosis))
        {
            ModelState.AddModelError("Diagnosis", "Diagnosis is required");
            return await CreatePrescription(appointmentId);
        }

        var prescription = new Prescription
        {
            AppointmentId = appointmentId,
            DoctorId = doctor.Id,
            Diagnosis = diagnosis,
            Notes = notes,
            FollowUpDate = followUpDate,
            Medicines = new List<PrescriptionMedicine>()
        };

        if (medicineNames != null)
        {
            for (int i = 0; i < medicineNames.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(medicineNames[i]))
                {
                    prescription.Medicines.Add(new PrescriptionMedicine
                    {
                        MedicineName = medicineNames[i],
                        Dosage = dosages?.ElementAtOrDefault(i) ?? "",
                        Duration = durations?.ElementAtOrDefault(i) ?? ""
                    });
                }
            }
        }

        _context.Prescriptions.Add(prescription);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Prescription created successfully!";
        return RedirectToAction(nameof(Appointments));
    }

    public async Task<IActionResult> Chat(int appointmentId)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.DoctorId == doctor.Id);
        if (appointment == null) return NotFound();

        var messages = await _context.ChatMessages
            .Where(cm => cm.AppointmentId == appointmentId)
            .OrderBy(cm => cm.SentAt).ToListAsync();

        ViewBag.Appointment = appointment;
        return View(messages);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage(int appointmentId, string message)
    {
        var userId = GetCurrentUserId();
        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment == null) return NotFound();

        _context.ChatMessages.Add(new ChatMessage
        {
            AppointmentId = appointmentId,
            SenderId = userId,
            ReceiverId = appointment.Patient.UserId,
            Message = message
        });
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Chat), new { appointmentId });
    }

    public async Task<IActionResult> VideoConsultation(int appointmentId)
    {
        var doctor = await GetDoctorAsync();
        if (doctor == null) return NotFound();

        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.DoctorId == doctor.Id);
        if (appointment == null) return NotFound();

        ViewBag.Appointment = appointment;
        return View();
    }
}
