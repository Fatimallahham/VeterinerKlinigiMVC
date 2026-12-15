namespace VeterinerKlinigiMVC.Models.Dtos
{
    public class ServiceResult<T>
    {
        public bool Success { get; set; }
        public T? Data { get; set; }
        public string? ErrorMessage { get; set; }
        public int StatusCode { get; set; } = 200;

        public static ServiceResult<T> Ok(T data, int statusCode = 200) => new()
        {
            Success = true,
            Data = data,
            StatusCode = statusCode
        };

        public static ServiceResult<T> Fail(string errorMessage, int statusCode = 400) => new()
        {
            Success = false,
            ErrorMessage = errorMessage,
            StatusCode = statusCode
        };
    }

    public class ServiceSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
    }

    public class AvailabilityDto
    {
        public int Id { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public string DayName { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class VeterinarianDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        public string? ClinicName { get; set; }
        public List<ServiceSummaryDto> Services { get; set; } = new();
        public List<AvailabilityDto> Availabilities { get; set; } = new();
    }

    public class AvailableVeterinarianSlotsDto
    {
        public int VeterinarianId { get; set; }
        public string VeterinarianName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public string Date { get; set; } = string.Empty;
        public List<string> AvailableSlots { get; set; } = new();
    }

    public class PetDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Species { get; set; } = string.Empty;
        public string Breed { get; set; } = string.Empty;
        public DateTime BirthDate { get; set; }
        public decimal Weight { get; set; }
        public string? PhotoPath { get; set; }
        public string OwnerName { get; set; } = string.Empty;
    }

    public class VaccinationDto
    {
        public int Id { get; set; }
        public int PetId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string VaccineName { get; set; } = string.Empty;
        public DateTime DateAdministered { get; set; }
        public DateTime? NextDueDate { get; set; }
        public string? VeterinarianName { get; set; }
        public string? Notes { get; set; }
        public bool IsUpcoming { get; set; }
        public bool IsOverdue { get; set; }
    }

    public class PetVaccinationScheduleDto
    {
        public int PetId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string Species { get; set; } = string.Empty;
        public string Breed { get; set; } = string.Empty;
        public List<VaccinationDto> PastVaccinations { get; set; } = new();
        public List<VaccinationDto> UpcomingVaccinations { get; set; } = new();
    }

    public class AppointmentDto
    {
        public int Id { get; set; }
        public int PetId { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string OwnerId { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int VeterinarianId { get; set; }
        public string VeterinarianName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public DateTime EndDate { get; set; }
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public AppointmentStatus Status { get; set; }
        public string StatusDisplay { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? ExaminationNote { get; set; }
    }

    public class CreateAppointmentRequestDto
    {
        public int PetId { get; set; }
        public int ServiceId { get; set; }
        public int VeterinarianId { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string? Notes { get; set; }
    }

    public class ServiceRevenueReportDto
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int ApprovedAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RevenueReportSummaryDto
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int GrandTotalAppointments { get; set; }
        public decimal GrandTotalRevenue { get; set; }
        public List<ServiceRevenueReportDto> ByService { get; set; } = new();
    }
}

