using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiMVC.Models.Dtos;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers.Api
{
    [ApiController]
    [Route("api/veterinarians")]
    public class VeterinariansApiController : ControllerBase
    {
        private readonly IVeterinarianService _veterinarianService;
        private readonly IAppointmentService _appointmentService;

        public VeterinariansApiController(
            IVeterinarianService veterinarianService,
            IAppointmentService appointmentService)
        {
            _veterinarianService = veterinarianService;
            _appointmentService = appointmentService;
        }

        // GET: api/veterinarians?specialty=cerrahi&serviceId=1
        [HttpGet]
        [ProducesResponseType(typeof(List<VeterinarianDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<VeterinarianDto>>> GetAll(
            [FromQuery] string? specialty = null,
            [FromQuery] int? serviceId = null,
            [FromQuery] bool includeInactive = false)
        {
            var vets = await _veterinarianService.GetVeterinariansAsync(
                onlyActive: !includeInactive,
                specialty: specialty,
                serviceId: serviceId);

            return Ok(vets);
        }

        // GET: api/veterinarians/5
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(VeterinarianDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<VeterinarianDto>> GetById(int id)
        {
            var vet = await _veterinarianService.GetVeterinarianByIdAsync(id);
            if (vet == null)
            {
                return NotFound(new { message = "Veteriner hekim bulunamadı." });
            }

            return Ok(vet);
        }

        // GET: api/veterinarians/available?serviceId=1&date=2026-12-20
        [HttpGet("available")]
        [ProducesResponseType(typeof(List<AvailableVeterinarianSlotsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<AvailableVeterinarianSlotsDto>>> GetAvailable(
            [FromQuery] int serviceId,
            [FromQuery] DateTime? date)
        {
            if (serviceId <= 0 || !date.HasValue)
            {
                return BadRequest(new { message = "Geçerli bir serviceId ve date (yyyy-MM-dd) parametresi zorunludur." });
            }

            var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, date.Value);
            if (!result.Success)
            {
                return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
            }

            return Ok(result.Data);
        }
    }
}

