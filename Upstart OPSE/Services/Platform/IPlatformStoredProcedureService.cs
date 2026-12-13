using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IPlatformStoredProcedureService
    {
        Task<UserReportDto?> GetUserReportAsync(DateTime? fromDate, DateTime? toDate);

        Task<List<BookingReportRowDto>> GetBookingReportAsync(DateTime? fromDate, DateTime? toDate);
    }
}
