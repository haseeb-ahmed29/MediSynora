using MediSynora.Models;

namespace MediSynora.Repositories;

public interface IDoctorRepository : IRepository<Doctor>
{
    Task<IEnumerable<Doctor>> GetFilteredDoctorsAsync(string? search, string? specialty, string? location);
    Task<Doctor?> GetDoctorByUserIdAsync(string userId);
}