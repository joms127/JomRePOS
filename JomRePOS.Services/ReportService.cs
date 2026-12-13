using System;
using System.Collections.Generic;
using JomRePOS.Data;
using JomRePOS.Domain;

namespace JomRePOS.Services
{
    public sealed class ReportService
    {
        private readonly ReportRepository _repo = new ReportRepository();
        private readonly User _user;

        public ReportService(User user)
        {
            _user = user;
        }
        public DashboardStats Dashboard()
        {
            return _repo.Dashboard();
        }

        public List<SalesSummary> DailySales(DateTime from, DateTime to)
        {
            RequireManager();
            CheckRange(from, to);
            return _repo.DailySales(from, to);
        }

        public List<TopProductRow> TopProducts(DateTime from, DateTime to, int top)
        {
            RequireManager();
            CheckRange(from, to);
            return _repo.TopProducts(from, to, Math.Max(1, Math.Min(top, 100)));
        }

        public List<CategorySalesRow> SalesByCategory(DateTime from, DateTime to)
        {
            RequireManager();
            CheckRange(from, to);
            return _repo.SalesByCategory(from, to);
        }

        public List<Product> LowStock()
        {
            RequireManager();
            return _repo.LowStock();
        }
        private void RequireManager()
        {
            if (_user == null || _user.Role == UserRole.Cashier)
                throw new UnauthorizedAccessException("You do not have permission to view sales analytics.");
        }

        private static void CheckRange(DateTime from, DateTime to)
        {
            if (from.Date > to.Date)
                throw new InvalidOperationException("The start date must not be after the end date.");
        }
    }
}