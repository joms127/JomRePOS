using System;
using System.Drawing;
using System.Windows.Forms;
using JomRePOS.Domain;
using JomRePOS.Services;

namespace JomRePOS.WinForms
{
    public sealed class LoginForm : Form
    {
        private readonly TextBox txtUsername = new TextBox();
        private readonly TextBox txtPassword = new TextBox();
        private readonly Button btnLogin = new Button();
        private readonly Label lblStatus = new Label();

        public LoginForm()
        {
            Text = "JomRePOS - Login";
            Width = 430;
            Height = 280;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(32),
                ColumnCount = 2,
                RowCount = 4
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            txtPassword.UseSystemPasswordChar = true;
            btnLogin.Text = "Sign in";
            btnLogin.AutoSize = true;
            btnLogin.Click += LoginClicked;
            AcceptButton = btnLogin;   // pressing Enter clicks Sign in

            AddRow(layout, "Username", txtUsername, 0);
            AddRow(layout, "Password", txtPassword, 1);
            layout.Controls.Add(btnLogin, 1, 2);

            lblStatus.ForeColor = Color.Firebrick;
            lblStatus.AutoSize = true;
            layout.Controls.Add(lblStatus, 0, 3);
            layout.SetColumnSpan(lblStatus, 2);

            Controls.Add(layout);
        }

        private static void AddRow(TableLayoutPanel layout, string caption, Control control, int row)
        {
            layout.Controls.Add(new Label { Text = caption, AutoSize = true }, 0, row);
            control.Dock = DockStyle.Top;
            layout.Controls.Add(control, 1, row);
        }

        private void LoginClicked(object sender, EventArgs e)
        {
            var username = txtUsername.Text.Trim();
            if (username.Length == 0 || txtPassword.Text.Length == 0)
            {
                lblStatus.Text = "Enter your username and password.";
                return;
            }

            try
            {
                var user = new AuthService().Login(username, txtPassword.Text);
                if (user == null)
                {
                    lblStatus.Text = "Invalid credentials or inactive user.";
                    return;
                }

                Hide();
                using (var main = new MainForm(user))
                    main.ShowDialog(this);
                Show();
                txtPassword.Clear();
                lblStatus.Text = "";
            }
            catch (Exception ex)
            {
                // TEMPORARY while we build: show the real error. Replace with a generic message later.
                lblStatus.Text = ex.Message;
            }
        }
    }
}