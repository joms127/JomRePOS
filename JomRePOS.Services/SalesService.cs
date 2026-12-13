using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using JomRePOS.Data;
using JomRePOS.Domain;

namespace JomRePOS.Services
{
    public sealed class OrderTotals
    {
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal Total { get; set; }
    }

    public sealed class SalesService
    {
        public static readonly string[] PaymentMethods = { "Cash", "Card", "Mobile" };

        private readonly ProductRepository _products = new ProductRepository();
        private readonly CustomerRepository _customers = new CustomerRepository();
        private readonly OrderRepository _orders = new OrderRepository();
        private readonly User _user;

        public SalesService(User user)
        {
            _user = user;
        }

        public Product FindProduct(string code)
        {
            code = (code ?? "").Trim();
            return code.Length == 0 ? null : _products.FindByCode(code);
        }

        public List<Customer> GetCustomers() { return _customers.GetAll(); }

        public static OrderTotals Calculate(IEnumerable<CartLine> lines, decimal discount, decimal taxRate)
        {
            var subtotal = lines.Sum(l => l.LineTotal);
            var d = Math.Min(Math.Max(discount, 0m), subtotal);
            var tax = Math.Round((subtotal - d) * taxRate / 100m, 2, MidpointRounding.AwayFromZero);
            return new OrderTotals { Subtotal = subtotal, Discount = d, Tax = tax, Total = subtotal - d + tax };
        }

        public Order Checkout(IList<CartLine> lines, int? customerId, string paymentMethod,
                              decimal discount, decimal taxRate, decimal amountPaid)
        {
            if (_user == null)
                throw new UnauthorizedAccessException("Sign in to make a sale.");
            if (lines == null || lines.Count == 0)
                throw new InvalidOperationException("The cart is empty.");
            if (lines.Any(l => l.Quantity <= 0))
                throw new InvalidOperationException("Every quantity must be at least 1.");
            if (Array.IndexOf(PaymentMethods, paymentMethod) < 0)
                throw new InvalidOperationException("Choose a payment method.");
            if (taxRate < 0 || taxRate > 100)
                throw new InvalidOperationException("Tax rate must be between 0 and 100.");

            var subtotal = lines.Sum(l => l.LineTotal);
            if (discount < 0 || discount > subtotal)
                throw new InvalidOperationException("Discount must be between 0 and the subtotal.");

            var totals = Calculate(lines, discount, taxRate);
            if (amountPaid < totals.Total)
                throw new InvalidOperationException("Amount paid is less than the total.");

            int orderId;
            try
            {
                orderId = _orders.Create(_user.Id, customerId, paymentMethod, discount, taxRate, amountPaid, lines);
            }
            catch (SqlException ex) when (ex.Number >= 50020 && ex.Number <= 50025)
            {
                // The database's own rule messages, e.g. "Insufficient stock for Cola 330ml Can (available: 3)."
                throw new InvalidOperationException(ex.Message);
            }

            return _orders.GetById(orderId);
        }
    }
}