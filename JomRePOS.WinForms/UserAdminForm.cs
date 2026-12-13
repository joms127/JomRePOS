using System;
using System.Drawing;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class UserAdminForm : Form
    {
        private readonly User currentUser;
        private readonly UserAdminService service;
        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblHint = new Label();

        public UserAdminForm(User admin)
        {
            currentUser = admin;
            service = new UserAdminService(admin);

            Text = "User Administration";
            Width = 900;
            Height = 560;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);

            var bar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 54,
                Padding = new Padding(12, 8, 12, 8),
                ColumnCount = 5,
                RowCount = 1
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            bar.Controls.Add(new Label { Text = "Users", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 12F, FontStyle.Bold) }, 0, 0);
            bar.Controls.Add(MakeButton("Refresh", (s, e) => LoadUsers()), 1, 0);
            bar.Controls.Add(MakeButton("Edit", (s, e) => EditSelected()), 2, 0);
            bar.Controls.Add(MakeButton("Reset password", (s, e) => ResetSelected()), 3, 0);
            bar.Controls.Add(MakeButton("Add User", (s, e) => AddUser()), 4, 0);

            // ----- grid -----
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;

            AddColumn("Username", "Username", 140, null);
            AddColumn("Full name", "FullName", 220, null);
            AddColumn("Role", "RoleName", 100, null);
            grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Active", DataPropertyName = "IsActive", Width = 60 });
            AddColumn("Created", "CreatedAt", 100, "yyyy-MM-dd");
            AddColumn("Last login", "LastLoginAt", 150, "yyyy-MM-dd HH:mm");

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

            Load += (s, e) => LoadUsers();
        }

        private static Button MakeButton(string text, EventHandler onClick)
        {
            var b = new Button { Text = text, AutoSize = true, Height = 30, Anchor = AnchorStyles.None, Margin = new Padding(4, 0, 4, 0) };
            b.Click += onClick;
            return b;
        }

        private void AddColumn(string header, string property, int width, string format)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = property, Width = width };
            if (format != null) col.DefaultCellStyle.Format = format;
            grid.Columns.Add(col);
        }

        // Deactivated accounts are shown in grey.
        private void GridCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var u = grid.Rows[e.RowIndex].DataBoundItem as UserAccount;
            if (u != null && !u.IsActive)
                e.CellStyle.ForeColor = Color.Gray;
        }

        private UserAccount SelectedUser()
        {
            return grid.CurrentRow == null ? null : grid.CurrentRow.DataBoundItem as UserAccount;
        }

        private void LoadUsers()
        {
            try
            {
                var list = service.GetUsers();
                grid.DataSource = list;
                lblHint.Text = list.Count + " user(s). Grey rows are deactivated accounts and cannot sign in.";
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load users: " + ex.Message, "JomRePOS");
            }
        }

        private void AddUser()
        {
            using (var f = new UserEditorForm(currentUser, null))
                if (f.ShowDialog(this) == DialogResult.OK) LoadUsers();
        }

        private void EditSelected()
        {
            var u = SelectedUser();
            if (u == null) { MessageBox.Show("Select a user first.", "JomRePOS"); return; }

            using (var f = new UserEditorForm(currentUser, u))
                if (f.ShowDialog(this) == DialogResult.OK) LoadUsers();
        }

        private void ResetSelected()
        {
            var u = SelectedUser();
            if (u == null) { MessageBox.Show("Select a user first.", "JomRePOS"); return; }

            using (var f = new ResetPasswordForm(currentUser, u))
                f.ShowDialog(this);
        }
    }
}