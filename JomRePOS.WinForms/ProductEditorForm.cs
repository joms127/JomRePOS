using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class ProductEditorForm : Form
    {
        private const int MaxImageBytes = 1024 * 1024;   // 1 MB

        private readonly Product product;                // null when adding a new product
        private readonly InventoryService service;

        private readonly TextBox txtSku = new TextBox();
        private readonly TextBox txtBarcode = new TextBox();
        private readonly TextBox txtName = new TextBox();
        private readonly ComboBox cboCategory = new ComboBox();
        private readonly NumericUpDown numPrice = new NumericUpDown();
        private readonly NumericUpDown numCost = new NumericUpDown();
        private readonly NumericUpDown numStock = new NumericUpDown();
        private readonly NumericUpDown numReorder = new NumericUpDown();
        private readonly CheckBox chkActive = new CheckBox();
        private readonly PictureBox picImage = new PictureBox();
        private readonly Button btnBrowse = new Button();
        private readonly Button btnClearImage = new Button();
        private readonly Button btnSave = new Button();
        private readonly Button btnCancel = new Button();

        private byte[] imageBytes;
        private bool imageChanged;

        public ProductEditorForm(User user, Product existing)
        {
            product = existing;
            service = new InventoryService(user);

            Text = existing == null ? "Add Product" : "Edit Product";
            Width = 500;
            Height = 690;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);

            // limits match the database column sizes
            txtSku.MaxLength = 30;
            txtBarcode.MaxLength = 50;
            txtName.MaxLength = 150;
            cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            ConfigureMoney(numPrice);
            ConfigureMoney(numCost);
            numStock.Maximum = 1000000;
            numReorder.Maximum = 100000;
            numReorder.Value = 5;
            chkActive.Text = "Product is active";

            picImage.Width = 110;
            picImage.Height = 110;
            picImage.BorderStyle = BorderStyle.FixedSingle;
            picImage.SizeMode = PictureBoxSizeMode.Zoom;

            btnBrowse.Text = "Choose image...";
            btnBrowse.AutoSize = true;
            btnBrowse.Click += BrowseClicked;
            btnClearImage.Text = "Remove image";
            btnClearImage.AutoSize = true;
            btnClearImage.Click += (s, e) => { imageBytes = null; imageChanged = true; ShowImage(null); };

            btnSave.Text = "Save";
            btnSave.AutoSize = true;
            btnSave.Click += SaveClicked;
            btnCancel.Text = "Cancel";
            btnCancel.AutoSize = true;
            btnCancel.DialogResult = DialogResult.Cancel;
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            // ----- layout -----
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24),
                ColumnCount = 2
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            int row = 0;
            AddRow(layout, "SKU *", txtSku, row++);
            AddRow(layout, "Barcode", txtBarcode, row++);
            AddRow(layout, "Name *", txtName, row++);
            AddRow(layout, "Category *", cboCategory, row++);
            AddRow(layout, "Price *", numPrice, row++);
            AddRow(layout, "Cost *", numCost, row++);
            AddRow(layout, "Stock", numStock, row++);
            AddRow(layout, "Reorder level", numReorder, row++);
            AddRow(layout, "Status", chkActive, row++);

            var imgButtons = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
            imgButtons.Controls.Add(btnBrowse);
            imgButtons.Controls.Add(btnClearImage);
            var imageRow = new FlowLayoutPanel { AutoSize = true };
            imageRow.Controls.Add(picImage);
            imageRow.Controls.Add(imgButtons);
            AddRow(layout, "Image", imageRow, row++);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, AutoSize = true };
            buttons.Controls.Add(btnSave);     // the main action sits on the right
            buttons.Controls.Add(btnCancel);
            layout.Controls.Add(buttons, 0, row);
            layout.SetColumnSpan(buttons, 2);

            Controls.Add(layout);

            Load += (s, e) => LoadData();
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

        private void LoadData()
        {
            try
            {
                cboCategory.DisplayMember = "Name";
                cboCategory.ValueMember = "Id";
                cboCategory.DataSource = service.GetCategories();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load categories: " + ex.Message, "JomRePOS");
                Close();
                return;
            }

            if (product == null)
            {
                chkActive.Checked = true;
                chkActive.Enabled = false;      // new products are always active
                return;
            }

            txtSku.Text = product.Sku;
            txtBarcode.Text = product.Barcode;
            txtName.Text = product.Name;
            cboCategory.SelectedValue = product.CategoryId;
            numPrice.Value = product.Price;
            numCost.Value = product.Cost;
            numStock.Value = product.StockQty;
            numStock.Enabled = false;           // stock changes go through Adjust Stock so they are logged
            numReorder.Value = product.ReorderLevel;
            chkActive.Checked = product.IsActive;
            imageBytes = product.Image;
            ShowImage(imageBytes);
        }

        private void ShowImage(byte[] bytes)
        {
            // build the new image first, so an invalid file throws before we touch the old one
            Image img = bytes == null ? null : Image.FromStream(new MemoryStream(bytes));
            if (picImage.Image != null) picImage.Image.Dispose();
            picImage.Image = img;
        }

        private void BrowseClicked(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "Choose a product image",
                Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                if (new FileInfo(dlg.FileName).Length > MaxImageBytes)
                {
                    MessageBox.Show("Please choose an image smaller than 1 MB.", "JomRePOS");
                    return;
                }

                try
                {
                    var bytes = File.ReadAllBytes(dlg.FileName);
                    ShowImage(bytes);            // throws if the file is not a real image
                    imageBytes = bytes;
                    imageChanged = true;
                }
                catch (Exception)
                {
                    MessageBox.Show("That file is not a valid image.", "JomRePOS");
                }
            }
        }

        private void SaveClicked(object sender, EventArgs e)
        {
            var p = new Product
            {
                Id = product == null ? 0 : product.Id,
                Sku = txtSku.Text,
                Barcode = txtBarcode.Text,
                Name = txtName.Text,
                CategoryId = cboCategory.SelectedValue == null ? 0 : (int)cboCategory.SelectedValue,
                Price = numPrice.Value,
                Cost = numCost.Value,
                StockQty = (int)numStock.Value,
                ReorderLevel = (int)numReorder.Value,
                IsActive = chkActive.Checked,
                Image = imageBytes
            };

            try
            {
                service.Save(p, imageChanged);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (InvalidOperationException ex)       // validation and duplicate SKU/barcode
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save the product.\n" + ex.Message, "JomRePOS");
            }
        }
    }
}