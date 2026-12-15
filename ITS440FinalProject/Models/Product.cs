using System;
using System.Collections.Generic;
using System.Text;
using SQLite;

namespace ITS440FinalProject.Models
{
    public class Product
    {
        [PrimaryKey]
        public int ID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string ImageURL { get; set; } = string.Empty;
    }
}

