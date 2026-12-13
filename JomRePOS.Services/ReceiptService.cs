using System;
using System.Configuration;
using JomRePOS.Domain;

namespace JomRePOS.Services
{
    public interface IReceiptPrinter
    {
        void Print(ReceiptData receipt);
        void Preview(ReceiptData receipt);
    }

    public sealed class ReceiptService
    {
        // Builds the receipt from an order that is already saved in the database.
        public ReceiptData Build(Order order, string cashierName)
        {
            if (order == null) throw new ArgumentNullException("order");

            var receipt = new ReceiptData
            {
                BusinessName = Setting("BusinessName", "JomRePOS"),
                Address = Setting("BusinessAddress", ""),
                Phone = Setting("BusinessPhone", ""),
                OrderNumber = order.OrderNumber,
                Date = order.OrderDate,
                CashierName = cashierName,
                Subtotal = order.Subtotal,
                Tax = order.TaxAmount,
                Discount = order.DiscountAmount,
                Total = order.Total,
                PaymentMethod = (order.PaymentMethod ?? "").ToUpperInvariant(),
                AmountTendered = order.AmountPaid,
                Change = order.ChangeDue
            };

            foreach (var line in order.Lines)
            {
                receipt.Lines.Add(new ReceiptLine
                {
                    ProductName = line.ProductName,
                    Quantity = line.Quantity,
                    Amount = line.LineTotal
                });
            }
            return receipt;
        }

        private static string Setting(string key, string fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }
    }
}