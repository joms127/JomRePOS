using System;
using System.Drawing;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class ProductForm : Form
    {
        private readonly User currentUser;
        private readonly InventoryService service;
        private readonly TextBox txtSearch = new TextBox();
        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblHint = new Label();

        public ProductForm(User user)
        {
            currentUser = user;
            service = new InventoryService(user);

            Text = "Products";
            Width = 1000;
            Height = 600;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);

            // ----- command bar (main action on the right) -----
            var bar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 54,
                Padding = new Padding(12, 8, 12, 8),
                ColumnCount = 6,
                RowCount = 1
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            bar.Controls.Add(new Label { Text = "Search", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
            txtSearch.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            txtSearch.Margin = new Padding(6, 0, 12, 0);
            txtSearch.TextChanged += (s, e) => LoadProducts();
            bar.Controls.Add(txtSearch, 1, 0);
            bar.Controls.Add(MakeButton("Refresh", (s, e) => LoadProducts()), 2, 0);
            bar.Controls.Add(MakeButton("Edit", (s, e) => EditSelected()), 3, 0);
            bar.Controls.Add(MakeButton("Delete", (s, e) => DeleteSelected()), 4, 0);
            bar.Controls.Add(MakeButton("Add Product", (s, e) => AddProduct()), 5, 0);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;

            AddColumn("SKU", "Sku", 100, null, false, false);
            AddColumn("Barcode", "Barcode", 130, null, false, false);
            AddColumn("Name", "Name", 200, null, false, true);
            AddColumn("Category", "CategoryName", 120, null, false, false);
            AddColumn("Price", "Price", 80, "N2", true, false);
            AddColumn("Cost", "Cost", 80, "N2", true, false);
            AddColumn("Stock", "StockQty", 70, null, true, false);
            AddColumn("Reorder at", "ReorderLevel", 90, null, true, false);

            grid.CellFormatting += GridCellFormatting;
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSelected(); };

            lblHint.Dock = DockStyle.Bottom;
            lblHint.Height = 28;
            lblHint.TextAlign = ContentAlignment.MiddleLeft;
            lblHint.Padding = new Padding(12, 0, 0, 0);
            lblHint.ForeColor = Color.Gray;

            // the control added last is docked first, so the bar ends up on top
            Controls.Add(grid);
            Controls.Add(lblHint);
            Controls.Add(bar);

            Load += (s, e) => LoadProducts();
        }

        private static Button MakeButton(string text, EventHandler onClick)
        {
            var b = new Button { Text = text, AutoSize = true, Height = 30, Anchor = AnchorStyles.None, Margin = new Padding(4, 0, 4, 0) };
            b.Click += onClick;
            return b;
        }

        private void AddColumn(string header, string property, int width, string format, bool right, bool fill)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property, Width = width };
            if (format != null) col.DefaultCellStyle.Format = format;
            if (right) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            if (fill) col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            grid.Columns.Add(col);
        }

        // Rows at or below their reorder level are shown in red.
        private void GridCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var p = grid.Rows[e.RowIndex].DataBoundItem as Product;
            if (p != null && p.StockQty <= p.ReorderLevel)
            {
                e.CellStyle.BackColor = Color.MistyRose;
                e.CellStyle.ForeColor = Color.Firebrick;
            }
        }

        private Product SelectedProduct()
        {
            return grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as Product;
        }

        private void LoadProducts()
        {
            try
            {
                var list = service.Search(txtSearch.Text);
                grid.DataSource = list;
                lblHint.Text = list.Count + " product(s). Red rows are at or below their reorder level.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load products: " + ex.Message, "JomRePOS");
            }
        }

        private void AddProduct()
        {
            using (var f = new ProductEditorForm(currentUser, null))
                if (f.ShowDialog(this) == DialogResult.OK) LoadProducts();
        }

        private void EditSelected()
        {
            var p = SelectedProduct();
            if (p == null)
            {
                MessageBox.Show("Select a product first.", "JomRePOS");
                return;
            }

            try
            {
                var full = service.GetById(p.Id);      
                if (full == null) { LoadProducts(); return; }

                using (var f = new ProductEditorForm(currentUser, full))
                    if (f.ShowDialog(this) == DialogResult.OK) LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open the product: " + ex.Message, "JomRePOS");
            }
        }

        private void DeleteSelected()
        {
            var p = SelectedProduct();
            if (p == null)
            {
                MessageBox.Show("Select a product first.", "JomRePOS");
                return;
            }

            var answer = MessageBox.Show(
                "Remove \"" + p.Name + "\" from the product list?\nPast sales are kept.",
                "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            try
            {
                service.Delete(p.Id);
                LoadProducts();
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not remove the product: " + ex.Message, "JomRePOS");
            }
        }
    }
}