using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using JomRePOS.Domain;

namespace JomRePOS.Data
{
    public sealed class ReportRepository
    {
        public DashboardStats Dashboard()
        {
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("dbo.usp_Report_Dashboard", c))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                using (var r = cmd.ExecuteReader())
                {
                    r.Read();
                    return new DashboardStats
                    {
                        TodaySales = (decimal)r["TodaySales"],
                        TodayOrders = (int)r["TodayOrders"],
                        LowStockCount = (int)r["LowStockCount"],
                        ActiveProducts = (int)r["ActiveProducts"]
                    };
                }
            }
        }

        // The "to" date is inclusive: the procedure adds one day itself.
        public List<SalesSummary> DailySales(DateTime from, DateTime to)
        {
            var list = new List<SalesSummary>();
            using (var c = Db.Open())
            using (var cmd = RangeCommand(c, "dbo.usp_Report_DailySales", from, to))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(new SalesSummary
                    {
                        SaleDate = (DateTime)r["SaleDate"],
                        OrderCount = (int)r["OrderCount"],
                        Revenue = (decimal)r["Revenue"]
                    });
            }
            return list;
        }

        public List<TopProductRow> TopProducts(DateTime from, DateTime to, int top)
        {
            var list = new List<TopProductRow>();
            using (var c = Db.Open())
            using (var cmd = RangeCommand(c, "dbo.usp_Report_TopProducts", from, to))
            {
                cmd.Parameters.AddWithValue("@Top", top);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(new TopProductRow
                        {
                            ProductName = (string)r["ProductName"],
                            QtySold = (int)r["QtySold"],
                            Revenue = (decimal)r["Revenue"]
                        });
                }
            }
            return list;
        }

        public List<CategorySalesRow> SalesByCategory(DateTime from, DateTime to)
        {
            var list = new List<CategorySalesRow>();
            using (var c = Db.Open())
            using (var cmd = RangeCommand(c, "dbo.usp_Report_SalesByCategory", from, to))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(new CategorySalesRow
                    {
                        CategoryName = (string)r["CategoryName"],
                        Revenue = (decimal)r["Revenue"]
                    });
            }
            return list;
        }

        // Products at or below their reorder level.
        public List<Product> LowStock()
        {
            var list = new List<Product>();
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("dbo.usp_Report_LowStock", c))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(new Product
                        {
                            Id = (int)r["ProductId"],
                            Sku = (string)r["Sku"],
                            Name = (string)r["Name"],
                            StockQty = (int)r["StockQty"],
                            ReorderLevel = (int)r["ReorderLevel"]
                        });
                }
            }
            return list;
        }

        private static SqlCommand RangeCommand(SqlConnection c, string procedure, DateTime from, DateTime to)
        {
            var cmd = new SqlCommand(procedure, c) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.AddWithValue("@From", from);
            cmd.Parameters.AddWithValue("@To", to);
            return cmd;
        }
    }
}