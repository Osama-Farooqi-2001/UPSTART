using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IInquiryService
    {
        Task<InquiryDetailDto> CreateAsync(string? fromUserId, CreateInquiryRequest request);

        Task<InquiryDetailDto> CreateQuoteAsync(string fromUserId, CreateQuoteInquiryRequest request);

        Task<List<InquiryListItemDto>> GetMineAsync(string userId);

        Task<List<InquiryListItemDto>> GetInboxAsync(string userId, bool isAdmin);

        Task<List<InquiryListItemDto>> GetThreadsAsync(string userId, bool isAdmin);

        Task<int> GetUnreadCountAsync(string userId, bool isAdmin);

        Task MarkReadAsync(string userId, int inquiryId, bool isAdmin);

        Task<InquiryDetailDto> GetDetailAsync(string userId, int inquiryId, bool isAdmin);

        Task<InquiryDetailDto> ReplyAsync(string userId, int inquiryId, ReplyInquiryRequest request, bool isAdmin);
    }
}
