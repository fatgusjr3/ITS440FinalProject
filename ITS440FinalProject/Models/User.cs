using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Models
{
    public class User
    {
        public int ID { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = "Customer";
        public string Name { get; set; } = string.Empty;
    }
}
