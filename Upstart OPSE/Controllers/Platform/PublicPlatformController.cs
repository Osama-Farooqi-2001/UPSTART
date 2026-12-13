using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Services.Platform;

namespace Upstart.Controllers.Platform
{
    [ApiController]
    [Route("api/public")]
    [AllowAnonymous]
    public class PublicPlatformController : ControllerBase
    {
        private readonly ISearchService _searchService;
        private readonly AppDbContext _context;

        public PublicPlatformController(ISearchService searchService, AppDbContext context)
        {
            _searchService = searchService;
            _context = context;
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var totalUsers = await _context.Users.CountAsync(u => u.IsActive);

            var entrepreneurs = await (
                from p in _context.SetupPlatformMaster
                where p.RoleName == AppRoles.Entrepreneur
                join u in _context.Users on p.UserId equals u.Id
                where u.IsActive
                select p.UserId).CountAsync();

            var mentors = await (
                from p in _context.SetupPlatformMaster
                where p.RoleName == AppRoles.Mentor
                join u in _context.Users on p.UserId equals u.Id
                where u.IsActive
                select p.UserId).CountAsync();

            var vendors = await (
                from p in _context.SetupPlatformMaster
                where p.RoleName == AppRoles.Vendor
                join u in _context.Users on p.UserId equals u.Id
                where u.IsActive
                select p.UserId).CountAsync();

            var verified = await _context.Users.CountAsync(u => u.IsVerified);

            return Ok(new
            {
                totalUsers,
                entrepreneurs,
                mentors,
                vendors,
                verifiedProviders = verified,
                heroEntrepreneurs = Math.Max(entrepreneurs, 4)
            });
        }

        [HttpGet("providers")]
        public async Task<IActionResult> BrowseProviders([FromQuery] string? role,[FromQuery] string? category,[FromQuery] string? domain)
        {
            var results = await _searchService.SearchProvidersAsync(string.Empty, role, category, domain, viewerUserId: null);
          
            return Ok(new
            {
                count = results.Count,
                filters = new { role, category, domain },
                results
            });
        }
    }
}
