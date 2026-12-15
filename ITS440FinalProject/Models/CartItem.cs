
using ITS440FinalProject.Models;

namespace ITS440FinalProject.Models
{
    public class CartItem
    {
        public Product Product { get; set; } = new Product();
        public int Quantity { get; set; }

        public decimal Subtotal => Product.Price * Quantity;
    }
}
