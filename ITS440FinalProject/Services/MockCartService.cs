
using ITS440FinalProject.Models;

namespace ITS440FinalProject.Services
{
    public class MockCartService : ICartService
    {
        private readonly IProductService productService;
        private readonly List<CartItem> cartItems = new();

        public MockCartService(IProductService productService)
        {
            this.productService = productService;
        }

        public Task<List<CartItem>> GetCartItemsAsync()
        {
            return Task.FromResult(cartItems.ToList());
        }

        public async Task AddToCartAsync(int productId)
        {
            Product? product =
                await productService.GetProductByIdAsync(productId);

            if (product == null)
                throw new InvalidOperationException("Product not found.");

            if (product.Stock <= 0)
                throw new InvalidOperationException("This product is out of stock.");

            CartItem? existingItem = cartItems.FirstOrDefault(
                item => item.Product.ID == productId);

            if (existingItem != null)
            {
                if (existingItem.Quantity >= product.Stock)
                    throw new InvalidOperationException(
                        "You cannot add more than the available stock.");

                existingItem.Quantity++;
            }
            else
            {
                cartItems.Add(new CartItem
                {
                    Product = product,
                    Quantity = 1
                });
            }
        }

        public Task UpdateQuantityAsync(int productId, int quantity)
        {
            CartItem? item = cartItems.FirstOrDefault(
                cartItem => cartItem.Product.ID == productId);

            if (item == null)
                throw new InvalidOperationException("Cart item not found.");

            if (quantity < 1 || quantity > item.Product.Stock)
                throw new InvalidOperationException(
                    "Please enter a quantity within the available stock.");

            item.Quantity = quantity;

            return Task.CompletedTask;
        }

        public Task RemoveItemAsync(int productId)
        {
            cartItems.RemoveAll(
                item => item.Product.ID == productId);

            return Task.CompletedTask;
        }

        public Task ClearCartAsync()
        {
            cartItems.Clear();

            return Task.CompletedTask;
        }
    }
}
