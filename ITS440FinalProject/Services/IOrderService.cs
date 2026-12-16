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
    }
}
