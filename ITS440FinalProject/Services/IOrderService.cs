
using ITS440FinalProject.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Services
{
    public interface IOrderService
    {
        Task<Order> PlaceOrderAsync(
            Address deliveryAddress,
            string deliveryEstimate);

        Task<List<Order>> GetMyOrdersAsync();

        Task<List<Order>> GetAllOrdersAsync();

        Task<bool> UpdateOrderQuantitiesAsync(
            int orderId,
            List<OrderItem> updatedItems);

        Task<bool> DeleteOrderAsync(int orderId);
    }
}
