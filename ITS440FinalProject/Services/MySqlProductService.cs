using ITS440FinalProject.DBRepository;
using ITS440FinalProject.Models;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Services
{
    public class MySqlProductService : IProductService
    {
        private readonly LocalDBRepo localDB;
        public MySqlProductService(LocalDBRepo localDB)
        {
            this.localDB = localDB;
        }


        private static async Task<List<Product>> LoadFromMySqlAsync()
        {
            var productList = new List<Product>();

            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();
            using MySqlCommand cmd = new MySqlCommand("SELECT Id, Name, Description, Category, Price, Stock, ImageUrl FROM Products", conn);
            using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                productList.Add(new Product
                {
                    ID = reader.GetInt32("Id"),
                    Name = reader.GetString("Name"),
                    Description = reader.IsDBNull(reader.GetOrdinal("Description")) //getOrdinal returns the index of the column, IsDBNull checks if the value is null, GetString gets the value of the column as a string
                        ? "" : reader.GetString("Description"),                     //IsDBNull required the column's index number, not the column's name, so we use GetOrdinal to get the index of the column by its name
                    Category = reader.IsDBNull(reader.GetOrdinal("Category"))       //If null, the column's value is set to an empty string, otherwise the column's value is set to the value of the column as a string
                        ? "" : reader.GetString("Category"),
                    Price = reader.GetDecimal("Price"),
                    Stock = reader.GetInt32("Stock"),
                    ImageURL = reader.IsDBNull(reader.GetOrdinal("ImageUrl"))
                        ? "" : reader.GetString("ImageUrl")
                });
            }
            return productList;
        }



        public async Task<List<Product>> GetProductsAsync()
        {
            try
            {
                var cloudProducts = await LoadFromMySqlAsync();
                foreach (var product in cloudProducts)
                {
                    await localDB.AddUpdateProduct(product);
                }
            }
            catch
            {
                // If the cloud database is unreachable, we will just return the local database products
            }
            return await localDB.GetProductsAsync();
        }
        public async Task<Product> GetProductByIdAsync(int id)
        {
            return await localDB.GetProductByIdAsync(id);
        }
        public async Task<Product> AddProductAsync(Product product)
        {
            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(
                "INSERT INTO Products (Name, Description, Category, Price, Stock, ImageUrl) " +
                "VALUES (@name, @desc, @cat, @price, @stock, @img)", conn);

            cmd.Parameters.AddWithValue("@name", product.Name);
            cmd.Parameters.AddWithValue("@desc", product.Description);
            cmd.Parameters.AddWithValue("@cat", product.Category);
            cmd.Parameters.AddWithValue("@price", product.Price);
            cmd.Parameters.AddWithValue("@stock", product.Stock);
            cmd.Parameters.AddWithValue("@img", product.ImageURL);

            await cmd.ExecuteNonQueryAsync();

            using var SqlStr = new MySqlCommand("SELECT LAST_INSERT_ID();", conn);
            product.ID = Convert.ToInt32(await SqlStr.ExecuteScalarAsync()); // Get the last inserted ID from the database and assign it to the product's ID property
                                                                             //ExecuteScalarAsync returns the first column of the first row in the results returned by the query (which is the last inserted ID in this case)
            await localDB.AddUpdateProduct(product);
            return product;
        }
        public async Task<bool> UpdateProductAsync(Product product)
        {
            using var conn = DBConnections.MySqlConnectionAWS();
            await conn.OpenAsync();

            using var cmd = new MySqlCommand(
                "UPDATE Products SET Name=@name, Description=@desc, Category=@cat, " +
                "Price=@price, Stock=@stock, ImageUrl=@img WHERE Id=@id", conn);

            cmd.Parameters.AddWithValue("@name", product.Name);
            cmd.Parameters.AddWithValue("@desc", product.Description);
            cmd.Parameters.AddWithValue("@cat", product.Category);
            cmd.Parameters.AddWithValue("@price", product.Price);
            cmd.Parameters.AddWithValue("@stock", product.Stock);
            cmd.Parameters.AddWithValue("@img", product.ImageURL);
            cmd.Parameters.AddWithValue("@id", product.ID);

            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows > 0)
            {
                await localDB.AddUpdateProduct(product);
            }
            return rows > 0;
        }
        public async Task<bool> DeleteProductAsync(int id)
        {
            try
            {
                using var conn = DBConnections.MySqlConnectionAWS();
                await conn.OpenAsync();

                using var cmd = new MySqlCommand(
                    "DELETE FROM Products WHERE Id=@id", conn);
                cmd.Parameters.AddWithValue("@id", id);

                var rows = await cmd.ExecuteNonQueryAsync();
                if (rows > 0)
                    await localDB.DeleteProductAsync(id);

                return rows > 0;
            }
            catch (MySqlException) // This exception is thrown when trying to delete a product that is referenced by an existing order row
            {
                return false;
            }
        }

    }
}
