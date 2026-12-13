using System;
using System.Collections.Generic;

namespace JomRePOS.Domain
{
    public enum UserRole { Admin = 1, Manager = 2, Cashier = 3 }

    public sealed class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public UserRole Role { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class Category
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }

    public sealed class Product
    {
        public int Id { get; set; }
        public string Sku { get; set; }
        public string Barcode { get; set; }
        public string Name { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
        public int StockQty { get; set; }
        public int ReorderLevel { get; set; }
        public byte[] Image { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class Customer
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
    }

    public sealed class CartLine
    {
        public int ProductId { get; set; }
        public string Sku { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get { return Quantity * UnitPrice; } }
    }

    public sealed class Order
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public int? CustomerId { get; set; }
        public int UserId { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; }   // Cash, Card or Mobile
        public decimal AmountPaid { get; set; }
        public decimal ChangeDue { get; set; }
        public string Status { get; set; }          // Completed or Voided
        public List<CartLine> Lines { get; } = new List<CartLine>();
    }

    // ----- report rows -----
    public sealed class SalesSummary { public DateTime SaleDate { get; set; } public int OrderCount { get; set; } public decimal Revenue { get; set; } }
    public sealed class TopProductRow { public string ProductName { get; set; } public int QtySold { get; set; } public decimal Revenue { get; set; } }
    public sealed class CategorySalesRow { public string CategoryName { get; set; } public decimal Revenue { get; set; } }
    public sealed class DashboardStats { public decimal TodaySales { get; set; } public int TodayOrders { get; set; } public int LowStockCount { get; set; } public int ActiveProducts { get; set; } }

    // ----- receipt (used later for printing) -----
    public sealed class ReceiptLine
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal Amount { get; set; }
    }

    public sealed class ReceiptData
    {
        public string BusinessName { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public string OrderNumber { get; set; }
        public DateTime Date { get; set; }
        public string CashierName { get; set; }
        public List<ReceiptLine> Lines { get; } = new List<ReceiptLine>();
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; }
        public decimal AmountTendered { get; set; }
        public decimal Change { get; set; }
    }
}