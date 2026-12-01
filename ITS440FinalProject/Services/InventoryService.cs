using System;
using System.Collections.Generic;
using System.Text;
using ITS440FinalProject.Models;

namespace ITS440FinalProject.Services
{
    public class InventoryService
    {
        public readonly List<Inventory> items = new()
        {
            new Inventory
            {
                Id = 1,
                Name = "Blue Pickup Truck",
                Description = "Blue pickup truck",
                Category = "Vehicles",
                Quantity = 1,
                Price = 25000.00m,
                Image = "bluepickuptruck.jpg"
            },

            new Inventory
            {
                Id = 2,
                Name = "DDR5 RAM",
                Description = "High performance DDR5 memory",
                Category = "Computer Parts",
                Quantity = 20,
                Price = 599.99m,
                Image = "ddr5ram.jpg"
            },

            new Inventory
            {
                Id = 3,
                Name = "Desktop Gaming PC",
                Description = "High performance gaming desktop",
                Category = "Computers",
                Quantity = 5,
                Price = 1499.99m,
                Image = "desktopgamingpc.jpg"
            },

            new Inventory
            {
                Id = 4,
                Name = "Enterprise Server Rack",
                Description = "Enterprise server rack and servers",
                Category = "Servers",
                Quantity = 2,
                Price = 4999.99m,
                Image = "enterpriseserverrackandservers.jpg"
            },

            new Inventory
            {
                Id = 5,
                Name = "Gaming Laptop",
                Description = "High performance gaming laptop",
                Category = "Computers",
                Quantity = 8,
                Price = 1199.99m,
                Image = "gaminglaptop.jpg"
            }
        };

        public List<Inventory> GetItems()
        {
            return items;
        }
        public Inventory? GetItemById(int id)
        {
            return items.FirstOrDefault(x => x.Id == id);
        }
    }
}
