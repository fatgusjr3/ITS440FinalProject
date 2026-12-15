using ITS440FinalProject.Models;
using SQLite;
using System;
using System.Collections.Generic;
using System.Text;

namespace ITS440FinalProject.DBRepository
{
    public class LocalDBRepo
    {
        string dbPath;
        private SQLiteAsyncConnection conn;

        public LocalDBRepo(string dbPath)
        {
            this.dbPath = dbPath;
        }

        public async Task InitDB()
        {
            if (conn is not null)
            {
                return;
            }
            conn = new SQLiteAsyncConnection(dbPath);
            await conn.CreateTableAsync<Product>();
            await conn.CreateTableAsync<CartRow>();
        }

        public async Task AddUpdateProduct(Product product)
        {
            await InitDB();
            try
            {
                await conn.InsertOrReplaceAsync(product);
            }
            catch (Exception ex)
            {
                return;
            }
        }
        public async Task<List<Product>> GetProductsAsync()
        {
            await InitDB();
            try
            {
                return await conn.Table<Product>().ToListAsync();
            }
            catch (Exception ex)
            {

                return new List<Product>();
            }
        }
        public async Task<Product> GetProductByIdAsync(int id)
        {
            await InitDB();
            try
            {
                return await conn.Table<Product>().FirstOrDefaultAsync(p => p.ID == id); //returns the first match for the id or null if not found
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task DeleteProductAsync(int id)
        {
            await InitDB();
            try
            {
                await conn.DeleteAsync<Product>(id);
            }
            catch (Exception ex)
            {
                return;
            }
        }

        public async Task<List<CartRow>> GetCartRowsAsync()
        {
            await InitDB();
            try
            {
                return await conn.Table<CartRow>().ToListAsync();
            }
            catch (Exception ex)
            {
                return new List<CartRow>();
            }
        }

        public async Task SaveCartRowAsync(CartRow row)
        {
            await InitDB();
            try
            {
                if (row.Id == 0)
                {
                    await conn.InsertAsync(row);
                }
                else
                {
                    await conn.UpdateAsync(row);
                }
            }
            catch (Exception ex)
            {
                return;
            }
        }

        public async Task DeleteCartRowAsync(int id)
        {
            await InitDB();
            try
            {
                await conn.DeleteAsync<CartRow>(id);
            }
            catch (Exception ex)
            {
                return;
            }
        }

        public async Task ClearCartAsync()
        {
            await InitDB();
            try
            {
                await conn.DeleteAllAsync<CartRow>();
            }
            catch (Exception ex)
            {
                return;
            }
        }
    }
}
