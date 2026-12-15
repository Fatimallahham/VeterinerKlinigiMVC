using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.Dtos;

namespace VeterinerKlinigiMVC.Services
{
    public interface IVeterinarianService
    {
        Task<List<VeterinarianDto>> GetVeterinariansAsync(bool onlyActive = true, string? specialty = null, int? serviceId = null);
        Task<VeterinarianDto?> GetVeterinarianByIdAsync(int id);
        Task<List<ServiceSummaryDto>> GetActiveServicesAsync();
        Task<List<PetDto>> GetPetsForUserAsync(string userId, bool isStaff);
    }

    public class VeterinarianService : IVeterinarianService
    {
        private readonly ApplicationDbContext _context;

        public VeterinarianService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<VeterinarianDto>> GetVeterinariansAsync(
            bool onlyActive = true,
            string? specialty = null,
            int? serviceId = null)
        {
            var query = _context.Veterinarians
                .AsNoTracking()
                .Include(v => v.Clinic)
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .AsQueryable();

            if (onlyActive)
            {
                query = query.Where(v => v.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(specialty))
            {
                var term = specialty.Trim().ToLower();
                query = query.Where(v => v.Specialty.ToLower().Contains(term));
            }

            if (serviceId.HasValue)
            {
                query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));
            }

            var vets = await query
                .OrderBy(v => v.FullName)
                .ToListAsync();

            return vets.Select(MapToDto).ToList();
        }

        public async Task<VeterinarianDto?> GetVeterinarianByIdAsync(int id)
        {
            var vet = await _context.Veterinarians
                .AsNoTracking()
                .Include(v => v.Clinic)
                .Include(v => v.VeterinarianServices)
                    .ThenInclude(vs => vs.Service)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == id);

            return vet == null ? null : MapToDto(vet);
        }

        public async Task<List<ServiceSummaryDto>> GetActiveServicesAsync()
        {
            return await _context.Services
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new ServiceSummaryDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    DurationMinutes = s.Duration,
                    Price = s.Price,
                    IsActive = s.IsActive
                })
                .ToListAsync();
        }

        public async Task<List<PetDto>> GetPetsForUserAsync(string userId, bool isStaff)
        {
            var query = _context.Pets
                .AsNoTracking()
                .Include(p => p.Owner)
                .AsQueryable();

            if (!isStaff)
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            return await query
                .OrderBy(p => p.Name)
                .Select(p => new PetDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Species = p.Species,
                    Breed = p.Breed,
                    BirthDate = p.BirthDate,
                    Weight = p.Weight,
                    PhotoPath = p.PhotoPath,
                    OwnerName = p.Owner != null ? p.Owner.FullName : string.Empty
                })
                .ToListAsync();
        }

        private static VeterinarianDto MapToDto(Veterinarian v) => new()
        {
            Id = v.Id,
            FullName = v.FullName,
            Specialty = v.Specialty,
            Phone = v.Phone,
            Email = v.Email,
            IsActive = v.IsActive,
            ClinicName = v.Clinic?.Name,
            Services = v.VeterinarianServices
                .Where(vs => vs.Service != null)
                .Select(vs => new ServiceSummaryDto
                {
                    Id = vs.Service.Id,
                    Name = vs.Service.Name,
                    Description = vs.Service.Description,
                    DurationMinutes = vs.Service.Duration,
                    Price = vs.Service.Price,
                    IsActive = vs.Service.IsActive
                })
                .OrderBy(s => s.Name)
                .ToList(),
            Availabilities = v.Availabilities
                .Where(a => a.IsActive)
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new AvailabilityDto
                {
                    Id = a.Id,
                    DayOfWeek = a.DayOfWeek,
                    DayName = a.DayOfWeek.ToTurkishDayName(),
                    StartTime = a.StartTime.ToString(@"hh\:mm"),
                    EndTime = a.EndTime.ToString(@"hh\:mm"),
                    IsActive = a.IsActive
                })
                .ToList()
        };
    }
}

