using System;
using System.Collections.Generic;
using System.Text;
using SQLite;

namespace ITS440FinalProject.Models
{
    public class CartRow
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public int ProductID { get; set; }
        public int Quantity { get; set; }
    }
}
