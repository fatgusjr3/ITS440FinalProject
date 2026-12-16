using ITS440FinalProject.DBRepository;
using ITS440FinalProject.Models;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Services
{
    public class MySqlOrderService : IOrderService
    {
        private readonly IUserService userService;
        private readonly ICartService cartService;

        public MySqlOrderService(IUserService userService, ICartService cartService)
        {
            this.userService = userService;
            this.cartService = cartService;
        }

        public async Task<Order> PlaceOrderAsync(Address deliveryAddress, string deliveryEstimate)
        {
            var customer = await userService.GetCurrentUserAsync();


            if (!deliveryAddress.IsValid || string.IsNullOrWhiteSpace(deliveryEstimate))
            {
                throw new InvalidOperationException("Delivery information is incomplete.");
            }

            var cartItems = await cartService.GetCartItemsAsync();
            if (cartItems.Count == 0)
            {
                throw new InvalidOperationException("Your shopping cart is empty.");
            }


            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();


            try
            {
                var orderItems = new List<OrderItem>();
                decimal total = 0m;

                foreach (var cartItem in cartItems)
                {
                    using var SqlStr = new MySqlCommand("SELECT Name, Price, Stock FROM Products WHERE Id=@id FOR UPDATE", conn, tx);
                    SqlStr.Parameters.AddWithValue("@id", cartItem.Product.ID);

                    string name;
                    decimal price;
                    int stock;

                    using (var reader = await SqlStr.ExecuteReaderAsync())
                    {
                        if (!await reader.ReadAsync())
                        {
                            throw new InvalidOperationException($"{cartItem.Product.Name} is no longer available.");
                        }

                        name = reader.GetString("Name");
                        price = reader.GetDecimal("Price");
                        stock = reader.GetInt32("Stock");
                    }

                    if (cartItem.Quantity <= 0 || stock < cartItem.Quantity)
                    {
                        throw new InvalidOperationException($"Not enough stock available for {name}. Please update your cart.");
                    }

                    orderItems.Add(new OrderItem
                    {
                        ProductID = cartItem.Product.ID,
                        ProductName = name,
                        UnitPrice = price,
                        Quantity = cartItem.Quantity
                    });
                    total += price * cartItem.Quantity;
                }

                using var orderCmd = new MySqlCommand("INSERT INTO Orders " +
                    "(UserId, OrderDate, Total, Status, StreetAddress, City, State, PostalCode, DeliveryEstimate) " +
                    "VALUES (@uid, @date, @total, 'Pending', @street, @city, @state, @PostalCode, @estimate)", conn, tx);

                orderCmd.Parameters.AddWithValue("@uid", customer.ID);
                orderCmd.Parameters.AddWithValue("@date", DateTime.Now);
                orderCmd.Parameters.AddWithValue("@total", total);
                orderCmd.Parameters.AddWithValue("@street", deliveryAddress.Street);
                orderCmd.Parameters.AddWithValue("@city", deliveryAddress.City);
                orderCmd.Parameters.AddWithValue("@state", deliveryAddress.State);
                orderCmd.Parameters.AddWithValue("@PostalCode", deliveryAddress.PostalCode);
                orderCmd.Parameters.AddWithValue("@estimate", deliveryEstimate);

                await orderCmd.ExecuteNonQueryAsync();

                using var idCmd = new MySqlCommand(
                    "SELECT LAST_INSERT_ID();", conn, tx);
                var orderId = Convert.ToInt32(await idCmd.ExecuteScalarAsync()); // Get the last inserted order ID

                foreach (var item in orderItems) //Add each order item to the OrderItems table, and then update the stock in the Products table
                {
                    using var itemCmd = new MySqlCommand(
                        "INSERT INTO OrderItems (OrderId, ProductId, ProductName, Quantity, UnitPrice) " +
                        "VALUES (@oid, @pid, @name, @qty, @price)", conn, tx);

                    itemCmd.Parameters.AddWithValue("@oid", orderId);
                    itemCmd.Parameters.AddWithValue("@pid", item.ProductID);
                    itemCmd.Parameters.AddWithValue("@name", item.ProductName);
                    itemCmd.Parameters.AddWithValue("@qty", item.Quantity);
                    itemCmd.Parameters.AddWithValue("@price", item.UnitPrice);

                    await itemCmd.ExecuteNonQueryAsync();

                    using var stockCmd = new MySqlCommand("UPDATE Products SET Stock = Stock - @qty WHERE Id=@pid", conn, tx);
                    stockCmd.Parameters.AddWithValue("@qty", item.Quantity);
                    stockCmd.Parameters.AddWithValue("@pid", item.ProductID);

                    await stockCmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                await cartService.ClearCartAsync(); // Clear the cart after successfully placing the order

                return new Order
                {
                    OrderID = orderId,
                    CustomerID = customer.ID,
                    CustomerName = customer.Name,
                    OrderDate = DateTime.Now,
                    DeliveryAddress = deliveryAddress.ToString(),
                    DeliveryEstimate = deliveryEstimate,
                    Total = total,
                    Status = "Pending",
                    Items = orderItems
                };
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }


        public async Task<List<Order>> GetMyOrdersAsync()
        {
            var customer = await userService.GetCurrentUserAsync();
            if (customer == null)
            {
                return new List<Order>();
            }

            var orders = new List<Order>();

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(
                "SELECT Id, OrderDate, Total, Status, StreetAddress, City, State, PostalCode, DeliveryEstimate " +
                "FROM Orders WHERE UserId=@uid ORDER BY OrderDate DESC", conn);
            cmd.Parameters.AddWithValue("@uid", customer.ID);

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    orders.Add(new Order
                    {
                        OrderID = reader.GetInt32("Id"),
                        CustomerID = customer.ID,
                        CustomerName = customer.Name,
                        OrderDate = reader.GetDateTime("OrderDate"),
                        Total = reader.GetDecimal("Total"),
                        Status = reader.GetString("Status"),
                        DeliveryAddress =
                            $"{reader.GetString("StreetAddress")}, " +
                            $"{reader.GetString("City")}, " +
                            $"{reader.GetString("State")} " +
                            $"{reader.GetString("PostalCode")}",
                        DeliveryEstimate = reader.IsDBNull(reader.GetOrdinal("DeliveryEstimate")) ? "" : reader.GetString("DeliveryEstimate") //Handle null values for DeliveryEstimate, if it's null, set it to an empty string
                    });
                }
            }

            foreach (var order in orders) //Load the order items for each order and assign them to the Items List (List<OrderItem>) property of the Order object
            {
                order.Items = await LoadOrderItemsAsync(conn, order.OrderID);
            }

            return orders;
        }

        private static async Task<List<OrderItem>> LoadOrderItemsAsync(MySqlConnection conn, int orderId) //Load the order items for a specific order from the database and return them as a List<OrderItem>
        {
            var items = new List<OrderItem>();

            using var cmd = new MySqlCommand(
                "SELECT ProductId, ProductName, UnitPrice, Quantity " +
                "FROM OrderItems WHERE OrderId=@oid", conn);
            cmd.Parameters.AddWithValue("@oid", orderId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new OrderItem
                {
                    ProductID = reader.IsDBNull(reader.GetOrdinal("ProductId")) ? 0 : reader.GetInt32("ProductId"),
                    ProductName = reader.GetString("ProductName"),
                    UnitPrice = reader.GetDecimal("UnitPrice"),
                    Quantity = reader.GetInt32("Quantity")
                });
            }
            return items;
        }


        private static Order ReadOrder(MySqlDataReader reader) //Read an order from the database and return it as an Order object.
        {
            var address = new Address
            {
                Street = reader.GetString("StreetAddress"),
                City = reader.GetString("City"),
                State = reader.GetString("State"),
                PostalCode = reader.GetString("PostalCode")
            };

            int customerNameOrdinal = reader.GetOrdinal("CustomerName");
            int estimateOrdinal = reader.GetOrdinal("DeliveryEstimate");

            return new Order
            {
                OrderID = reader.GetInt32("Id"),
                CustomerID = reader.GetInt32("UserId"),
                CustomerName = reader.IsDBNull(customerNameOrdinal) ? "" : reader.GetString(customerNameOrdinal),
                OrderDate = reader.GetDateTime("OrderDate"),
                Total = reader.GetDecimal("Total"),
                Status = reader.GetString("Status"),
                DeliveryAddress = address.ToString(),
                DeliveryEstimate = reader.IsDBNull(estimateOrdinal) ? "" : reader.GetString(estimateOrdinal)
            };
        }

        public async Task<List<Order>> GetAllOrdersAsync() //Uses ReadOrder to get all orders from the database, including customer names, and return them as a List<Order>
        {
            var orders = new List<Order>();

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();
            string AdminOrderSelect = "SELECT o.Id, o.UserId, u.Name AS CustomerName, o.OrderDate, o.Total, o.Status, " +
            "o.StreetAddress, o.City, o.State, o.PostalCode, o.DeliveryEstimate " + "FROM Orders o LEFT JOIN Users u ON u.Id = o.UserId ";
            using (var cmd = new MySqlCommand(AdminOrderSelect + "ORDER BY o.OrderDate DESC", conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    orders.Add(ReadOrder(reader));
                }
            } 

            foreach (var order in orders)
            {
                order.Items = await LoadOrderItemsAsync(conn, order.OrderID);
            }
            return orders;
        }
    }
}