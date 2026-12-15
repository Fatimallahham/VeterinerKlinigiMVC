using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiMVC.Authentication;
using VeterinerKlinigiMVC.Models;
using VeterinerKlinigiMVC.Models.Dtos;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers.Api
{
    [ApiController]
    [Route("api/appointments")]
    [Authorize(Policy = ApiKeyAuthenticationDefaults.CombinedPolicy)]
    public class AppointmentsApiController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsApiController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsVeterinarian => User.IsInRole("Veteriner");

        // GET: api/appointments?status=Pending
        [HttpGet]
        [ProducesResponseType(typeof(List<AppointmentDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<AppointmentDto>>> GetAll([FromQuery] AppointmentStatus? status = null)
        {
            var list = await _appointmentService.GetAppointmentsForUserAsync(
                CurrentUserId, IsAdmin, IsVeterinarian, status);

            return Ok(list);
        }

        // GET: api/appointments/5
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AppointmentDto>> GetById(int id)
        {
            var result = await _appointmentService.GetAppointmentByIdAsync(id, CurrentUserId, IsAdmin, IsVeterinarian);
            if (!result.Success)
            {
                return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
            }

            return Ok(result.Data);
        }

        // POST: api/appointments
        [HttpPost]
        [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentRequestDto request)
        {
            if (request == null)
            {
                return BadRequest(new { message = "Geçersiz istek gövdesi." });
            }

            var result = await _appointmentService.CreateAppointmentAsync(request, CurrentUserId, IsAdmin);
            if (!result.Success)
            {
                return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
            }

            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }
    }
}

