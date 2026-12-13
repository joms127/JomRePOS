using System;
using System.Drawing;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class UserEditorForm : Form
    {
        private readonly UserAccount account;            // null when adding
        private readonly UserAdminService service;

        private readonly TextBox txtUsername = new TextBox();
        private readonly TextBox txtFullName = new TextBox();
        private readonly ComboBox cboRole = new ComboBox();
        private readonly CheckBox chkActive = new CheckBox();
        private readonly TextBox txtPassword = new TextBox();
        private readonly TextBox txtConfirm = new TextBox();
        private readonly Button btnSave = new Button();
        private readonly Button btnCancel = new Button();

        public UserEditorForm(User admin, UserAccount existing)
        {
            account = existing;
            service = new UserAdminService(admin);

            Text = existing == null ? "Add User" : "Edit User";
            Width = 440;
            Height = existing == null ? 420 : 330;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);

            txtUsername.MaxLength = 50;
            txtFullName.MaxLength = 100;
            txtPassword.MaxLength = 100;
            txtConfirm.MaxLength = 100;
            txtPassword.UseSystemPasswordChar = true;
            txtConfirm.UseSystemPasswordChar = true;
            cboRole.DropDownStyle = ComboBoxStyle.DropDownList;
            chkActive.Text = "Account is active";

            btnSave.Text = "Save";
            btnSave.AutoSize = true;
            btnSave.Click += SaveClicked;
            btnCancel.Text = "Cancel";
            btnCancel.AutoSize = true;
            btnCancel.DialogResult = DialogResult.Cancel;
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            int row = 0;
            AddRow(layout, "Username *", txtUsername, row++);
            AddRow(layout, "Full name *", txtFullName, row++);
            AddRow(layout, "Role *", cboRole, row++);

            if (existing == null)
            {
                AddRow(layout, "Password *", txtPassword, row++);
                AddRow(layout, "Confirm password *", txtConfirm, row++);
                var hint = new Label
                {
                    Text = "At least 8 characters, with a letter and a number.",
                    ForeColor = Color.Gray,
                    AutoSize = true
                };
                layout.Controls.Add(hint, 1, row++);
            }
            else
            {
                AddRow(layout, "Status", chkActive, row++);
            }

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, AutoSize = true };
            buttons.Controls.Add(btnSave);              // the main action sits on the right
            buttons.Controls.Add(btnCancel);
            layout.Controls.Add(buttons, 0, row);
            layout.SetColumnSpan(buttons, 2);

            Controls.Add(layout);
            Load += (s, e) => LoadData();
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
                cboRole.DisplayMember = "Name";
                cboRole.ValueMember = "Id";
                cboRole.DataSource = service.GetRoles();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load roles: " + ex.Message, "JomRePOS");
                Close();
                return;
            }

            if (account == null)
            {
                cboRole.SelectedValue = (int)UserRole.Cashier;     // least privilege by default
                return;
            }

            txtUsername.Text = account.Username;
            txtUsername.ReadOnly = true;                           // a username cannot be changed
            txtFullName.Text = account.FullName;
            cboRole.SelectedValue = account.RoleId;
            chkActive.Checked = account.IsActive;
        }

        private void SaveClicked(object sender, EventArgs e)
        {
            var roleId = cboRole.SelectedValue is int ? (int)cboRole.SelectedValue : 0;

            try
            {
                if (account == null)
                {
                    if (txtPassword.Text != txtConfirm.Text)
                    {
                        MessageBox.Show("The two passwords do not match.", "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    service.Create(txtUsername.Text, txtFullName.Text, roleId, txtPassword.Text);
                }
                else
                {
                    service.Update(account.Id, txtFullName.Text, roleId, chkActive.Checked);
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (InvalidOperationException ex)         // validation and rule messages
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(ex.Message, "JomRePOS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save the user.\n" + ex.Message, "JomRePOS");
            }
        }
    }
}