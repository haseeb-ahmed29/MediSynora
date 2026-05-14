using MediSynora.Data;
using MediSynora.Models;
using MediSynora.Models.Enums;
using MediSynora.Repositories;
using MediSynora.Services;
using MediSynora.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MediSynora.Controllers;

[Authorize(Roles = "Patient")]
public class PatientController : Controller
{
    private readonly MediSynoraDbContext _context;
    private readonly IDoctorRepository _doctorRepo;
    private readonly IAppointmentRepository _appointmentRepo;
    private readonly INotificationService _notificationService;

    public PatientController(
        MediSynoraDbContext context,
        IDoctorRepository doctorRepo,
        IAppointmentRepository appointmentRepo,
        INotificationService notificationService)
    {
        _context = context;
        _doctorRepo = doctorRepo;
        _appointmentRepo = appointmentRepo;
        _notificationService = notificationService;
    }

    private async Task<Patient?> GetPatientAsync()
    {
        var userId = _context.Users.First(u => u.UserName == User.Identity!.Name).Id;
        return await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
    }

    private string GetCurrentUserId()
    {
        return _context.Users.First(u => u.UserName == User.Identity!.Name).Id;
    }

    public async Task<IActionResult> Dashboard()
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var appts = await _appointmentRepo.GetByPatientIdAsync(patient.Id);
        var upcoming = appts.Where(a => a.Status == AppointmentStatus.Upcoming).ToList();
        var records = await _context.HealthRecords
            .Where(hr => hr.PatientId == patient.Id)
            .OrderByDescending(hr => hr.UploadedAt).Take(4).ToListAsync();
        var userId = GetCurrentUserId();
        var notifications = await _notificationService.GetUserNotificationsAsync(userId);

        return View(new PatientDashboardViewModel
        {
            UpcomingAppointmentsCount = upcoming.Count,
            TotalRecordsCount = await _context.HealthRecords.CountAsync(hr => hr.PatientId == patient.Id),
            PrescriptionsCount = appts.Count(a => a.Prescription != null),
            PendingInvoicesCount = await _context.Invoices.CountAsync(i => i.PatientId == patient.Id && i.Status == InvoiceStatus.Pending),
            UpcomingAppointments = upcoming,
            RecentRecords = records,
            RecentNotifications = notifications.Take(4).ToList()
        });
    }

    public async Task<IActionResult> FindDoctors(string? search, string? specialty, string? location)
    {
        var doctors = await _doctorRepo.GetFilteredDoctorsAsync(search, specialty, location);
        var specialties = await _context.Doctors.Select(d => d.Specialty).Distinct().ToListAsync();
        var locations = await _context.Doctors.Where(d => d.Location != null).Select(d => d.Location).Distinct().ToListAsync();

        ViewBag.Specialties = new SelectList(specialties);
        ViewBag.Locations = new SelectList(locations);
        ViewBag.Search = search;
        ViewBag.SelectedSpecialty = specialty;
        ViewBag.SelectedLocation = location;

        return View(doctors);
    }

    [HttpGet]
    public async Task<IActionResult> BookAppointment(int doctorId)
    {
        var doctor = await _doctorRepo.GetByIdAsync(doctorId);
        if (doctor == null) return NotFound();

        var slots = await _context.DoctorAvailabilities
            .Where(a => a.DoctorId == doctorId && a.IsActive)
            .Select(a => $"{a.DayOfWeek}: {a.StartTime} - {a.EndTime}")
            .ToListAsync();

        if (!slots.Any())
        {
            slots = new List<string> { "Monday: 09:00 AM - 02:00 PM", "Wednesday: 03:00 PM - 07:00 PM", "Saturday: 11:00 AM - 04:00 PM" };
        }

        return View(new BookAppointmentViewModel
        {
            DoctorId = doctorId,
            DoctorName = doctor.FullName,
            DoctorSpecialty = doctor.Specialty,
            DoctorFee = doctor.ConsultationFee,
            AvailableTimeSlots = slots
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookAppointment(BookAppointmentViewModel model)
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();
        if (!ModelState.IsValid) return View(model);

        var appointment = new Appointment
        {
            DoctorId = model.DoctorId,
            PatientId = patient.Id,
            Reason = model.Reason,
            Symptoms = model.Symptoms,
            AppointmentDate = model.AppointmentDate,
            TimeSlot = model.TimeSlot,
            ConsultationType = model.ConsultationType,
            Status = AppointmentStatus.Pending
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var doctor = await _doctorRepo.GetByIdAsync(model.DoctorId);
        _context.Invoices.Add(new Invoice
        {
            InvoiceNumber = $"INV-{DateTime.Now:yyyy}-{_context.Invoices.Count() + 1:D3}",
            AppointmentId = appointment.Id,
            PatientId = patient.Id,
            TotalAmount = doctor!.ConsultationFee,
            InsuranceProvider = model.InsuranceProvider,
            InsuredAmount = 0,
            Status = InvoiceStatus.Pending
        });
        await _context.SaveChangesAsync();

        var userId = GetCurrentUserId();
        var adminIds = await _context.Users.Where(u => u.Role == "Admin").Select(u => u.Id).ToListAsync();
        foreach (var adminId in adminIds)
        {
            await _notificationService.CreateAsync(adminId, "Appointment approval needed",
                $"{patient.FullName} requested {doctor.FullName} for {model.AppointmentDate:dd MMM yyyy} at {model.TimeSlot}.",
                "fa-calendar-check", "text-cyan-400");
        }

        await _notificationService.CreateAsync(userId, "Appointment Request Sent",
            $"Your request with {doctor.FullName} is pending admin approval.",
            "fa-calendar-check", "text-emerald-400");

        TempData["Success"] = "Appointment request sent. Admin approval is pending.";
        return RedirectToAction(nameof(MyAppointments));
    }

    public async Task<IActionResult> Reports()
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var reports = await _context.MedicalReports
            .Include(r => r.Appointment).ThenInclude(a => a!.Doctor)
            .Where(r => r.PatientId == patient.Id)
            .OrderByDescending(r => r.UploadedAt)
            .ToListAsync();
        return View(reports);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadReport(string title, string reportType, int? appointmentId, string? notes, IFormFile file)
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();
        if (file == null || file.Length == 0)
        {
            TempData["Info"] = "Please select a file.";
            return RedirectToAction(nameof(Reports));
        }

        var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "application/pdf" };
        if (!allowedTypes.Contains(file.ContentType))
        {
            TempData["Info"] = "Only JPG, PNG, WEBP, and PDF files are allowed.";
            return RedirectToAction(nameof(Reports));
        }

        var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "reports");
        Directory.CreateDirectory(uploadsDir);
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(uploadsDir, fileName);
        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        _context.MedicalReports.Add(new MedicalReport
        {
            PatientId = patient.Id,
            AppointmentId = appointmentId,
            Title = string.IsNullOrWhiteSpace(title) ? file.FileName : title,
            ReportType = string.IsNullOrWhiteSpace(reportType) ? "General" : reportType,
            FilePath = $"/uploads/reports/{fileName}",
            ContentType = file.ContentType,
            FileSize = $"{(file.Length / 1024.0 / 1024.0):F1} MB",
            Notes = notes
        });
        await _context.SaveChangesAsync();

        TempData["Success"] = "Report uploaded successfully.";
        return RedirectToAction(nameof(Reports));
    }

    public async Task<IActionResult> MyAppointments(AppointmentStatus? status)
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        IEnumerable<Appointment> appointments;
        if (status.HasValue)
            appointments = await _appointmentRepo.GetFilteredAsync(patient.Id, null, status.Value);
        else
            appointments = await _appointmentRepo.GetByPatientIdAsync(patient.Id);

        ViewBag.CurrentFilter = status;
        return View(appointments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == patient.Id);
        if (appointment == null) return NotFound();

        appointment.Status = AppointmentStatus.Cancelled;
        await _context.SaveChangesAsync();

        TempData["Info"] = "Appointment cancelled.";
        return RedirectToAction(nameof(MyAppointments));
    }

    public async Task<IActionResult> HealthRecords()
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var records = await _context.HealthRecords
            .Where(hr => hr.PatientId == patient.Id)
            .OrderByDescending(hr => hr.UploadedAt).ToListAsync();
        return View(records);
    }

    [HttpGet]
    public IActionResult UploadRecord()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadRecord(HealthRecord model, IFormFile? file)
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();
        if (!ModelState.IsValid) return View(model);

        if (file != null && file.Length > 0)
        {
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "records");
            Directory.CreateDirectory(uploadsDir);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(uploadsDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            model.FilePath = $"/uploads/records/{fileName}";
            model.FileSize = $"{(file.Length / 1024.0 / 1024.0):F1} MB";
        }

        model.PatientId = patient.Id;
        model.UploadedAt = DateTime.UtcNow;
        model.FileName = string.IsNullOrEmpty(model.FileName) && file != null ? file.FileName : model.FileName;

        _context.HealthRecords.Add(model);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Health record uploaded successfully!";
        return RedirectToAction(nameof(HealthRecords));
    }

    public async Task<IActionResult> Prescriptions()
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var prescriptions = await _context.Prescriptions
            .Include(p => p.Doctor)
            .Include(p => p.Medicines)
            .Include(p => p.Appointment)
            .Where(p => p.Appointment.PatientId == patient.Id)
            .OrderByDescending(p => p.CreatedAt).ToListAsync();
        return View(prescriptions);
    }

    public async Task<IActionResult> Invoices()
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var invoices = await _context.Invoices
            .Include(i => i.Appointment).ThenInclude(a => a.Doctor)
            .Where(i => i.PatientId == patient.Id)
            .OrderByDescending(i => i.CreatedAt).ToListAsync();

        return View(new InvoiceViewModel
        {
            Invoices = invoices,
            TotalAmount = invoices.Sum(i => i.TotalAmount),
            TotalInsured = invoices.Sum(i => i.InsuredAmount)
        });
    }

    public async Task<IActionResult> Chat(int appointmentId)
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var appointment = await _context.Appointments
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.PatientId == patient.Id);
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
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment == null) return NotFound();

        _context.ChatMessages.Add(new ChatMessage
        {
            AppointmentId = appointmentId,
            SenderId = userId,
            ReceiverId = appointment.Doctor.UserId,
            Message = message
        });
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Chat), new { appointmentId });
    }

    public async Task<IActionResult> VideoConsultation(int appointmentId)
    {
        var patient = await GetPatientAsync();
        if (patient == null) return NotFound();

        var appointment = await _context.Appointments
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.PatientId == patient.Id);
        if (appointment == null) return NotFound();

        ViewBag.Appointment = appointment;
        return View();
    }

    public async Task<IActionResult> Notifications()
    {
        var userId = GetCurrentUserId();
        var notifications = await _notificationService.GetUserNotificationsAsync(userId);
        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var userId = GetCurrentUserId();
        await _notificationService.MarkAsReadAsync(id, userId);
        return RedirectToAction(nameof(Notifications));
    }
}
