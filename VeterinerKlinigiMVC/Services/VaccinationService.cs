using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.Dtos;

namespace VeterinerKlinigiMVC.Services
{
    public interface IVaccinationService
    {
        Task<List<VaccinationDto>> GetVaccinationsForUserAsync(string userId, bool isStaff, int? petId = null);
        Task<ServiceResult<PetVaccinationScheduleDto>> GetScheduleByPetIdAsync(int petId, string userId, bool isStaff);
        Task<ServiceResult<List<PetVaccinationScheduleDto>>> GetScheduleByPetNameAsync(string petName, string userId, bool isStaff);
    }

    public class VaccinationService : IVaccinationService
    {
        private readonly ApplicationDbContext _context;

        public VaccinationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<VaccinationDto>> GetVaccinationsForUserAsync(string userId, bool isStaff, int? petId = null)
        {
            var query = _context.Vaccinations
                .AsNoTracking()
                .Include(v => v.Pet)
                .Include(v => v.Veterinarian)
                .AsQueryable();

            if (!isStaff)
            {
                query = query.Where(v => v.Pet.OwnerId == userId);
            }

            if (petId.HasValue)
            {
                query = query.Where(v => v.PetId == petId.Value);
            }

            var records = await query
                .OrderByDescending(v => v.DateAdministered)
                .ToListAsync();

            return records.Select(MapToDto).ToList();
        }

        public async Task<ServiceResult<PetVaccinationScheduleDto>> GetScheduleByPetIdAsync(
            int petId,
            string userId,
            bool isStaff)
        {
            var pet = await _context.Pets
                .AsNoTracking()
                .Include(p => p.Vaccinations)
                    .ThenInclude(v => v.Veterinarian)
                .FirstOrDefaultAsync(p => p.Id == petId);

            if (pet == null)
            {
                return ServiceResult<PetVaccinationScheduleDto>.Fail("Evcil hayvan bulunamadı.", 404);
            }

            if (!isStaff && pet.OwnerId != userId)
            {
                return ServiceResult<PetVaccinationScheduleDto>.Fail("Bu evcil hayvanın aşı kayıtlarını görüntüleme yetkiniz yok.", 403);
            }

            return ServiceResult<PetVaccinationScheduleDto>.Ok(BuildSchedule(pet));
        }

        public async Task<ServiceResult<List<PetVaccinationScheduleDto>>> GetScheduleByPetNameAsync(
            string petName,
            string userId,
            bool isStaff)
        {
            if (string.IsNullOrWhiteSpace(petName))
            {
                return ServiceResult<List<PetVaccinationScheduleDto>>.Fail("Evcil hayvan adı boş olamaz.", 400);
            }

            var normalized = petName.Trim().ToLower();

            var query = _context.Pets
                .AsNoTracking()
                .Include(p => p.Vaccinations)
                    .ThenInclude(v => v.Veterinarian)
                .Where(p => p.Name.ToLower().Contains(normalized));

            if (!isStaff)
            {
                query = query.Where(p => p.OwnerId == userId);
            }

            var pets = await query
                .OrderBy(p => p.Name)
                .ToListAsync();

            if (!pets.Any())
            {
                return ServiceResult<List<PetVaccinationScheduleDto>>.Fail(
                    $"'{petName}' adına sahip kayıtlı evcil hayvanınız bulunamadı.", 404);
            }

            var schedules = pets.Select(BuildSchedule).ToList();
            return ServiceResult<List<PetVaccinationScheduleDto>>.Ok(schedules);
        }

        private static PetVaccinationScheduleDto BuildSchedule(Pet pet)
        {
            var today = DateTime.Today;
            var allDtos = pet.Vaccinations
                .Select(v =>
                {
                    v.Pet = pet;
                    return MapToDto(v);
                })
                .ToList();

            return new PetVaccinationScheduleDto
            {
                PetId = pet.Id,
                PetName = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                PastVaccinations = allDtos
                    .OrderByDescending(v => v.DateAdministered)
                    .ToList(),
                UpcomingVaccinations = allDtos
                    .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today)
                    .OrderBy(v => v.NextDueDate)
                    .ToList()
            };
        }

        private static VaccinationDto MapToDto(Vaccination v)
        {
            var today = DateTime.Today;
            var isUpcoming = v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today;
            var isOverdue = v.NextDueDate.HasValue && v.NextDueDate.Value.Date < today;

            return new VaccinationDto
            {
                Id = v.Id,
                PetId = v.PetId,
                PetName = v.Pet?.Name ?? string.Empty,
                VaccineName = v.VaccineName,
                DateAdministered = v.DateAdministered,
                NextDueDate = v.NextDueDate,
                VeterinarianName = v.Veterinarian?.FullName,
                Notes = v.Notes,
                IsUpcoming = isUpcoming,
                IsOverdue = isOverdue
            };
        }
    }
}

