using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiMVC.Authentication;
using VeterinerKlinigiMVC.Models.Dtos;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Controllers.Api
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(Policy = ApiKeyAuthenticationDefaults.CombinedPolicy, Roles = "Admin")]
    public class ReportsApiController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public ReportsApiController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        // GET: api/reports/revenue?startDate=2026-01-01&endDate=2026-12-31
        [HttpGet("revenue")]
        [ProducesResponseType(typeof(RevenueReportSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<RevenueReportSummaryDto>> GetRevenueReport(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            if (startDate.HasValue && endDate.HasValue && endDate.Value.Date < startDate.Value.Date)
            {
                return BadRequest(new { message = "Bitiş tarihi başlangıç tarihinden önce olamaz." });
            }

            var report = await _appointmentService.GetRevenueReportAsync(startDate, endDate);
            return Ok(report);
        }
    }
}

