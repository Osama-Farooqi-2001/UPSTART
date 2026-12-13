using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Upstart.Controllers.Platform
{
    /// <summary>Bank lookup list for payout-details searchable dropdown.</summary>
    [ApiController]
    [Route("api/banks")]
    public class BanksController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BanksController(AppDbContext context) => _context = context;

        /// <summary>All bank names from BANK_MASTER, ordered A–Z.</summary>
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> List()
        {
            // Super-simple LINQ: load every bank name for the frontend dropdown.
            var items = await _context.Banks
                .AsNoTracking()
                .OrderBy(b => b.BankName)
                .Select(b => new { bankId = b.BankId, bankName = b.BankName })
                .ToListAsync();

            return Ok(new { count = items.Count, items });
        }
    }
}
