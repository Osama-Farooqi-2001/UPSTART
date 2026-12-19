using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportProcedureService _reports;

        public ReportsController(IReportProcedureService reports)
        {
            _reports = reports;
        }

        [HttpGet]
        public async Task<IActionResult> GetCatalog()
        {
            try
            {
                var items = await _reports.GetCatalogAsync(CurrentUserId());
                return Ok(new { items });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{key}")]
        public async Task<IActionResult> Run(string key, [FromQuery] ReportQuery query)
        {
            try
            {
                var result = await _reports.RunAsync(CurrentUserId(), key, query ?? new ReportQuery());
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{key}/export")]
        public async Task<IActionResult> Export(string key, [FromQuery] ReportQuery query)
        {
            try
            {
                var bytes = await _reports.ExportExcelAsync(CurrentUserId(), key, query ?? new ReportQuery());
                var fileName = $"{key}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx";
                return File(
                    bytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private string CurrentUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User ID not found in token.");
    }
}
