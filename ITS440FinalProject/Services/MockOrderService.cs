using ITS440FinalProject.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Services
{
    public class MockOrderService : IOrderService
    {
        private readonly IProductService productService;
        private readonly IUserService userService;
        private readonly ICartService cartService;

        private readonly List<Order> orders = new();
        private int nextOrderID = 1001;

        public MockOrderService(
            IProductService productService,
            IUserService userService,
            ICartService cartService)
        {
            this.productService = productService;
            this.userService = userService;
            this.cartService = cartService;
        }

        public async Task<Order> PlaceOrderAsync(
            Address deliveryAddress,
            string deliveryEstimate)
        {
            User? customer = await userService.GetCurrentUserAsync();

            if (customer == null || customer.Role != "Client")
                throw new InvalidOperationException(
                    "Please log in with a customer account.");

            List<CartItem> cartItems =
                await cartService.GetCartItemsAsync();

            if (cartItems.Count == 0)
                throw new InvalidOperationException(
                    "Your shopping cart is empty.");

            if (deliveryAddress == null || string.IsNullOrWhiteSpace(deliveryAddress.Street) ||
                string.IsNullOrWhiteSpace(deliveryAddress.City) ||
                string.IsNullOrWhiteSpace(deliveryAddress.State) ||
                string.IsNullOrWhiteSpace(deliveryAddress.PostalCode) ||
                string.IsNullOrWhiteSpace(deliveryEstimate))
                throw new InvalidOperationException(
                    "Delivery information is incomplete.");

            var orderItems = new List<OrderItem>();
            var productsToUpdate = new List<Product>();

            foreach (CartItem cartItem in cartItems)
            {
                Product? product =
                    await productService.GetProductByIdAsync(
                        cartItem.Product.ID);

                if (product == null)
                    throw new InvalidOperationException(
                        $"{cartItem.Product.Name} is no longer available.");

                if (cartItem.Quantity <= 0 ||
                    product.Stock < cartItem.Quantity)
                    throw new InvalidOperationException(
                        $"Not enough stock available for {product.Name}. Please update your cart.");

                productsToUpdate.Add(product);

                orderItems.Add(new OrderItem
                {
                    ProductID = product.ID,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = cartItem.Quantity
                });
            }

            foreach (Product product in productsToUpdate)
            {
                CartItem cartItem = cartItems.First(
                    item => item.Product.ID == product.ID);

                product.Stock -= cartItem.Quantity;

                bool updated =
                    await productService.UpdateProductAsync(product);

                if (!updated)
                    throw new InvalidOperationException(
                        $"Unable to update inventory for {product.Name}.");
            }

            Order order = new Order
            {
                OrderID = nextOrderID++,
                CustomerID = customer.ID,
                CustomerName = customer.Name,
                OrderDate = DateTime.Now,
                DeliveryAddress = deliveryAddress.ToString(),
                DeliveryEstimate = deliveryEstimate,
                Total = orderItems.Sum(item => item.Subtotal),
                Status = "Pending",
                Items = orderItems
            };

            orders.Add(order);

            await cartService.ClearCartAsync();

            return order;
        }

        public async Task<List<Order>> GetMyOrdersAsync()
        {
            User? customer = await userService.GetCurrentUserAsync();

            if (customer == null)
                return new List<Order>();

            return orders
                .Where(order => order.CustomerID == customer.ID)
                .OrderByDescending(order => order.OrderDate)
                .ToList();
        }
    }
}
