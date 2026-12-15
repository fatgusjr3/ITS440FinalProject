using ITS440FinalProject.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Linq;

namespace ITS440FinalProject.Services
{
    public class MockProductService : IProductService
    {
        private readonly List<Product> products = new()
        {
            new Product
            {
                ID = 1,
                Name = "Blue Pickup Truck",
                Description = "Blue pickup truck",
                Category = "Vehicles",
                Stock = 1,
                Price = 25000.00m,
                ImageURL = "bluepickuptruck.jpg"
            },

            new Product
            {
                ID = 2,
                Name = "DDR5 RAM",
                Description = "High performance DDR5 memory",
                Category = "Computer Parts",
                Stock = 20,
                Price = 599.99m,
                ImageURL = "ddr5ram.jpg"
            },

            new Product
            {
                ID = 3,
                Name = "Desktop Gaming PC",
                Description = "High performance gaming desktop",
                Category = "Computers",
                Stock = 5,
                Price = 1499.99m,
                ImageURL = "desktopgamingpc.jpg"
            },

            new Product
            {
                ID = 4,
                Name = "Enterprise Server Rack",
                Description = "Enterprise server rack and servers",
                Category = "Servers",
                Stock = 2,
                Price = 4999.99m,
                ImageURL = "enterpriseserverrackandservers.jpg"
            },

            new Product
            {
                ID = 5,
                Name = "Gaming Laptop",
                Description = "High performance gaming laptop",
                Category = "Computers",
                Stock = 8,
                Price = 1199.99m,
                ImageURL = "gaminglaptop.jpg"
            }
        };

        public Task<List<Product>> GetProductsAsync()
        {
            return Task.FromResult(products.ToList());
        }

        public Task<Product?> GetProductByIdAsync(int id)
        {
            return Task.FromResult(products.FirstOrDefault(p => p.ID == id));
        }

        public Task<Product> AddProductAsync(Product product)
        {
            product.ID = products.Count > 0
                ? products.Max(p => p.ID) + 1
                : 1;

            products.Add(product);

            return Task.FromResult(product);
        }

        public Task<bool> UpdateProductAsync(Product product)
        {
            Product? existingProduct = products.FirstOrDefault(p => p.ID == product.ID);

            if (existingProduct == null)
                return Task.FromResult(false);

            existingProduct.Name = product.Name;
            existingProduct.Description = product.Description;
            existingProduct.Category = product.Category;
            existingProduct.Price = product.Price;
            existingProduct.Stock = product.Stock;
            existingProduct.ImageURL = product.ImageURL;

            return Task.FromResult(true);
        }

        public Task<bool> DeleteProductAsync(int id)
        {
            Product? product = products.FirstOrDefault(p => p.ID == id);

            if (product == null)
                return Task.FromResult(false);

            products.Remove(product);

            return Task.FromResult(true);
        }
    }
}
