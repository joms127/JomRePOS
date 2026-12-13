using System;
using System.Drawing;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class MainForm : Form
    {
        private readonly User currentUser;
        private readonly Label lblSales = new Label();
        private readonly Label lblOrders = new Label();
        private readonly Label lblLowStock = new Label();
        private readonly Label lblProducts = new Label();

        public MainForm(User user)
        {
            currentUser = user;
            Text = "JomRePOS | " + user.FullName + " (" + user.RoleName + ")";
            WindowState = FormWindowState.Maximized;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.WhiteSmoke;

            // ----- navigation menu -----
            var menu = new MenuStrip();

            var inventory = new ToolStripMenuItem("Inventory");
            var products = new ToolStripMenuItem("Products");
            products.Click += (s, e) =>
            {
                using (var f = new ProductForm(currentUser))
                    f.ShowDialog(this);
                RefreshStats();    
            };
            inventory.DropDownItems.Add(products);

            var sales = new ToolStripMenuItem("Sales");
            var newOrder = new ToolStripMenuItem("New Order");
            newOrder.Click += (s, e) =>
            {
                using (var f = new CheckoutForm(currentUser))
                    f.ShowDialog(this);
                RefreshStats();    
            };
            sales.DropDownItems.Add(newOrder);

            var analytics = new ToolStripMenuItem("Sales Analytics");
            analytics.Click += (s, e) =>
            {
                using (var f = new AnalyticsForm(currentUser))
                    f.ShowDialog(this);
            };
            if (user.Role != UserRole.Cashier)     
                sales.DropDownItems.Add(analytics);

            if (user.Role != UserRole.Cashier)
                menu.Items.Add(inventory);
            menu.Items.Add(sales);

            if (user.Role == UserRole.Admin)
            {
                var admin = new ToolStripMenuItem("Administration");
                var users = new ToolStripMenuItem("Users");
                users.Click += (s, e) =>
                {
                    using (var f = new UserAdminForm(currentUser))
                        f.ShowDialog(this);
                };
                admin.DropDownItems.Add(users);
                menu.Items.Add(admin);
            }

            var logout = new ToolStripMenuItem("Log out");
            logout.Click += (s, e) => Close();
            menu.Items.Add(logout);
            MainMenuStrip = menu;

            var heading = new Label
            {
                Text = "Welcome, " + user.FullName,
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                AutoSize = false,
                Height = 60,
                Dock = DockStyle.Top,
                Padding = new Padding(24, 16, 0, 0)
            };

            var cards = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 150,
                Padding = new Padding(14),
                ColumnCount = 4,
                RowCount = 1
            };
            for (int i = 0; i < 4; i++)
                cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            cards.Controls.Add(MakeCard("Today's Sales", lblSales, Color.SeaGreen), 0, 0);
            cards.Controls.Add(MakeCard("Orders Today", lblOrders, Color.SteelBlue), 1, 0);
            cards.Controls.Add(MakeCard("Low Stock Items", lblLowStock, Color.Firebrick), 2, 0);
            cards.Controls.Add(MakeCard("Active Products", lblProducts, Color.DimGray), 3, 0);

            Controls.Add(cards);
            Controls.Add(heading);
            Controls.Add(menu);

            Load += (s, e) => RefreshStats();
        }

        private static Panel MakeCard(string caption, Label value, Color color)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(10) };

            var cap = new Label
            {
                Text = caption,
                AutoSize = true,
                ForeColor = Color.Gray,
                Font = new Font("Segoe UI", 10F),
                Location = new Point(16, 14)
            };

            value.Text = "0";
            value.AutoSize = true;
            value.ForeColor = color;
            value.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            value.Location = new Point(14, 44);

            panel.Controls.Add(cap);
            panel.Controls.Add(value);
            return panel;
        }

        private void RefreshStats()
        {
            try
            {
                var s = new ReportService(currentUser).Dashboard();
                lblSales.Text = s.TodaySales.ToString("N2");
                lblOrders.Text = s.TodayOrders.ToString();
                lblLowStock.Text = s.LowStockCount.ToString();
                lblProducts.Text = s.ActiveProducts.ToString();
            }
            catch (Exception ex)
            {
                // TEMPORARY while we build: show the real error.
                MessageBox.Show("Could not load the dashboard: " + ex.Message, "JomRePOS");
            }
        }
    }
}