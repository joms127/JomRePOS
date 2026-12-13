using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Xml.Linq;
using JomRePOS.Domain;

namespace JomRePOS.Data
{
    public sealed class OrderRepository
    {
        public int Create(int userId, int? customerId, string paymentMethod,
                          decimal discount, decimal taxRate, decimal amountPaid,
                          IEnumerable<CartLine> lines)
        {
            var items = new XElement("Items",
                lines.Select(l => new XElement("Item",
                    new XAttribute("ProductId", l.ProductId),
                    new XAttribute("Quantity", l.Quantity))));

            using (var c = Db.Open())
            using (var cmd = new SqlCommand("dbo.usp_Order_Create", c))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@CustomerId", (object)customerId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@PaymentMethod", paymentMethod);
                cmd.Parameters.AddWithValue("@DiscountAmount", discount);
                cmd.Parameters.AddWithValue("@TaxRate", taxRate);
                cmd.Parameters.AddWithValue("@AmountPaid", amountPaid);
                cmd.Parameters.Add("@ItemsXml", SqlDbType.Xml).Value = items.ToString(SaveOptions.DisableFormatting);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public Order GetById(int id)
        {
            using (var c = Db.Open())
            {
                Order o;

                const string headerSql = @"SELECT OrderId, OrderNumber, CustomerId, UserId, OrderDate, Subtotal,
                                                  TaxAmount, DiscountAmount, Total, PaymentMethod, AmountPaid,
                                                  ChangeDue, Status
                                           FROM dbo.Orders WHERE OrderId = @Id;";
                using (var cmd = new SqlCommand(headerSql, c))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return null;
                        o = new Order
                        {
                            Id = (int)r["OrderId"],
                            OrderNumber = (string)r["OrderNumber"],
                            CustomerId = r["CustomerId"] as int?,
                            UserId = (int)r["UserId"],
                            OrderDate = (DateTime)r["OrderDate"],
                            Subtotal = (decimal)r["Subtotal"],
                            TaxAmount = (decimal)r["TaxAmount"],
                            DiscountAmount = (decimal)r["DiscountAmount"],
                            Total = (decimal)r["Total"],
                            PaymentMethod = (string)r["PaymentMethod"],
                            AmountPaid = (decimal)r["AmountPaid"],
                            ChangeDue = (decimal)r["ChangeDue"],
                            Status = (string)r["Status"]
                        };
                    }
                }

                const string linesSql = @"SELECT d.ProductId, p.Sku, p.Name, d.Quantity, d.UnitPrice
                                          FROM dbo.OrderDetails d
                                          JOIN dbo.Products p ON p.ProductId = d.ProductId
                                          WHERE d.OrderId = @Id
                                          ORDER BY d.OrderDetailId;";
                using (var cmd = new SqlCommand(linesSql, c))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                            o.Lines.Add(new CartLine
                            {
                                ProductId = (int)r["ProductId"],
                                Sku = (string)r["Sku"],
                                ProductName = (string)r["Name"],
                                Quantity = (int)r["Quantity"],
                                UnitPrice = (decimal)r["UnitPrice"]
                            });
                    }
                }
                return o;
            }
        }
    }
}