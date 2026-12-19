using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IReportProcedureService
    {
        Task<List<ReportCatalogItemDto>> GetCatalogAsync(string userId);

        Task<ReportResultDto> RunAsync(string userId, string reportKey, ReportQuery query);

        Task<byte[]> ExportExcelAsync(string userId, string reportKey, ReportQuery query);
    }
}
