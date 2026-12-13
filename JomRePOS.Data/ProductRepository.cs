using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using JomRePOS.Domain;

namespace JomRePOS.Data
{
    public sealed class ProductRepository
    {
        private const string Columns = @"p.ProductId, p.Sku, p.Barcode, p.Name, p.CategoryId, c.Name AS CategoryName,
               p.Price, p.Cost, p.StockQty, p.ReorderLevel, p.IsActive";

        public List<Product> Search(string search)
        {
            var list = new List<Product>();
            var term = (search ?? "").Trim();

            var sql = "SELECT " + Columns + @"
                       FROM dbo.Products p
                       JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
                       WHERE p.IsActive = 1
                         AND (@Search IS NULL OR p.Sku LIKE @Like OR p.Barcode LIKE @Like OR p.Name LIKE @Like)
                       ORDER BY p.Name;";

            using (var c = Db.Open())
            using (var cmd = new SqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@Search", term.Length == 0 ? (object)DBNull.Value : term);
                cmd.Parameters.AddWithValue("@Like", "%" + term + "%");
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) list.Add(ReadProduct(r, false));
            }
            return list;
        }

        public Product GetById(int id)
        {
            var sql = "SELECT " + Columns + @", p.Image
                       FROM dbo.Products p
                       JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
                       WHERE p.ProductId = @Id;";

            using (var c = Db.Open())
            using (var cmd = new SqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using (var r = cmd.ExecuteReader())
                    return r.Read() ? ReadProduct(r, true) : null;
            }
        }
        public Product FindByCode(string code)
        {
            var sql = "SELECT " + Columns + @"
                       FROM dbo.Products p
                       JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
                       WHERE p.IsActive = 1 AND (p.Barcode = @Code OR p.Sku = @Code);";

            using (var c = Db.Open())
            using (var cmd = new SqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@Code", code);
                using (var r = cmd.ExecuteReader())
                    return r.Read() ? ReadProduct(r, false) : null;
            }
        }
        public List<Category> GetCategories()
        {
            var list = new List<Category>();
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("SELECT CategoryId, Name, Description FROM dbo.Categories ORDER BY Name;", c))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(new Category
                    {
                        Id = (int)r["CategoryId"],
                        Name = (string)r["Name"],
                        Description = r["Description"] as string
                    });
            }
            return list;
        }

        // Returns the new product id.
        public int Insert(Product p, int userId)
        {
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("dbo.usp_Product_Insert", c))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Sku", p.Sku);
                cmd.Parameters.AddWithValue("@Barcode", (object)p.Barcode ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Name", p.Name);
                cmd.Parameters.AddWithValue("@CategoryId", p.CategoryId);
                cmd.Parameters.AddWithValue("@Price", p.Price);
                cmd.Parameters.AddWithValue("@Cost", p.Cost);
                cmd.Parameters.AddWithValue("@StockQty", p.StockQty);
                cmd.Parameters.AddWithValue("@ReorderLevel", p.ReorderLevel);
                AddImage(cmd, p.Image);
                cmd.Parameters.AddWithValue("@UserId", userId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public void Update(Product p, bool changeImage)
        {
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("dbo.usp_Product_Update", c))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ProductId", p.Id);
                cmd.Parameters.AddWithValue("@Sku", p.Sku);
                cmd.Parameters.AddWithValue("@Barcode", (object)p.Barcode ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Name", p.Name);
                cmd.Parameters.AddWithValue("@CategoryId", p.CategoryId);
                cmd.Parameters.AddWithValue("@Price", p.Price);
                cmd.Parameters.AddWithValue("@Cost", p.Cost);
                cmd.Parameters.AddWithValue("@ReorderLevel", p.ReorderLevel);
                cmd.Parameters.AddWithValue("@IsActive", p.IsActive);
                AddImage(cmd, p.Image);
                cmd.Parameters.AddWithValue("@ChangeImage", changeImage);
                cmd.ExecuteNonQuery();
            }
        }

        public void Delete(int productId)
        {
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("dbo.usp_Product_Delete", c))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ProductId", productId);
                cmd.ExecuteNonQuery();
            }
        }

        private static void AddImage(SqlCommand cmd, byte[] image)
        {
            var p = cmd.Parameters.Add("@Image", SqlDbType.VarBinary, -1);
            p.Value = (object)image ?? DBNull.Value;
        }

        private static Product ReadProduct(SqlDataReader r, bool withImage)
        {
            return new Product
            {
                Id = (int)r["ProductId"],
                Sku = (string)r["Sku"],
                Barcode = r["Barcode"] as string,
                Name = (string)r["Name"],
                CategoryId = (int)r["CategoryId"],
                CategoryName = (string)r["CategoryName"],
                Price = (decimal)r["Price"],
                Cost = (decimal)r["Cost"],
                StockQty = (int)r["StockQty"],
                ReorderLevel = (int)r["ReorderLevel"],
                IsActive = (bool)r["IsActive"],
                Image = withImage ? r["Image"] as byte[] : null
            };
        }
    }
}