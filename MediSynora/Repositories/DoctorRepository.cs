using Microsoft.EntityFrameworkCore;
using MediSynora.Data;
using MediSynora.Models;

namespace MediSynora.Repositories;

public class DoctorRepository : Repository<Doctor>, IDoctorRepository
{
    public DoctorRepository(MediSynoraDbContext context) : base(context) { }

    public async Task<IEnumerable<Doctor>> GetFilteredDoctorsAsync(string? search, string? specialty, string? location)
    {
        var query = _context.Doctors.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(d => d.FullName.ToLower().Contains(search.ToLower()));

        if (!string.IsNullOrWhiteSpace(specialty))
            query = query.Where(d => d.Specialty == specialty);

        if (!string.IsNullOrWhiteSpace(location))
            query = query.Where(d => d.Location == location);

        return await query.OrderBy(d => d.FullName).ToListAsync();
    }

    public async Task<Doctor?> GetDoctorByUserIdAsync(string userId)
    {
        return await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
    }
}