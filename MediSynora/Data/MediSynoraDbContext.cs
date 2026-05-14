using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MediSynora.Models;

namespace MediSynora.Data;

public class MediSynoraDbContext : IdentityDbContext<ApplicationUser>
{
    public MediSynoraDbContext(DbContextOptions<MediSynoraDbContext> options)
        : base(options)
    {
    }

    public DbSet<Doctor> Doctors { get; set; }
    public DbSet<Patient> Patients { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<HealthRecord> HealthRecords { get; set; }
    public DbSet<Prescription> Prescriptions { get; set; }
    public DbSet<PrescriptionMedicine> PrescriptionMedicines { get; set; }
    public DbSet<ChatMessage> ChatMessages { get; set; }
    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<DoctorAvailability> DoctorAvailabilities { get; set; }
    public DbSet<MedicalReport> MedicalReports { get; set; }
    public DbSet<VideoCallSession> VideoCallSessions { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Doctor>()
            .HasOne(d => d.User)
            .WithOne(u => u.DoctorProfile)
            .HasForeignKey<Doctor>(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Patient>()
            .HasOne(p => p.User)
            .WithOne(u => u.PatientProfile)
            .HasForeignKey<Patient>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Appointment>()
            .HasOne(a => a.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Prescription>()
            .HasOne(p => p.Appointment)
            .WithOne(a => a.Prescription)
            .HasForeignKey<Prescription>(p => p.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PrescriptionMedicine>()
            .HasOne(pm => pm.Prescription)
            .WithMany(p => p.Medicines)
            .HasForeignKey(pm => pm.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<HealthRecord>()
            .HasOne(hr => hr.Patient)
            .WithMany(p => p.HealthRecords)
            .HasForeignKey(hr => hr.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ChatMessage>()
            .HasOne(cm => cm.Appointment)
            .WithMany()
            .HasForeignKey(cm => cm.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ChatMessage>()
            .HasOne(cm => cm.Sender)
            .WithMany(u => u.SentMessages)
            .HasForeignKey(cm => cm.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Invoice>()
            .HasOne(inv => inv.Appointment)
            .WithOne(a => a.Invoice)
            .HasForeignKey<Invoice>(inv => inv.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Invoice>()
            .HasOne(inv => inv.Patient)
            .WithMany(p => p.Invoices)
            .HasForeignKey(inv => inv.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Invoice>()
            .HasIndex(inv => inv.InvoiceNumber)
            .IsUnique();

        builder.Entity<DoctorAvailability>()
            .HasOne(a => a.Doctor)
            .WithMany(d => d.Availabilities)
            .HasForeignKey(a => a.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MedicalReport>()
            .HasOne(r => r.Patient)
            .WithMany(p => p.MedicalReports)
            .HasForeignKey(r => r.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MedicalReport>()
            .HasOne(r => r.Appointment)
            .WithMany(a => a.MedicalReports)
            .HasForeignKey(r => r.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<VideoCallSession>()
            .HasOne(v => v.Appointment)
            .WithOne(a => a.VideoCallSession)
            .HasForeignKey<VideoCallSession>(v => v.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
