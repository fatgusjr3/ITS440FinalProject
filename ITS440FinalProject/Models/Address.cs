using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.Models
{
    public class Address
    {
        public string Street { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty; //String instead of int to accomodate postal codes with non-numeric characters

        public bool IsValid => !string.IsNullOrWhiteSpace(Street) &&
            !string.IsNullOrWhiteSpace(City) &&
            !string.IsNullOrWhiteSpace(State) &&
            !string.IsNullOrWhiteSpace(PostalCode); //Simple validation to check if all fields are filled
        public override string ToString() //Overrides the ToString method to ensure a consistant formatted string representation of the address when needed
        {
            return $"{Street}, {City}, {State} {PostalCode}";
        }
    }
}
