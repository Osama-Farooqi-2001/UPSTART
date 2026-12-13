using Microsoft.EntityFrameworkCore;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Reporting numbers are produced with LINQ against AppDbContext instead of the legacy
    /// stored procedures, so reports work on any database that has the EF schema.
    /// </summary>
    public class PlatformStoredProcedureService : IPlatformStoredProcedureService
    {
        private readonly AppDbContext _context;

        public PlatformStoredProcedureService(AppDbContext context) => _context = context;

        public async Task<UserReportDto?> GetUserReportAsync(DateTime? fromDate, DateTime? toDate)
        {
            var from = fromDate?.Date;
            var to = toDate?.Date.AddDays(1);

            var total = await _context.Users.CountAsync();
            var active = await _context.Users.CountAsync(u => u.IsActive);

            var newUsers = _context.Users.AsNoTracking();
            if (from.HasValue)
            {
                newUsers = newUsers.Where(u => u.CreatedDate >= from.Value);
            }
            if (to.HasValue)
            {
                newUsers = newUsers.Where(u => u.CreatedDate < to.Value);
            }

            return new UserReportDto
            {
                TotalUsers = total,
                ActiveUsers = active,
                InactiveUsers = total - active,
                NewUsers = await newUsers.CountAsync()
            };
        }

        public async Task<List<BookingReportRowDto>> GetBookingReportAsync(DateTime? fromDate, DateTime? toDate)
        {
            var from = fromDate?.Date;
            var to = toDate?.Date.AddDays(1);

            var bookings = _context.MentorBookings.AsNoTracking();
            if (from.HasValue)
            {
                bookings = bookings.Where(b => b.CreatedAt >= from.Value);
            }
            if (to.HasValue)
            {
                bookings = bookings.Where(b => b.CreatedAt < to.Value);
            }

            return await bookings
                .GroupBy(b => b.Status)
                .Select(g => new BookingReportRowDto
                {
                    Status = g.Key,
                    TotalBookings = g.Count()
                }).OrderByDescending(r => r.TotalBookings).ToListAsync();
        }
    }
}
