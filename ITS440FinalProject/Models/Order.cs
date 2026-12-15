using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Models
{
    public class Order
    {
        public int OrderID { get; set; }
        public int CustomerID { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public string DeliveryEstimate { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public string Status { get; set; } = "Pending";
        public List<OrderItem> Items { get; set; } = new();
        public string ItemsSummary =>
            string.Join(
                "\n",
                Items.Select(item =>
                    $"{item.ProductName} x{item.Quantity} - {item.Subtotal:C}"));
    }
}
