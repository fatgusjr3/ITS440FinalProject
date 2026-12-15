using System;
using System.Collections.Generic;
using System.Text;
using MySqlConnector;
using ITS440FinalProject.Models;
namespace ITS440FinalProject.DBRepository
{
    public static class DBUtils
    {
        public static MySqlDataReader GetAllProducts(MySqlConnection conn)
        {
            string SqlStr = "SELECT ProductName, Price FROM products";
            //if you call reader instead of dataadapter, it will return one item at a time and then send it over the server to your connection, then read the next item from the query. Dataadapter sends everything from the query at once.
            MySqlCommand cmd = new MySqlCommand(SqlStr, conn); //command object that has, stored with it, the command and connection objects
            //cmd.CommandText = SqlStr;
            //cmd.Connection = conn; //you can also set the command and connection manually/seperately this way.
            MySqlDataReader reader = cmd.ExecuteReader();
            return reader;
        }

        //public static int AddProduct(MySqlConnection conn, Product p)
        //{
        //    int recsInserted = 0;
        //    string SqlStr = "INSERT INTO products (ProductName, Price) " +
        //        "VALUES (@productname, @price)";
        //    MySqlCommand cmd = new MySqlCommand(SqlStr, conn);
        //    cmd.Parameters.AddWithValue("@productname", p.Name);
        //    cmd.Parameters.AddWithValue("@price", p.Price);
        //    recsInserted = cmd.ExecuteNonQuery();
        //    return recsInserted;
        //}

        //    public static int CreateOrder(MySqlConnection conn, Product p)
        //    {
        //        int recsInserted = 0;
        //        string SqlStr = "INSERT INTO Orders (UserId, Total, Status, StreetAddress, City, State, PostalCode, Country) " +
        //"VALUES (@uid, @total, @status, @street, @city, @state, @postal, @country)";
        //        MySqlCommand cmd = new MySqlCommand(SqlStr, conn);
        //        cmd.Parameters.AddWithValue("@uid", p.Id);
        //        cmd.Parameters.AddWithValue("@total", p.Price);
        //        cmd.Parameters.AddWithValue("@status", "Pending");
        //        cmd.Parameters.AddWithValue("@street", "");
        //        cmd.Parameters.AddWithValue("@city", "");
        //        cmd.Parameters.AddWithValue("@state", "");
        //        cmd.Parameters.AddWithValue("@postal", "");
        //        cmd.Parameters.AddWithValue("@country", "");
        //        recsInserted = cmd.ExecuteNonQuery();
        //        return recsInserted;
        //    }
    }
}
