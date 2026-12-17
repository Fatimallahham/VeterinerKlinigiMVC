using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiMVC.Authentication;
using VeterinerKlinigiMVC.Models.Dtos;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers.Api
{
    [ApiController]
    [Route("api/vaccinations")]
    [Authorize(Policy = ApiKeyAuthenticationDefaults.CombinedPolicy)]
    public class VaccinationsApiController : ControllerBase
    {
        private readonly IVaccinationService _vaccinationService;

        public VaccinationsApiController(IVaccinationService vaccinationService)
        {
            _vaccinationService = vaccinationService;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsVeterinarian => User.IsInRole("Veteriner");

        // GET: api/vaccinations/pet/5
        [HttpGet("pet/{petId:int}")]
        [ProducesResponseType(typeof(PetVaccinationScheduleDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PetVaccinationScheduleDto>> GetByPetId(int petId)
        {
            var result = await _vaccinationService.GetScheduleByPetIdAsync(petId, CurrentUserId, IsAdmin, IsVeterinarian);
            if (!result.Success)
            {
                return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
            }

            return Ok(result.Data);
        }

        // GET: api/vaccinations/by-name?petName=Pamuk
        [HttpGet("by-name")]
        [ProducesResponseType(typeof(List<PetVaccinationScheduleDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<PetVaccinationScheduleDto>>> GetByPetName([FromQuery] string petName)
        {
            var result = await _vaccinationService.GetScheduleByPetNameAsync(petName, CurrentUserId, IsAdmin, IsVeterinarian);
            if (!result.Success)
            {
                return StatusCode(result.StatusCode, new { message = result.ErrorMessage });
            }

            return Ok(result.Data);
        }
    }
}

