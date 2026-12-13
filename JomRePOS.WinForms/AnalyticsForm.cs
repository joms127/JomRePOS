using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class AnalyticsForm : Form
    {
        private readonly ReportService service;
        private readonly DateTimePicker dtFrom = new DateTimePicker();
        private readonly DateTimePicker dtTo = new DateTimePicker();
        private readonly Label lblRevenue = new Label();
        private readonly Label lblOrders = new Label();
        private readonly Label lblAverage = new Label();
        private readonly TabControl tabs = new TabControl();
        private readonly DataGridView gridDaily = MakeGrid();
        private readonly DataGridView gridTop = MakeGrid();
        private readonly DataGridView gridCategory = MakeGrid();
        private readonly DataGridView gridLow = MakeGrid();

        public AnalyticsForm(User user)
        {
            service = new ReportService(user);

            Text = "Sales Analytics";
            Width = 1000;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);

            dtFrom.Format = DateTimePickerFormat.Short;
            dtTo.Format = DateTimePickerFormat.Short;
            dtFrom.Width = 110;
            dtTo.Width = 110;
            dtFrom.Value = DateTime.Today.AddDays(-29);  
            dtTo.Value = DateTime.Today;

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(12, 10, 12, 6), WrapContents = false };
            bar.Controls.Add(new Label { Text = "From", AutoSize = true, Margin = new Padding(0, 7, 6, 0) });
            bar.Controls.Add(dtFrom);
            bar.Controls.Add(new Label { Text = "To", AutoSize = true, Margin = new Padding(16, 7, 6, 0) });
            bar.Controls.Add(dtTo);
            bar.Controls.Add(MakeButton("Run report", (s, e) => RunReport(), 16));
            bar.Controls.Add(MakeButton("Export CSV", (s, e) => ExportCsv(), 8));

            // ----- summary cards -----
            var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 110, Padding = new Padding(8, 4, 8, 4) };
            cards.Controls.Add(MakeCard("Revenue", lblRevenue, Color.SeaGreen));
            cards.Controls.Add(MakeCard("Orders", lblOrders, Color.SteelBlue));
            cards.Controls.Add(MakeCard("Average order", lblAverage, Color.DimGray));

            // ----- grids -----
            AddColumn(gridDaily, "Date", "SaleDate", 140, "yyyy-MM-dd", false, false);
            AddColumn(gridDaily, "Orders", "OrderCount", 100, null, true, false);
            AddColumn(gridDaily, "Revenue", "Revenue", 140, "N2", true, false);

            AddColumn(gridTop, "Product", "ProductName", 260, null, false, false);
            AddColumn(gridTop, "Qty sold", "QtySold", 100, null, true, false);
            AddColumn(gridTop, "Revenue", "Revenue", 140, "N2", true, false);

            AddColumn(gridCategory, "Category", "CategoryName", 260, null, false, false);
            AddColumn(gridCategory, "Revenue", "Revenue", 140, "N2", true, false);

            AddColumn(gridLow, "SKU", "Sku", 120, null, false, false);
            AddColumn(gridLow, "Product", "Name", 260, null, false, false);
            AddColumn(gridLow, "Stock", "StockQty", 80, null, true, false);
            AddColumn(gridLow, "Reorder at", "ReorderLevel", 100, null, true, true);
            gridLow.DefaultCellStyle.ForeColor = Color.Firebrick;    // every row here needs restocking

            AddTab("Daily Sales", gridDaily);
            AddTab("Top Products", gridTop);
            AddTab("By Category", gridCategory);
            AddTab("Low Stock", gridLow);
            tabs.Dock = DockStyle.Fill;

            // the control added last is docked first, so the bar ends up on top
            Controls.Add(tabs);
            Controls.Add(cards);
            Controls.Add(bar);

            Load += (s, e) => RunReport();
        }

        private static DataGridView MakeGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White
            };
        }

        private static void AddColumn(DataGridView grid, string header, string property, int width, string format, bool right, bool fill)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property, Width = width };
            if (format != null) col.DefaultCellStyle.Format = format;
            if (right) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            if (fill) col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            grid.Columns.Add(col);
        }

        private void AddTab(string title, DataGridView grid)
        {
            var page = new TabPage(title);
            page.Controls.Add(grid);
            tabs.TabPages.Add(page);
        }

        private static Button MakeButton(string text, EventHandler onClick, int leftMargin)
        {
            var b = new Button { Text = text, AutoSize = true, Margin = new Padding(leftMargin, 2, 0, 0) };
            b.Click += onClick;
            return b;
        }

        private static Panel MakeCard(string caption, Label value, Color color)
        {
            var panel = new Panel { Size = new Size(230, 90), BackColor = Color.White, Margin = new Padding(8) };
            var cap = new Label { Text = caption, AutoSize = true, ForeColor = Color.Gray, Font = new Font("Segoe UI", 10F), Location = new Point(14, 10) };
            value.Text = "0";
            value.AutoSize = true;
            value.ForeColor = color;
            value.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            value.Location = new Point(12, 34);
            panel.Controls.Add(cap);
            panel.Controls.Add(value);
            return panel;
        }

        // ---------- report ----------

        private void RunReport()
        {
            var from = dtFrom.Value.Date;
            var to = dtTo.Value.Date;

            try
            {
                var daily = service.DailySales(from, to);
                gridDaily.DataSource = daily;
                gridTop.DataSource = service.TopProducts(from, to, 10);
                gridCategory.DataSource = service.SalesByCategory(from, to);
                gridLow.DataSource = service.LowStock();

                var revenue = daily.Sum(d => d.Revenue);
                var orders = daily.Sum(d => d.OrderCount);
                lblRevenue.Text = revenue.ToString("N2");
                lblOrders.Text = orders.ToString();
                lblAverage.Text = (orders == 0 ? 0m : revenue / orders).ToString("N2");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load the report: " + ex.Message, "JomRePOS");
            }
        }

        private void ExportCsv()
        {
            var grid = (DataGridView)tabs.SelectedTab.Controls[0];
            if (grid.Rows.Count == 0)
            {
                MessageBox.Show("There is nothing to export on this tab.", "JomRePOS");
                return;
            }

            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV file (*.csv)|*.csv",
                FileName = tabs.SelectedTab.Text.Replace(" ", "") + "_" + DateTime.Now.ToString("yyyyMMdd") + ".csv"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine(string.Join(",", grid.Columns.Cast<DataGridViewColumn>().Select(c => Csv(c.HeaderText))));
                    foreach (DataGridViewRow row in grid.Rows)
                        sb.AppendLine(string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(c => Csv(CellText(c.Value)))));

                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); 
                    MessageBox.Show("Saved to " + dlg.FileName, "JomRePOS");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not save the file: " + ex.Message, "JomRePOS");
                }
            }
        }

        private static string CellText(object value)
        {
            if (value == null) return "";
            if (value is DateTime) return ((DateTime)value).ToString("yyyy-MM-dd");
            var f = value as IFormattable;
            return f != null ? f.ToString(null, CultureInfo.InvariantCulture) : value.ToString();
        }

        private static string Csv(string text)
        {
            text = text ?? "";
    
            if (text.Length > 0 && "=+@\t\r".IndexOf(text[0]) >= 0) text = "'" + text;
            if (text.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                text = "\"" + text.Replace("\"", "\"\"") + "\"";
            return text;
        }
    }
}