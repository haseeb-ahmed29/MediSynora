using MediSynora.Models;
using MediSynora.Models.Enums;

namespace MediSynora.Repositories;

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<IEnumerable<Appointment>> GetByPatientIdAsync(int patientId);
    Task<IEnumerable<Appointment>> GetByDoctorIdAsync(int doctorId);
    Task<IEnumerable<Appointment>> GetFilteredAsync(int? patientId, int? doctorId, AppointmentStatus? status);
}