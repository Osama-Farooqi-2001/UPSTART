using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface ICartService
    {
        Task<CartDto> GetCartAsync(string userId);
        /// <summary>Sets the cart quantity, or adds to it when <paramref name="increment"/> is true.</summary>
        Task<CartDto> AddOrUpdateAsync(string userId, int productId, int quantity, bool increment = false);
        Task<CartDto> UpdateQuantityAsync(string userId, int productId, int quantity);
        Task<CartDto> RemoveAsync(string userId, int productId);
        Task ClearAsync(string userId);
        Task<CartCheckoutResultDto> CheckoutDraftAsync(string userId, string? shippingAddress);
    }
}
