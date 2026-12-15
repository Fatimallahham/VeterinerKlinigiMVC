using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Data;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.Dtos;

namespace VeterinerKlinigiMVC.Services
{
    public interface IAppointmentService
    {
        Task<ServiceResult<List<AvailableVeterinarianSlotsDto>>> GetAvailableSlotsAsync(int serviceId, DateTime date);
        Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequestDto request, string currentUserId, bool isAdmin);
        Task<ServiceResult<AppointmentDto>> UpdateAppointmentAsync(int appointmentId, CreateAppointmentRequestDto request, string currentUserId, bool isAdmin);
        Task<List<AppointmentDto>> GetAppointmentsForUserAsync(string currentUserId, bool isAdmin, bool isVeterinarian, AppointmentStatus? statusFilter = null);
        Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(int appointmentId, string currentUserId, bool isAdmin, bool isVeterinarian);
        Task<ServiceResult<AppointmentDto>> ApproveAppointmentAsync(int appointmentId, string currentUserId, bool isAdmin);
        Task<ServiceResult<AppointmentDto>> RejectAppointmentAsync(int appointmentId, string currentUserId, bool isAdmin, string? reason = null);
        Task<ServiceResult<AppointmentDto>> CompleteAppointmentWithNoteAsync(int appointmentId, string examinationNote, string currentUserId, bool isAdmin);
        Task<ServiceResult<AppointmentDto>> CancelAppointmentAsync(int appointmentId, string currentUserId, bool isAdmin);
        Task<ServiceResult<bool>> DeleteAppointmentAsync(int appointmentId, string currentUserId, bool isAdmin);
        Task<RevenueReportSummaryDto> GetRevenueReportAsync(DateTime? startDate = null, DateTime? endDate = null);
    }

    public class AppointmentService : IAppointmentService
    {
        private readonly ApplicationDbContext _context;

        public AppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<AvailableVeterinarianSlotsDto>>> GetAvailableSlotsAsync(int serviceId, DateTime date)
        {
            var service = await _context.Services
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

            if (service == null)
            {
                return ServiceResult<List<AvailableVeterinarianSlotsDto>>.Fail(
                    "Seçilen hizmet bulunamadı veya aktif değil.", 404);
            }

            if (date.Date < DateTime.Today)
            {
                return ServiceResult<List<AvailableVeterinarianSlotsDto>>.Fail(
                    "Geçmiş bir tarih için uygun saat sorgulanamaz.", 400);
            }

            var targetDay = date.DayOfWeek;
            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);

            var veterinarians = await _context.Veterinarians
                .AsNoTracking()
                .Include(v => v.Clinic)
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
                .OrderBy(v => v.FullName)
                .ToListAsync();

            var vetIds = veterinarians.Select(v => v.Id).ToList();

            var existingAppointments = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    vetIds.Contains(a.VeterinarianId) &&
                    a.AppointmentDate >= dayStart &&
                    a.AppointmentDate < dayEnd &&
                    a.Status != AppointmentStatus.Rejected &&
                    a.Status != AppointmentStatus.Cancelled)
                .ToListAsync();

            var stepMinutes = service.Duration < 30 ? 15 : 30;
            var now = DateTime.Now;
            var results = new List<AvailableVeterinarianSlotsDto>();

            foreach (var vet in veterinarians)
            {
                var dayWindows = vet.Availabilities
                    .Where(a => a.IsActive && a.DayOfWeek == targetDay)
                    .OrderBy(a => a.StartTime)
                    .ToList();

                if (!dayWindows.Any())
                {
                    continue;
                }

                var vetAppointments = existingAppointments
                    .Where(a => a.VeterinarianId == vet.Id)
                    .ToList();

                var slots = new List<string>();

                foreach (var window in dayWindows)
                {
                    var effectiveStart = window.StartTime;
                    var effectiveEnd = window.EndTime;

                    if (vet.Clinic != null && vet.Clinic.IsActive)
                    {
                        if (vet.Clinic.OpeningTime > effectiveStart)
                            effectiveStart = vet.Clinic.OpeningTime;
                        if (vet.Clinic.ClosingTime < effectiveEnd)
                            effectiveEnd = vet.Clinic.ClosingTime;
                    }

                    var cursor = effectiveStart;
                    var serviceSpan = TimeSpan.FromMinutes(service.Duration);

                    while (cursor + serviceSpan <= effectiveEnd)
                    {
                        var slotStart = dayStart.Add(cursor);
                        var slotEnd = slotStart.AddMinutes(service.Duration);

                        if (slotStart > now)
                        {
                            var hasConflict = vetAppointments.Any(existing =>
                                existing.AppointmentDate < slotEnd &&
                                slotStart < existing.AppointmentDate.AddMinutes(existing.DurationMinutes));

                            if (!hasConflict)
                            {
                                var formatted = cursor.ToString(@"hh\:mm");
                                if (!slots.Contains(formatted))
                                {
                                    slots.Add(formatted);
                                }
                            }
                        }

                        cursor = cursor.Add(TimeSpan.FromMinutes(stepMinutes));
                    }
                }

                if (slots.Any())
                {
                    results.Add(new AvailableVeterinarianSlotsDto
                    {
                        VeterinarianId = vet.Id,
                        VeterinarianName = vet.FullName,
                        Specialty = vet.Specialty,
                        ServiceId = service.Id,
                        ServiceName = service.Name,
                        DurationMinutes = service.Duration,
                        Price = service.Price,
                        Date = date.ToString("yyyy-MM-dd"),
                        AvailableSlots = slots
                    });
                }
            }

            return ServiceResult<List<AvailableVeterinarianSlotsDto>>.Ok(results);
        }

        public async Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(
            CreateAppointmentRequestDto request,
            string currentUserId,
            bool isAdmin)
        {
            var validation = await ValidateBookingRulesAsync(request, currentUserId, isAdmin, excludeAppointmentId: null);
            if (!validation.Success)
            {
                return ServiceResult<AppointmentDto>.Fail(validation.ErrorMessage!, validation.StatusCode);
            }

            var service = validation.Data!.Value.Service;

            var appointment = new Appointment
            {
                PetId = request.PetId,
                ServiceId = request.ServiceId,
                VeterinarianId = request.VeterinarianId,
                AppointmentDate = request.AppointmentDate,
                DurationMinutes = service.Duration,
                Price = service.Price,
                Status = AppointmentStatus.Pending,
                Notes = request.Notes?.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            var created = await LoadAppointmentDtoAsync(appointment.Id);
            return ServiceResult<AppointmentDto>.Ok(created!, 201);
        }

        public async Task<ServiceResult<AppointmentDto>> UpdateAppointmentAsync(
            int appointmentId,
            CreateAppointmentRequestDto request,
            string currentUserId,
            bool isAdmin)
        {
            var existing = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (existing == null)
            {
                return ServiceResult<AppointmentDto>.Fail("Randevu bulunamadı.", 404);
            }

            if (!isAdmin && existing.Pet.OwnerId != currentUserId)
            {
                return ServiceResult<AppointmentDto>.Fail("Bu randevuyu düzenleme yetkiniz yok.", 403);
            }

            if (!isAdmin && existing.Status != AppointmentStatus.Pending)
            {
                return ServiceResult<AppointmentDto>.Fail("Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.", 400);
            }

            var validation = await ValidateBookingRulesAsync(request, currentUserId, isAdmin, excludeAppointmentId: appointmentId);
            if (!validation.Success)
            {
                return ServiceResult<AppointmentDto>.Fail(validation.ErrorMessage!, validation.StatusCode);
            }

            var service = validation.Data!.Value.Service;

            existing.PetId = request.PetId;
            existing.ServiceId = request.ServiceId;
            existing.VeterinarianId = request.VeterinarianId;
            existing.AppointmentDate = request.AppointmentDate;
            existing.DurationMinutes = service.Duration;
            existing.Price = service.Price;
            existing.Notes = request.Notes?.Trim();

            await _context.SaveChangesAsync();

            var updated = await LoadAppointmentDtoAsync(existing.Id);
            return ServiceResult<AppointmentDto>.Ok(updated!);
        }

        public async Task<List<AppointmentDto>> GetAppointmentsForUserAsync(
            string currentUserId,
            bool isAdmin,
            bool isVeterinarian,
            AppointmentStatus? statusFilter = null)
        {
            var query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .AsQueryable();

            if (!isAdmin)
            {
                if (isVeterinarian)
                {
                    query = query.Where(a =>
                        a.Veterinarian.UserId == currentUserId ||
                        a.Pet.OwnerId == currentUserId);
                }
                else
                {
                    query = query.Where(a => a.Pet.OwnerId == currentUserId);
                }
            }

            if (statusFilter.HasValue)
            {
                query = query.Where(a => a.Status == statusFilter.Value);
            }

            var appointments = await query
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return appointments.Select(MapToDto).ToList();
        }

        public async Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(
            int appointmentId,
            string currentUserId,
            bool isAdmin,
            bool isVeterinarian)
        {
            var appointment = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
            {
                return ServiceResult<AppointmentDto>.Fail("Randevu bulunamadı.", 404);
            }

            var isOwner = appointment.Pet.OwnerId == currentUserId;
            var isAssignedVet = isVeterinarian && appointment.Veterinarian.UserId == currentUserId;

            if (!isAdmin && !isOwner && !isAssignedVet)
            {
                return ServiceResult<AppointmentDto>.Fail("Bu randevuyu görüntüleme yetkiniz yok.", 403);
            }

            return ServiceResult<AppointmentDto>.Ok(MapToDto(appointment));
        }

        public async Task<ServiceResult<AppointmentDto>> ApproveAppointmentAsync(
            int appointmentId,
            string currentUserId,
            bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return ServiceResult<AppointmentDto>.Fail("Randevu bulunamadı.", 404);

            if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
                return ServiceResult<AppointmentDto>.Fail("Bu randevuyu onaylama yetkiniz yok.", 403);

            if (appointment.Status != AppointmentStatus.Pending)
                return ServiceResult<AppointmentDto>.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.", 400);

            appointment.Status = AppointmentStatus.Approved;
            await _context.SaveChangesAsync();

            var dto = await LoadAppointmentDtoAsync(appointment.Id);
            return ServiceResult<AppointmentDto>.Ok(dto!);
        }

        public async Task<ServiceResult<AppointmentDto>> RejectAppointmentAsync(
            int appointmentId,
            string currentUserId,
            bool isAdmin,
            string? reason = null)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return ServiceResult<AppointmentDto>.Fail("Randevu bulunamadı.", 404);

            if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
                return ServiceResult<AppointmentDto>.Fail("Bu randevuyu reddetme yetkiniz yok.", 403);

            if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Approved)
                return ServiceResult<AppointmentDto>.Fail("Bu durumdaki bir randevu reddedilemez.", 400);

            appointment.Status = AppointmentStatus.Rejected;
            if (!string.IsNullOrWhiteSpace(reason))
            {
                appointment.Notes = string.IsNullOrWhiteSpace(appointment.Notes)
                    ? $"Red nedeni: {reason.Trim()}"
                    : $"{appointment.Notes} | Red nedeni: {reason.Trim()}";
            }

            await _context.SaveChangesAsync();

            var dto = await LoadAppointmentDtoAsync(appointment.Id);
            return ServiceResult<AppointmentDto>.Ok(dto!);
        }

        public async Task<ServiceResult<AppointmentDto>> CompleteAppointmentWithNoteAsync(
            int appointmentId,
            string examinationNote,
            string currentUserId,
            bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return ServiceResult<AppointmentDto>.Fail("Randevu bulunamadı.", 404);

            if (!isAdmin && appointment.Veterinarian.UserId != currentUserId)
                return ServiceResult<AppointmentDto>.Fail("Bu randevu için muayene notu girme yetkiniz yok.", 403);

            if (appointment.Status == AppointmentStatus.Rejected || appointment.Status == AppointmentStatus.Cancelled)
                return ServiceResult<AppointmentDto>.Fail("Reddedilmiş veya iptal edilmiş randevu tamamlanamaz.", 400);

            if (string.IsNullOrWhiteSpace(examinationNote))
                return ServiceResult<AppointmentDto>.Fail("Muayene notu boş bırakılamaz.", 400);

            appointment.ExaminationNote = examinationNote.Trim();
            appointment.Status = AppointmentStatus.Completed;
            await _context.SaveChangesAsync();

            var dto = await LoadAppointmentDtoAsync(appointment.Id);
            return ServiceResult<AppointmentDto>.Ok(dto!);
        }

        public async Task<ServiceResult<AppointmentDto>> CancelAppointmentAsync(
            int appointmentId,
            string currentUserId,
            bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return ServiceResult<AppointmentDto>.Fail("Randevu bulunamadı.", 404);

            if (!isAdmin && appointment.Pet.OwnerId != currentUserId)
                return ServiceResult<AppointmentDto>.Fail("Bu randevuyu iptal etme yetkiniz yok.", 403);

            if (appointment.Status == AppointmentStatus.Completed)
                return ServiceResult<AppointmentDto>.Fail("Tamamlanmış bir randevu iptal edilemez.", 400);

            appointment.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();

            var dto = await LoadAppointmentDtoAsync(appointment.Id);
            return ServiceResult<AppointmentDto>.Ok(dto!);
        }

        public async Task<ServiceResult<bool>> DeleteAppointmentAsync(
            int appointmentId,
            string currentUserId,
            bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return ServiceResult<bool>.Fail("Randevu bulunamadı.", 404);

            if (!isAdmin && appointment.Pet.OwnerId != currentUserId)
                return ServiceResult<bool>.Fail("Bu randevuyu silme yetkiniz yok.", 403);

            if (!isAdmin && appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Cancelled)
                return ServiceResult<bool>.Fail("Yalnızca bekleyen veya iptal edilmiş randevular silinebilir.", 400);

            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true);
        }

        public async Task<RevenueReportSummaryDto> GetRevenueReportAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Where(a => a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled);

            if (startDate.HasValue)
            {
                query = query.Where(a => a.AppointmentDate >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                var inclusiveEnd = endDate.Value.Date.AddDays(1);
                query = query.Where(a => a.AppointmentDate < inclusiveEnd);
            }

            var byService = await query
                .GroupBy(a => new { a.ServiceId, ServiceName = a.Service.Name })
                .Select(g => new ServiceRevenueReportDto
                {
                    ServiceId = g.Key.ServiceId,
                    ServiceName = g.Key.ServiceName,
                    TotalAppointments = g.Count(),
                    CompletedAppointments = g.Count(x => x.Status == AppointmentStatus.Completed),
                    ApprovedAppointments = g.Count(x => x.Status == AppointmentStatus.Approved),
                    PendingAppointments = g.Count(x => x.Status == AppointmentStatus.Pending),
                    TotalRevenue = g
                        .Where(x => x.Status == AppointmentStatus.Approved || x.Status == AppointmentStatus.Completed)
                        .Sum(x => x.Price)
                })
                .OrderByDescending(r => r.TotalRevenue)
                .ThenByDescending(r => r.TotalAppointments)
                .ToListAsync();

            return new RevenueReportSummaryDto
            {
                StartDate = startDate,
                EndDate = endDate,
                GrandTotalAppointments = byService.Sum(x => x.TotalAppointments),
                GrandTotalRevenue = byService.Sum(x => x.TotalRevenue),
                ByService = byService
            };
        }

        private async Task<ServiceResult<(Pet Pet, Service Service, Veterinarian Vet)?>> ValidateBookingRulesAsync(
            CreateAppointmentRequestDto request,
            string currentUserId,
            bool isAdmin,
            int? excludeAppointmentId)
        {
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == request.PetId);
            if (pet == null)
            {
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail("Seçilen evcil hayvan bulunamadı.", 404);
            }

            if (!isAdmin && pet.OwnerId != currentUserId)
            {
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    "Yalnızca kendi kayıtlı evcil hayvanınız için randevu oluşturabilirsiniz.", 403);
            }

            var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.IsActive);
            if (service == null)
            {
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    "Seçilen hizmet bulunamadı veya şu anda aktif değil.", 404);
            }

            var vet = await _context.Veterinarians
                .Include(v => v.Clinic)
                .Include(v => v.VeterinarianServices)
                .Include(v => v.Availabilities)
                .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId && v.IsActive);

            if (vet == null)
            {
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    "Seçilen veteriner hekim bulunamadı veya aktif değil.", 404);
            }

            if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == service.Id))
            {
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    $"Dr. {vet.FullName} seçilen '{service.Name}' hizmetini vermemektedir.", 400);
            }

            if (request.AppointmentDate <= DateTime.Now)
            {
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    "Randevu tarihi ve saati gelecekte bir zaman olmalıdır.", 400);
            }

            var startTime = request.AppointmentDate.TimeOfDay;
            var endDateTime = request.AppointmentDate.AddMinutes(service.Duration);
            var endTime = endDateTime.TimeOfDay;

            if (endDateTime.Date != request.AppointmentDate.Date)
            {
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    "Randevu süresi gün sonunu aşamaz.", 400);
            }

            // Klinik çalışma saatleri kontrolü
            if (vet.Clinic != null && vet.Clinic.IsActive)
            {
                if (startTime < vet.Clinic.OpeningTime || endTime > vet.Clinic.ClosingTime)
                {
                    return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                        $"Seçilen saat klinik çalışma saatleri ({vet.Clinic.OpeningTime:hh\\:mm} - {vet.Clinic.ClosingTime:hh\\:mm}) dışındadır.", 400);
                }
            }

            // Hekimin müsaitlik saatleri kontrolü
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.IsActive && a.DayOfWeek == request.AppointmentDate.DayOfWeek)
                .ToList();

            var fitsAvailability = dayAvailabilities.Any(a =>
                startTime >= a.StartTime && endTime <= a.EndTime);

            if (!fitsAvailability)
            {
                var dayName = request.AppointmentDate.DayOfWeek.ToTurkishDayName();
                var scheduleText = dayAvailabilities.Any()
                    ? string.Join(", ", dayAvailabilities.Select(a => $"{a.StartTime:hh\\:mm}-{a.EndTime:hh\\:mm}"))
                    : "çalışma saati tanımlı değil";

                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    $"Dr. {vet.FullName}, {dayName} günü seçilen {startTime:hh\\:mm}-{endTime:hh\\:mm} aralığında ({service.Duration} dk) müsait değildir. ({dayName} müsaitlik: {scheduleText}).", 409);
            }

            // Hekim randevu çakışma kontrolü (hizmet süresi dahil!)
            var dayStart = request.AppointmentDate.Date;
            var dayEnd = dayStart.AddDays(1);

            var vetDayAppointments = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.VeterinarianId == vet.Id &&
                    a.AppointmentDate >= dayStart &&
                    a.AppointmentDate < dayEnd &&
                    a.Status != AppointmentStatus.Rejected &&
                    a.Status != AppointmentStatus.Cancelled &&
                    (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value))
                .ToListAsync();

            var conflictingVetAppt = vetDayAppointments.FirstOrDefault(existing =>
                existing.AppointmentDate < endDateTime &&
                request.AppointmentDate < existing.AppointmentDate.AddMinutes(existing.DurationMinutes));

            if (conflictingVetAppt != null)
            {
                var conflictEnd = conflictingVetAppt.AppointmentDate.AddMinutes(conflictingVetAppt.DurationMinutes);
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    $"Randevu çakışması: Dr. {vet.FullName} için {conflictingVetAppt.AppointmentDate:HH:mm}-{conflictEnd:HH:mm} saatleri arasında başka bir randevu bulunmaktadır. Seçilen '{service.Name}' hizmeti {service.Duration} dakika sürdüğünden {request.AppointmentDate:HH:mm}-{endDateTime:HH:mm} aralığı çakışmaktadır.", 409);
            }

            // Evcil hayvanın kendi randevu çakışması kontrolü
            var petDayAppointments = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.PetId == pet.Id &&
                    a.AppointmentDate >= dayStart &&
                    a.AppointmentDate < dayEnd &&
                    a.Status != AppointmentStatus.Rejected &&
                    a.Status != AppointmentStatus.Cancelled &&
                    (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value))
                .ToListAsync();

            var conflictingPetAppt = petDayAppointments.FirstOrDefault(existing =>
                existing.AppointmentDate < endDateTime &&
                request.AppointmentDate < existing.AppointmentDate.AddMinutes(existing.DurationMinutes));

            if (conflictingPetAppt != null)
            {
                var conflictEnd = conflictingPetAppt.AppointmentDate.AddMinutes(conflictingPetAppt.DurationMinutes);
                return ServiceResult<(Pet, Service, Veterinarian)?>.Fail(
                    $"'{pet.Name}' adlı evcil hayvanın {conflictingPetAppt.AppointmentDate:HH:mm}-{conflictEnd:HH:mm} saatleri arasında başka bir randevusu bulunmaktadır.", 409);
            }

            return ServiceResult<(Pet, Service, Veterinarian)?>.Ok((pet, service, vet));
        }

        private async Task<AppointmentDto?> LoadAppointmentDtoAsync(int id)
        {
            var entity = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                    .ThenInclude(p => p.Owner)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == id);

            return entity == null ? null : MapToDto(entity);
        }

        private static AppointmentDto MapToDto(Appointment a) => new()
        {
            Id = a.Id,
            PetId = a.PetId,
            PetName = a.Pet?.Name ?? string.Empty,
            OwnerId = a.Pet?.OwnerId ?? string.Empty,
            OwnerName = a.Pet?.Owner?.FullName ?? string.Empty,
            ServiceId = a.ServiceId,
            ServiceName = a.Service?.Name ?? string.Empty,
            VeterinarianId = a.VeterinarianId,
            VeterinarianName = a.Veterinarian?.FullName ?? string.Empty,
            AppointmentDate = a.AppointmentDate,
            EndDate = a.AppointmentDate.AddMinutes(a.DurationMinutes),
            DurationMinutes = a.DurationMinutes,
            Price = a.Price,
            Status = a.Status,
            StatusDisplay = a.Status.ToTurkishLabel(),
            Notes = a.Notes,
            ExaminationNote = a.ExaminationNote
        };
    }
}

