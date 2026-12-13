using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IInquiryService
    {
        Task<InquiryDetailDto> CreateAsync(string? fromUserId, CreateInquiryRequest request);

        Task<InquiryDetailDto> CreateQuoteAsync(string fromUserId, CreateQuoteInquiryRequest request);

        Task<List<InquiryListItemDto>> GetMineAsync(string userId);

        Task<List<InquiryListItemDto>> GetInboxAsync(string userId, bool isAdmin);

        Task<InquiryDetailDto> GetDetailAsync(string userId, int inquiryId, bool isAdmin);

        Task<InquiryDetailDto> ReplyAsync(string userId, int inquiryId, ReplyInquiryRequest request, bool isAdmin);
    }
}
