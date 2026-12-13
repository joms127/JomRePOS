using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using JomRePOS.Data;
using JomRePOS.Domain;

namespace JomRePOS.Services
{
    public sealed class InventoryService
    {
        private readonly ProductRepository _repo = new ProductRepository();
        private readonly User _user;

        public InventoryService(User user)
        {
            _user = user;
        }

        public List<Product> Search(string search) { return _repo.Search(search); }
        public Product GetById(int id) { return _repo.GetById(id); }
        public List<Category> GetCategories() { return _repo.GetCategories(); }

        // Returns the product id.
        public int Save(Product p, bool changeImage)
        {
            RequireManager();
            Validate(p);

            p.Sku = p.Sku.Trim();
            p.Name = p.Name.Trim();
            p.Barcode = string.IsNullOrWhiteSpace(p.Barcode) ? null : p.Barcode.Trim();

            try
            {
                if (p.Id == 0) return _repo.Insert(p, _user.Id);
                _repo.Update(p, changeImage);
                return p.Id;
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new InvalidOperationException("That SKU or barcode is already used by another product.");
            }
        }

        public void Delete(int productId)
        {
            RequireManager();
            _repo.Delete(productId);
        }
        private void RequireManager()
        {
            if (_user == null || _user.Role == UserRole.Cashier)
                throw new UnauthorizedAccessException("You do not have permission to manage products.");
        }

        private static void Validate(Product p)
        {
            if (string.IsNullOrWhiteSpace(p.Sku))
                throw new InvalidOperationException("SKU is required.");
            if (p.Sku.Trim().Length > 30)
                throw new InvalidOperationException("SKU can be at most 30 characters.");
            if (string.IsNullOrWhiteSpace(p.Name))
                throw new InvalidOperationException("Product name is required.");
            if (p.Name.Trim().Length > 150)
                throw new InvalidOperationException("Product name can be at most 150 characters.");
            if (!string.IsNullOrWhiteSpace(p.Barcode) && p.Barcode.Trim().Length > 50)
                throw new InvalidOperationException("Barcode can be at most 50 characters.");
            if (p.CategoryId <= 0)
                throw new InvalidOperationException("Choose a category.");
            if (p.Price < 0 || p.Cost < 0)
                throw new InvalidOperationException("Price and cost cannot be negative.");
            if (p.StockQty < 0 || p.ReorderLevel < 0)
                throw new InvalidOperationException("Stock and reorder level cannot be negative.");
        }
    }
}