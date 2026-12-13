using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class CheckoutForm : Form
    {
        private readonly SalesService service;
        private readonly BindingList<CartLine> cart = new BindingList<CartLine>();
        private bool updating;

        private readonly TextBox txtCode = new TextBox();
        private readonly NumericUpDown numQty = new NumericUpDown();
        private readonly Button btnAdd = new Button();
        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblStatus = new Label();

        private readonly ComboBox cboCustomer = new ComboBox();
        private readonly ComboBox cboPayment = new ComboBox();
        private readonly NumericUpDown numDiscount = new NumericUpDown();
        private readonly NumericUpDown numTax = new NumericUpDown();
        private readonly NumericUpDown numPaid = new NumericUpDown();
        private readonly Label lblSubtotal = ValueLabel();
        private readonly Label lblTax = ValueLabel();
        private readonly Label lblTotal = ValueLabel();
        private readonly Label lblChange = ValueLabel();
        private readonly Button btnCheckout = new Button();
        private readonly Button btnPreview = new Button();
        private readonly Button btnPrint = new Button();
        private readonly User cashier;
        private ReceiptData lastReceipt;

        public CheckoutForm(User user)
        {
            service = new SalesService(user);
            cashier = user;

            Text = "New Order";
            Width = 1150;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);

            txtCode.Width = 300;
            txtCode.Font = new Font("Segoe UI", 12F);
            numQty.Minimum = 1;
            numQty.Maximum = 999;
            numQty.Value = 1;
            numQty.Width = 70;
            numQty.Font = new Font("Segoe UI", 12F);
            btnAdd.Text = "Add to cart";
            btnAdd.AutoSize = true;
            btnAdd.Margin = new Padding(16, 3, 0, 0);
            btnAdd.Click += AddClicked;
            AcceptButton = btnAdd;             

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 62, Padding = new Padding(12, 14, 12, 8), WrapContents = false };
            top.Controls.Add(new Label { Text = "Barcode / SKU", AutoSize = true, Margin = new Padding(0, 8, 8, 0) });
            top.Controls.Add(txtCode);
            top.Controls.Add(new Label { Text = "Qty", AutoSize = true, Margin = new Padding(16, 8, 8, 0) });
            top.Controls.Add(numQty);
            top.Controls.Add(btnAdd);

            // ----- cart grid -----
            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;
            AddColumn("SKU", "Sku", 110, null, false, false, true);
            AddColumn("Product", "ProductName", 250, null, false, true, true);
            AddColumn("Qty", "Quantity", 70, null, true, false, false);         
            AddColumn("Unit price", "UnitPrice", 100, "N2", true, false, true);
            AddColumn("Line total", "LineTotal", 110, "N2", true, false, true);
            grid.DataSource = cart;
            grid.CellEndEdit += QuantityEdited;
            grid.DataError += (s, e) => { e.ThrowException = false; SetStatus("Enter a whole number for the quantity."); };
            cart.ListChanged += (s, e) => UpdateTotals();

            lblStatus.AutoSize = true;
            lblStatus.ForeColor = Color.Firebrick;
            lblStatus.Margin = new Padding(16, 8, 0, 0);
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(12, 8, 12, 4) };
            bottom.Controls.Add(MakeButton("Remove line", (s, e) => RemoveSelected()));
            bottom.Controls.Add(MakeButton("Clear cart", (s, e) => cart.Clear()));
            bottom.Controls.Add(lblStatus);

            cboCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
            cboPayment.DropDownStyle = ComboBoxStyle.DropDownList;
            cboPayment.Items.AddRange(SalesService.PaymentMethods);
            cboPayment.SelectedIndex = 0;
            ConfigureMoney(numDiscount);
            ConfigureMoney(numPaid);
            numTax.DecimalPlaces = 2;
            numTax.Maximum = 100;                       
            numDiscount.ValueChanged += (s, e) => UpdateTotals();
            numTax.ValueChanged += (s, e) => UpdateTotals();
            numPaid.ValueChanged += (s, e) => UpdateTotals();
            cboPayment.SelectedIndexChanged += (s, e) => UpdateTotals();

            lblTotal.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            lblTotal.Height = 44;
            lblTotal.ForeColor = Color.SteelBlue;

            btnCheckout.Text = "CHECKOUT";
            btnCheckout.Dock = DockStyle.Top;
            btnCheckout.Height = 52;
            btnCheckout.FlatStyle = FlatStyle.Flat;
            btnCheckout.BackColor = Color.SteelBlue;
            btnCheckout.ForeColor = Color.White;
            btnCheckout.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btnCheckout.Click += CheckoutClicked;

            var side = new TableLayoutPanel { Dock = DockStyle.Right, Width = 360, Padding = new Padding(16), ColumnCount = 2, BackColor = Color.WhiteSmoke };
            side.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            side.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            int row = 0;
            AddRow(side, "Customer", cboCustomer, row++);
            AddRow(side, "Payment", cboPayment, row++);
            AddRow(side, "Discount", numDiscount, row++);
            AddRow(side, "Tax rate (%)", numTax, row++);
            AddRow(side, "Subtotal", lblSubtotal, row++);
            AddRow(side, "Tax", lblTax, row++);
            AddRow(side, "TOTAL", lblTotal, row++);
            AddRow(side, "Amount paid", numPaid, row++);
            AddRow(side, "Change due", lblChange, row++);
            side.Controls.Add(btnCheckout, 0, row);
            side.SetColumnSpan(btnCheckout, 2);
            btnPreview.Text = "Preview receipt";
            btnPreview.Dock = DockStyle.Top;
            btnPreview.Height = 34;
            btnPreview.Enabled = false;                 // enabled after a successful sale
            btnPreview.Click += (s, e) => ShowReceipt(false);
            btnPrint.Text = "Print receipt";
            btnPrint.Dock = DockStyle.Top;
            btnPrint.Height = 34;
            btnPrint.Enabled = false;
            btnPrint.Click += (s, e) => ShowReceipt(true);
            side.Controls.Add(btnPreview, 0, row + 1);
            side.SetColumnSpan(btnPreview, 2);
            side.Controls.Add(btnPrint, 0, row + 2);
            side.SetColumnSpan(btnPrint, 2);

            Controls.Add(grid);
            Controls.Add(bottom);
            Controls.Add(side);
            Controls.Add(top);

            Load += (s, e) =>
            {
                LoadCustomers();
                UpdateTotals();
                txtCode.Focus();
            };
        }

        private static Label ValueLabel()
        {
            return new Label { Dock = DockStyle.Top, Height = 26, TextAlign = ContentAlignment.MiddleRight };
        }

        private static Button MakeButton(string text, EventHandler onClick)
        {
            var b = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 8, 0) };
            b.Click += onClick;
            return b;
        }

        private static void ConfigureMoney(NumericUpDown n)
        {
            n.DecimalPlaces = 2;
            n.Maximum = 10000000M;
            n.Increment = 0.5M;
        }

        private static void AddRow(TableLayoutPanel layout, string caption, Control control, int row)
        {
            layout.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
            control.Dock = DockStyle.Top;
            layout.Controls.Add(control, 1, row);
        }

        private void AddColumn(string header, string property, int width, string format, bool right, bool fill, bool readOnly)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property, Width = width, ReadOnly = readOnly };
            if (format != null) col.DefaultCellStyle.Format = format;
            if (right) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            if (fill) col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            grid.Columns.Add(col);
        }

        private void SetStatus(string text)
        {
            lblStatus.Text = text;
        }

        private void LoadCustomers()
        {
            var list = new List<Customer> { new Customer { Id = 0, FullName = "Walk-in customer" } };
            try { list.AddRange(service.GetCustomers()); }
            catch (Exception ex) { SetStatus("Could not load customers: " + ex.Message); }

            cboCustomer.DisplayMember = "FullName";
            cboCustomer.ValueMember = "Id";
            cboCustomer.DataSource = list;
        }

        // ---------- cart ----------

        private void AddClicked(object sender, EventArgs e)
        {
            var code = txtCode.Text.Trim();
            if (code.Length == 0) return;

            try
            {
                var p = service.FindProduct(code);
                if (p == null)
                    SetStatus("No product matches \"" + code + "\".");
                else if (AddToCart(p, (int)numQty.Value))
                    SetStatus("");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not look up the product: " + ex.Message, "JomRePOS");
            }

            // ready for the next scan
            txtCode.Clear();
            numQty.Value = 1;
            txtCode.Focus();
        }

        private bool AddToCart(Product p, int qty)
        {
            var existing = cart.FirstOrDefault(l => l.ProductId == p.Id);
            var newQty = (existing == null ? 0 : existing.Quantity) + qty;

            if (newQty > p.StockQty)
            {
                SetStatus("Only " + p.StockQty + " of \"" + p.Name + "\" in stock.");
                return false;
            }

            if (existing == null)
            {
                cart.Add(new CartLine { ProductId = p.Id, Sku = p.Sku, ProductName = p.Name, Quantity = qty, UnitPrice = p.Price });
            }
            else
            {
                existing.Quantity = newQty;
                cart.ResetItem(cart.IndexOf(existing));
            }
            return true;
        }

        private void QuantityEdited(object sender, DataGridViewCellEventArgs e)
        {
            var line = grid.Rows[e.RowIndex].DataBoundItem as CartLine;
            if (line != null && line.Quantity < 1) line.Quantity = 1;
            grid.InvalidateRow(e.RowIndex);       
            UpdateTotals();
        }

        private void RemoveSelected()
        {
            var line = grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as CartLine;
            if (line != null) cart.Remove(line);
        }

        // ---------- totals ----------

        private void UpdateTotals()
        {
            if (updating) return;
            updating = true;
            try
            {
                var totals = SalesService.Calculate(cart, numDiscount.Value, numTax.Value);
                lblSubtotal.Text = totals.Subtotal.ToString("N2");
                lblTax.Text = totals.Tax.ToString("N2");
                lblTotal.Text = totals.Total.ToString("N2");

                // card and mobile payments are for the exact total
                if ((string)cboPayment.SelectedItem != "Cash")
                    numPaid.Value = Math.Min(totals.Total, numPaid.Maximum);

                var change = numPaid.Value - totals.Total;
                lblChange.Text = change >= 0 ? change.ToString("N2") : "Short by " + (-change).ToString("N2");
                lblChange.ForeColor = change >= 0 ? Color.SeaGreen : Color.Firebrick;
                btnCheckout.Enabled = cart.Count > 0;
            }
            finally
            {
                updating = false;
            }
        }
        private void ShowReceipt(bool print)
        {
            if (lastReceipt == null)
            {
                MessageBox.Show("Complete a checkout first.", "JomRePOS");
                return;
            }

            try
            {
                using (var printer = new ReceiptPrinter())
                {
                    if (print) printer.Print(lastReceipt);
                    else printer.Preview(lastReceipt);
                }
            }
            catch (Exception ex)
            {
                // a printer problem must never create or duplicate an order
                MessageBox.Show("Could not show the receipt: " + ex.Message, "JomRePOS");
            }
        }

        // ---------- checkout ----------

        private void CheckoutClicked(object sender, EventArgs e)
        {
            try
            {
                int? customerId = null;
                if (cboCustomer.SelectedValue is int && (int)cboCustomer.SelectedValue != 0)
                    customerId = (int)cboCustomer.SelectedValue;

                var order = service.Checkout(cart.ToList(), customerId, (string)cboPayment.SelectedItem,
                                             numDiscount.Value, numTax.Value, numPaid.Value); 
                // build the receipt from the saved order, so it only exists after the sale succeeded
                lastReceipt = new ReceiptService().Build(order, cashier.FullName);
                btnPreview.Enabled = true;
                btnPrint.Enabled = true;


                MessageBox.Show(
                    "Order " + order.OrderNumber + " saved.\n\nTotal: " + order.Total.ToString("N2") +
                    "\nPaid: " + order.AmountPaid.ToString("N2") +
                    "\nChange due: " + order.ChangeDue.ToString("N2"),
                    "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Information);

                cart.Clear();
                numDiscount.Value = 0;
                numPaid.Value = 0;
                SetStatus("");
                txtCode.Focus();
            }
            catch (InvalidOperationException ex)       
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not complete the sale.\n" + ex.Message, "JomRePOS");
            }
        }
    }
}