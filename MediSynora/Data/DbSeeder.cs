using MediSynora.Models;
using MediSynora.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediSynora.Data;

public class DbSeeder
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly MediSynoraDbContext _context;

    public DbSeeder(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        MediSynoraDbContext context)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _context = context;
    }

    public async Task SeedAsync()
    {
        await _context.Database.MigrateAsync();

        foreach (var role in new[] { "Admin", "Doctor", "Patient" })
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var admin = await EnsureUserAsync("admin@medisynora.com", "Admin User", "Admin", "admin123");
        var patientUser = await EnsureUserAsync("patient@medisynora.com", "Ayesha Khan", "Patient", "patient123");

        var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == patientUser.Id);
        if (patient == null)
        {
            patient = new Patient
            {
                UserId = patientUser.Id,
                FullName = patientUser.FullName,
                Age = 29,
                Gender = "Female",
                BloodGroup = "B+",
                Address = "Gulberg, Lahore",
                InsuranceProvider = "Jubilee Health"
            };
            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();
        }

        var doctors = new[]
        {
            new SeedDoctor("doctor@medisynora.com", "doctor123", "Dr. Hamza Ahmed", "Cardiology", 14, 2500m, "Lahore", "English, Urdu, Punjabi", "Mon-Fri 09:00 AM - 02:00 PM"),
            new SeedDoctor("dr.sara@medisynora.com", "doctor123", "Dr. Sara Malik", "Radiology", 11, 2200m, "Karachi", "English, Urdu", "Mon, Wed, Sat 11:00 AM - 04:00 PM"),
            new SeedDoctor("dr.bilal@medisynora.com", "doctor123", "Dr. Bilal Raza", "Orthopedics", 16, 2800m, "Islamabad", "English, Urdu", "Tue-Thu 03:00 PM - 08:00 PM"),
            new SeedDoctor("dr.mehreen@medisynora.com", "doctor123", "Dr. Mehreen Shah", "Dermatology", 9, 1800m, "Faisalabad", "English, Urdu, Punjabi", "Daily 10:00 AM - 01:00 PM"),
            new SeedDoctor("dr.usman@medisynora.com", "doctor123", "Dr. Usman Tariq", "Pediatrics", 12, 2000m, "Peshawar", "English, Urdu, Pashto", "Mon-Fri 05:00 PM - 09:00 PM"),
            new SeedDoctor("dr.nida@medisynora.com", "doctor123", "Dr. Nida Farooq", "Neurology", 13, 3200m, "Multan", "English, Urdu, Saraiki", "Tue, Thu, Sat 12:00 PM - 05:00 PM")
        };

        foreach (var seed in doctors)
        {
            var user = await EnsureUserAsync(seed.Email, seed.Name, "Doctor", seed.Password);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor == null)
            {
                doctor = new Doctor
                {
                    UserId = user.Id,
                    FullName = seed.Name,
                    Specialty = seed.Specialty,
                    ExperienceYears = seed.Experience,
                    ConsultationFee = seed.Fee,
                    Location = seed.City,
                    Languages = seed.Languages,
                    Rating = 4.6 + (seed.Experience % 4) * .1,
                    ReviewCount = 90 + seed.Experience * 7,
                    Bio = $"{seed.Availability}. Online video, audio call, and secure chat consultations available.",
                    ProfileImageUrl = $"/images/doctors/{seed.Email.Split('@')[0]}.jpg",
                    IsAvailable = true
                };
                _context.Doctors.Add(doctor);
                await _context.SaveChangesAsync();
            }

            if (!await _context.DoctorAvailabilities.AnyAsync(a => a.DoctorId == doctor.Id))
            {
                var parts = seed.Availability.Split(' ', 2);
                _context.DoctorAvailabilities.Add(new DoctorAvailability
                {
                    DoctorId = doctor.Id,
                    DayOfWeek = parts[0].TrimEnd(','),
                    StartTime = seed.Availability.Contains("09:00") ? "09:00 AM" : "11:00 AM",
                    EndTime = seed.Availability.Contains("09:00") ? "02:00 PM" : "04:00 PM",
                    IsActive = true
                });
            }
        }

        await _context.SaveChangesAsync();
        await SeedClinicalDataAsync(patient, admin.Id);
    }

    private async Task<ApplicationUser> EnsureUserAsync(string email, string fullName, string role, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                Role = role,
                EmailConfirmed = true
            };
            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await _userManager.IsInRoleAsync(user, role))
        {
            await _userManager.AddToRoleAsync(user, role);
        }

        if (user.Role != role || user.FullName != fullName)
        {
            user.Role = role;
            user.FullName = fullName;
            await _userManager.UpdateAsync(user);
        }

        return user;
    }

    private async Task SeedClinicalDataAsync(Patient patient, string adminUserId)
    {
        var firstDoctor = await _context.Doctors.OrderBy(d => d.Id).FirstOrDefaultAsync();
        if (firstDoctor == null) return;

        if (!await _context.Appointments.AnyAsync())
        {
            var appointment = new Appointment
            {
                DoctorId = firstDoctor.Id,
                PatientId = patient.Id,
                Reason = "Chest discomfort and follow-up ECG review",
                AppointmentDate = DateTime.Today.AddDays(1),
                TimeSlot = "10:00 AM",
                ConsultationType = ConsultationType.VideoCall,
                Status = AppointmentStatus.Upcoming
            };
            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            _context.Invoices.Add(new Invoice
            {
                InvoiceNumber = $"INV-{DateTime.Now:yyyy}-001",
                AppointmentId = appointment.Id,
                PatientId = patient.Id,
                TotalAmount = firstDoctor.ConsultationFee,
                InsuranceProvider = patient.InsuranceProvider,
                InsuredAmount = 0,
                Status = InvoiceStatus.Pending
            });
        }

        if (!await _context.HealthRecords.AnyAsync(hr => hr.PatientId == patient.Id))
        {
            _context.HealthRecords.AddRange(
                new HealthRecord
                {
                    PatientId = patient.Id,
                    FileName = "Chest X-Ray Report",
                    FileType = "Radiology",
                    FilePath = "/images/records/xray-sample.jpg",
                    FileSize = "1.8 MB",
                    Notes = "Sample record placeholder. Replace image from wwwroot/images/records."
                },
                new HealthRecord
                {
                    PatientId = patient.Id,
                    FileName = "Blood Test Panel",
                    FileType = "Lab Report",
                    FilePath = "/images/records/lab-report-sample.jpg",
                    FileSize = "940 KB",
                    Notes = "CBC and lipid profile sample."
                });
        }

        if (!await _context.Notifications.AnyAsync())
        {
            _context.Notifications.AddRange(
                new Notification
                {
                    UserId = patient.UserId,
                    Title = "Welcome to MediSynora",
                    Message = "Your patient portal is ready with sample appointment and records.",
                    Icon = "fa-check-circle",
                    Color = "text-emerald-400"
                },
                new Notification
                {
                    UserId = adminUserId,
                    Title = "Portal seeded",
                    Message = "Demo doctors, patient, appointment, and invoice data has been created.",
                    Icon = "fa-info-circle",
                    Color = "text-cyan-400"
                });
        }

        await _context.SaveChangesAsync();
    }

    private sealed record SeedDoctor(
        string Email,
        string Password,
        string Name,
        string Specialty,
        int Experience,
        decimal Fee,
        string City,
        string Languages,
        string Availability);
}
