
using ITS440FinalProject.DBRepository;
using ITS440FinalProject.Models;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ITS440FinalProject.Services
{
    public class MySqlOrderService : IOrderService
    {
        private readonly IUserService userService;
        private readonly ICartService cartService;

        public MySqlOrderService(
            IUserService userService,
            ICartService cartService)
        {
            this.userService = userService;
            this.cartService = cartService;
        }

        // CUSTOMER: Place an order.
        public async Task<Order> PlaceOrderAsync(
            Address deliveryAddress,
            string deliveryEstimate)
        {
            var customer = await userService.GetCurrentUserAsync();

            if (customer == null)
            {
                throw new UnauthorizedAccessException(
                    "You must be logged in to place an order.");
            }

            if (!deliveryAddress.IsValid ||
                string.IsNullOrWhiteSpace(deliveryEstimate))
            {
                throw new InvalidOperationException(
                    "Delivery information is incomplete.");
            }

            var cartItems = await cartService.GetCartItemsAsync();

            if (cartItems.Count == 0)
            {
                throw new InvalidOperationException(
                    "Your shopping cart is empty.");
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
                    using var SqlStr = new MySqlCommand(
                        "SELECT Name, Price, Stock FROM Products WHERE Id=@id FOR UPDATE",
                        conn,
                        tx);

                    SqlStr.Parameters.AddWithValue(
                        "@id",
                        cartItem.Product.ID);

                    string name;
                    decimal price;
                    int stock;

                    using (var reader = await SqlStr.ExecuteReaderAsync())
                    {
                        if (!await reader.ReadAsync())
                        {
                            throw new InvalidOperationException(
                                $"{cartItem.Product.Name} is no longer available.");
                        }

                        name = reader.GetString("Name");
                        price = reader.GetDecimal("Price");
                        stock = reader.GetInt32("Stock");
                    }

                    if (cartItem.Quantity <= 0 ||
                        stock < cartItem.Quantity)
                    {
                        throw new InvalidOperationException(
                            $"Not enough stock available for {name}. Please update your cart.");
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

                using var orderCmd = new MySqlCommand(
                    "INSERT INTO Orders " +
                    "(UserId, OrderDate, Total, Status, StreetAddress, City, State, PostalCode, DeliveryEstimate) " +
                    "VALUES (@uid, @date, @total, 'Pending', @street, @city, @state, @PostalCode, @estimate)",
                    conn,
                    tx);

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
                    "SELECT LAST_INSERT_ID();",
                    conn,
                    tx);

                var orderId = Convert.ToInt32(
                    await idCmd.ExecuteScalarAsync());

                foreach (var item in orderItems)
                {
                    using var itemCmd = new MySqlCommand(
                        "INSERT INTO OrderItems (OrderId, ProductId, ProductName, Quantity, UnitPrice) " +
                        "VALUES (@oid, @pid, @name, @qty, @price)",
                        conn,
                        tx);

                    itemCmd.Parameters.AddWithValue("@oid", orderId);
                    itemCmd.Parameters.AddWithValue("@pid", item.ProductID);
                    itemCmd.Parameters.AddWithValue("@name", item.ProductName);
                    itemCmd.Parameters.AddWithValue("@qty", item.Quantity);
                    itemCmd.Parameters.AddWithValue("@price", item.UnitPrice);

                    await itemCmd.ExecuteNonQueryAsync();

                    using var stockCmd = new MySqlCommand(
                        "UPDATE Products SET Stock = Stock - @qty WHERE Id=@pid",
                        conn,
                        tx);

                    stockCmd.Parameters.AddWithValue("@qty", item.Quantity);
                    stockCmd.Parameters.AddWithValue("@pid", item.ProductID);

                    await stockCmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();

                await cartService.ClearCartAsync();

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

        // CUSTOMER: Load the currently logged-in customer's orders.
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
                "FROM Orders WHERE UserId=@uid ORDER BY OrderDate DESC",
                conn);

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
                        DeliveryEstimate =
                            reader.IsDBNull(reader.GetOrdinal("DeliveryEstimate"))
                                ? ""
                                : reader.GetString("DeliveryEstimate")
                    });
                }
            }

            foreach (var order in orders)
            {
                order.Items = await LoadOrderItemsAsync(
                    conn,
                    order.OrderID);
            }

            return orders;
        }

        // Load the products belonging to a specific order.
        private static async Task<List<OrderItem>> LoadOrderItemsAsync(
            MySqlConnection conn,
            int orderId)
        {
            var items = new List<OrderItem>();

            using var cmd = new MySqlCommand(
                "SELECT ProductId, ProductName, UnitPrice, Quantity " +
                "FROM OrderItems WHERE OrderId=@oid",
                conn);

            cmd.Parameters.AddWithValue("@oid", orderId);

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                items.Add(new OrderItem
                {
                    ProductID = reader.IsDBNull(reader.GetOrdinal("ProductId"))
                        ? 0
                        : reader.GetInt32("ProductId"),
                    ProductName = reader.GetString("ProductName"),
                    UnitPrice = reader.GetDecimal("UnitPrice"),
                    Quantity = reader.GetInt32("Quantity")
                });
            }

            return items;
        }

        // PARTNER'S ADDITION: Convert a database record into an Order.
        private static Order ReadOrder(MySqlDataReader reader)
        {
            var address = new Address
            {
                Street = reader.GetString("StreetAddress"),
                City = reader.GetString("City"),
                State = reader.GetString("State"),
                PostalCode = reader.GetString("PostalCode")
            };

            int customerNameOrdinal =
                reader.GetOrdinal("CustomerName");

            int estimateOrdinal =
                reader.GetOrdinal("DeliveryEstimate");

            return new Order
            {
                OrderID = reader.GetInt32("Id"),
                CustomerID = reader.GetInt32("UserId"),
                CustomerName = reader.IsDBNull(customerNameOrdinal)
                    ? ""
                    : reader.GetString(customerNameOrdinal),
                OrderDate = reader.GetDateTime("OrderDate"),
                Total = reader.GetDecimal("Total"),
                Status = reader.GetString("Status"),
                DeliveryAddress = address.ToString(),
                DeliveryEstimate = reader.IsDBNull(estimateOrdinal)
                    ? ""
                    : reader.GetString("DeliveryEstimate")
            };
        }

        // ADMIN: Load every customer's orders.
        public async Task<List<Order>> GetAllOrdersAsync()
        {
            await EnsureAdminAsync();

            var orders = new List<Order>();

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            string sql =
                "SELECT o.Id, o.UserId, " +
                "COALESCE(NULLIF(u.Name, ''), u.Username, 'Unknown') AS CustomerName, " +
                "o.OrderDate, o.Total, o.Status, " +
                "o.StreetAddress, o.City, o.State, o.PostalCode, o.DeliveryEstimate " +
                "FROM Orders o " +
                "LEFT JOIN Users u ON o.UserId = u.Id " +
                "ORDER BY o.OrderDate DESC";

            using (var cmd = new MySqlCommand(sql, conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    orders.Add(ReadOrder(reader));
                }
            }

            foreach (var order in orders)
            {
                order.Items = await LoadOrderItemsAsync(
                    conn,
                    order.OrderID);
            }

            return orders;
        }

        // ADMIN: Update quantities and adjust inventory.
        public async Task<bool> UpdateOrderQuantitiesAsync(
            int orderId,
            List<OrderItem> updatedItems)
        {
            await EnsureAdminAsync();

            if (updatedItems == null ||
                updatedItems.Count == 0 ||
                updatedItems.Any(item =>
                    item.Quantity <= 0 || item.ProductID <= 0) ||
                updatedItems.Select(item => item.ProductID)
                    .Distinct().Count() != updatedItems.Count)
            {
                throw new InvalidOperationException(
                    "The order must contain valid products with quantities greater than zero.");
            }

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var tx = await conn.BeginTransactionAsync();

            try
            {
                using var orderCmd = new MySqlCommand(
                    "SELECT Id FROM Orders WHERE Id = @oid FOR UPDATE",
                    conn,
                    tx);

                orderCmd.Parameters.AddWithValue("@oid", orderId);

                var orderExists = await orderCmd.ExecuteScalarAsync();

                if (orderExists == null)
                {
                    await tx.RollbackAsync();
                    return false;
                }

                var existingItems = new List<OrderItem>();

                using (var itemsCmd = new MySqlCommand(
                    "SELECT ProductId, ProductName, UnitPrice, Quantity " +
                    "FROM OrderItems WHERE OrderId = @oid FOR UPDATE",
                    conn,
                    tx))
                {
                    itemsCmd.Parameters.AddWithValue("@oid", orderId);

                    using var reader = await itemsCmd.ExecuteReaderAsync();

                    while (await reader.ReadAsync())
                    {
                        existingItems.Add(new OrderItem
                        {
                            ProductID = reader.IsDBNull(reader.GetOrdinal("ProductId"))
                                ? 0
                                : reader.GetInt32("ProductId"),
                            ProductName = reader.GetString("ProductName"),
                            UnitPrice = reader.GetDecimal("UnitPrice"),
                            Quantity = reader.GetInt32("Quantity")
                        });
                    }
                }

                if (existingItems.Count != updatedItems.Count ||
                    existingItems.Any(existing =>
                        !updatedItems.Any(updated =>
                            updated.ProductID == existing.ProductID)))
                {
                    throw new InvalidOperationException(
                        "You can only change quantities of products already in this order.");
                }

                decimal newTotal = 0m;

                foreach (var existing in existingItems)
                {
                    var updated = updatedItems.First(
                        item => item.ProductID == existing.ProductID);

                    int difference =
                        updated.Quantity - existing.Quantity;

                    if (difference > 0)
                    {
                        using var stockCmd = new MySqlCommand(
                            "UPDATE Products " +
                            "SET Stock = Stock - @difference " +
                            "WHERE Id = @pid AND Stock >= @difference",
                            conn,
                            tx);

                        stockCmd.Parameters.AddWithValue(
                            "@difference",
                            difference);

                        stockCmd.Parameters.AddWithValue(
                            "@pid",
                            existing.ProductID);

                        int affected =
                            await stockCmd.ExecuteNonQueryAsync();

                        if (affected != 1)
                        {
                            throw new InvalidOperationException(
                                $"Not enough inventory available for {existing.ProductName}.");
                        }
                    }
                    else if (difference < 0)
                    {
                        using var stockCmd = new MySqlCommand(
                            "UPDATE Products " +
                            "SET Stock = Stock + @difference " +
                            "WHERE Id = @pid",
                            conn,
                            tx);

                        stockCmd.Parameters.AddWithValue(
                            "@difference",
                            -difference);

                        stockCmd.Parameters.AddWithValue(
                            "@pid",
                            existing.ProductID);

                        int affected =
                            await stockCmd.ExecuteNonQueryAsync();

                        if (affected != 1)
                        {
                            throw new InvalidOperationException(
                                $"Could not update inventory for {existing.ProductName}.");
                        }
                    }

                    using var updateCmd = new MySqlCommand(
                        "UPDATE OrderItems " +
                        "SET Quantity = @qty " +
                        "WHERE OrderId = @oid AND ProductId = @pid",
                        conn,
                        tx);

                    updateCmd.Parameters.AddWithValue(
                        "@qty",
                        updated.Quantity);

                    updateCmd.Parameters.AddWithValue(
                        "@oid",
                        orderId);

                    updateCmd.Parameters.AddWithValue(
                        "@pid",
                        existing.ProductID);

                    await updateCmd.ExecuteNonQueryAsync();

                    newTotal += existing.UnitPrice * updated.Quantity;
                }

                using var totalCmd = new MySqlCommand(
                    "UPDATE Orders SET Total = @total WHERE Id = @oid",
                    conn,
                    tx);

                totalCmd.Parameters.AddWithValue("@total", newTotal);
                totalCmd.Parameters.AddWithValue("@oid", orderId);

                await totalCmd.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return true;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        // ADMIN: Delete an order and return its products to inventory.
        public async Task<bool> DeleteOrderAsync(int orderId)
        {
            await EnsureAdminAsync();

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var tx = await conn.BeginTransactionAsync();

            try
            {
                using var orderCmd = new MySqlCommand(
                    "SELECT Id FROM Orders WHERE Id = @oid FOR UPDATE",
                    conn,
                    tx);

                orderCmd.Parameters.AddWithValue("@oid", orderId);

                var orderExists = await orderCmd.ExecuteScalarAsync();

                if (orderExists == null)
                {
                    await tx.RollbackAsync();
                    return false;
                }

                var orderItems = new List<OrderItem>();

                using (var itemsCmd = new MySqlCommand(
                    "SELECT ProductId, ProductName, Quantity " +
                    "FROM OrderItems WHERE OrderId = @oid FOR UPDATE",
                    conn,
                    tx))
                {
                    itemsCmd.Parameters.AddWithValue("@oid", orderId);

                    using var reader = await itemsCmd.ExecuteReaderAsync();

                    while (await reader.ReadAsync())
                    {
                        orderItems.Add(new OrderItem
                        {
                            ProductID = reader.IsDBNull(reader.GetOrdinal("ProductId"))
                                ? 0
                                : reader.GetInt32("ProductId"),
                            ProductName = reader.GetString("ProductName"),
                            Quantity = reader.GetInt32("Quantity")
                        });
                    }
                }

                foreach (var item in orderItems)
                {
                    if (item.ProductID <= 0)
                        continue;

                    using var stockCmd = new MySqlCommand(
                        "UPDATE Products SET Stock = Stock + @qty WHERE Id = @pid",
                        conn,
                        tx);

                    stockCmd.Parameters.AddWithValue("@qty", item.Quantity);
                    stockCmd.Parameters.AddWithValue("@pid", item.ProductID);

                    int affected =
                        await stockCmd.ExecuteNonQueryAsync();

                    if (affected != 1)
                    {
                        throw new InvalidOperationException(
                            $"Could not restore inventory for {item.ProductName}.");
                    }
                }

                using var deleteItemsCmd = new MySqlCommand(
                    "DELETE FROM OrderItems WHERE OrderId = @oid",
                    conn,
                    tx);

                deleteItemsCmd.Parameters.AddWithValue("@oid", orderId);

                await deleteItemsCmd.ExecuteNonQueryAsync();

                using var deleteOrderCmd = new MySqlCommand(
                    "DELETE FROM Orders WHERE Id = @oid",
                    conn,
                    tx);

                deleteOrderCmd.Parameters.AddWithValue("@oid", orderId);

                await deleteOrderCmd.ExecuteNonQueryAsync();

                await tx.CommitAsync();

                return true;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        // ADMIN: Verify the currently logged-in user is an administrator.
        private async Task EnsureAdminAsync()
        {
            var currentUser =
                await userService.GetCurrentUserAsync();

            if (currentUser == null ||
                !string.Equals(
                    currentUser.Role,
                    "Admin",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException(
                    "Only administrators can manage customer orders.");
            }
        }
    }
}
