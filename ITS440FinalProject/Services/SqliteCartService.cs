using System;
using System.Collections.Generic;
using System.Text;
using ITS440FinalProject.Models;
using ITS440FinalProject.DBRepository;

namespace ITS440FinalProject.Services
{
    public class SqliteCartService : ICartService
    {
        private readonly LocalDBRepo localDB;
        private readonly IProductService productService;

        public SqliteCartService(LocalDBRepo localDB, IProductService productService)
        {
            this.localDB = localDB;
            this.productService = productService;
        }

        public async Task<List<CartItem>> GetCartItemsAsync()
        {
            var rows = await localDB.GetCartRowsAsync();
            var items = new List<CartItem>();

            foreach (var row in rows)
            {
                var product = await productService.GetProductByIdAsync(row.ProductID);
                if (product == null)
                {
                    continue;
                }

                items.Add(new CartItem
                {
                    Product = product, //product returned from the database by productService, using row.ProductID to get the product
                    Quantity = row.Quantity //row.quantity is the quantity of the product in the cart
                });
            }
            return items;
        }

        public async Task AddToCartAsync(int productID)
        {
            var product = await productService.GetProductByIdAsync(productID);
            if (product == null)
            {
                throw new InvalidOperationException("Product not found."); //if the product is not found in the database, throw an exception (should not happen if the product is displayed on the product page)
            }

            if (product.Stock <= 0)
            {
                throw new InvalidOperationException("This product is out of stock.");
            }

            var rows = await localDB.GetCartRowsAsync();
            var existingRow = rows.FirstOrDefault(r => r.ProductID == productID); //returns first row that matches the productID, or null if no match is found

            if (existingRow != null)
            {
                if (existingRow.Quantity >= product.Stock) //checking if the quantity in the cart is greater than or equal to the stock of the product before adding more to the cart
                {
                    throw new InvalidOperationException("You cannot add more than the available stock.");
                }
                existingRow.Quantity++;
                await localDB.SaveCartRowAsync(existingRow);
            } else
            {
                await localDB.SaveCartRowAsync(new CartRow //if the product is not in the cart already, add one and save it to the database 
                {
                    ProductID = productID,
                    Quantity = 1
                });
            }
        }

        public async Task UpdateQuantityAsync(int productID, int quantity)
        {
            var product = await productService.GetProductByIdAsync(productID);
            if (product == null)
            {
                throw new InvalidOperationException("Product not found.");
            }

            if (quantity < 1 )
            {
                throw new InvalidOperationException("Item cart quantity cannot be below 1.");
            } else if (quantity > product.Stock)
            {
                throw new InvalidOperationException("No additional stock available to add to cart.");
            }

            var rows = await localDB.GetCartRowsAsync();
            var existingRow = rows.FirstOrDefault(r => r.ProductID == productID); //returns first row that matches the productID, or null if no match is found

            existingRow.Quantity = quantity;
            await localDB.SaveCartRowAsync(existingRow);
        }

        public async Task RemoveItemAsync(int productID)
        {
            var rows = await localDB.GetCartRowsAsync();
            var existingRow = rows.FirstOrDefault(r => r.ProductID == productID); //returns first row that matches the productID, or null if no match is found
            if (existingRow != null)
            {
                await localDB.DeleteCartRowAsync(existingRow.Id); //deletes the row from the database using the row's ID
            }
        }

        public async Task ClearCartAsync()
        {
            await localDB.ClearCartAsync();
        }
    }
}
