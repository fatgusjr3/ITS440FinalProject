
using ITS440FinalProject.Models;

namespace ITS440FinalProject.Services
{
    public interface ICartService
    {
        Task<List<CartItem>> GetCartItemsAsync();
        Task AddToCartAsync(int productId);
        Task UpdateQuantityAsync(int productId, int quantity);
        Task RemoveItemAsync(int productId);
        Task ClearCartAsync();
    }
}
