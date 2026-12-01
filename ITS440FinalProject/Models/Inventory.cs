using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Models
{
    public class Inventory
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string Category { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string Image { get; set; } = "";
    }
}
