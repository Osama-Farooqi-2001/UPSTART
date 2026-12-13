using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Upstart.Controllers
{
    [ApiController]
    [Route("api")]
    [AllowAnonymous]
    public class HealthController : ControllerBase
    {
        [HttpGet("test")]
        public IActionResult Test() =>
            Ok(new
            {
                success = true,
                message = "Upstart API is running.",
                timestamp = DateTime.UtcNow
            });

        [HttpGet("health")]
        public IActionResult Health() => Test();
    }
}
