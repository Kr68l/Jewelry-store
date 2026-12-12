using System;
using System.Drawing;
using System.Windows.Forms;
using JewelryStore.Data;
using JewelryStore.Models;
using JewelryStore.Forms.Admin;
using JewelryStore.Forms.Master;

namespace JewelryStore.Forms.Auth
{
    public class LoginForm : Form
    {
        private readonly TextBox _loginBox = new() { Left = 150, Top = 80, Width = 220 };
        private readonly TextBox _passwordBox = new() { Left = 150, Top = 120, Width = 220, UseSystemPasswordChar = true };
        private readonly Label _errorLabel = new() { Left = 150, Top = 160, Width = 300, ForeColor = Color.Red, AutoSize = true };

        public LoginForm()
        {
            Text = "JewelryStore — Вхід";
            Width = 420;
            Height = 260;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "Логін:", Left = 40, Top = 83, AutoSize = true });
            Controls.Add(new Label { Text = "Пароль:", Left = 40, Top = 123, AutoSize = true });
            Controls.Add(_loginBox);
            Controls.Add(_passwordBox);
            Controls.Add(_errorLabel);

            var loginButton = new Button { Text = "Увійти", Left = 150, Top = 190, Width = 100 };
            loginButton.Click += OnLoginClick;
            Controls.Add(loginButton);

            AcceptButton = loginButton;
        }

        private void OnLoginClick(object? sender, EventArgs e)
        {
            UserAccount? user;
            try
            {
                user = UserRepository.TryLogin(_loginBox.Text.Trim(), _passwordBox.Text);
            }
            catch (Exception ex)
            {
                _errorLabel.Text = "Помилка підключення: " + ex.Message;
                return;
            }

            if (user == null)
            {
                _errorLabel.Text = "Невірний логін або пароль";
                return;
            }

            CurrentSession.UserId = user.Id;
            ShiftTracker.Start();   // безопасно вызывать один раз за запуск, для любой роли

            Form? homeForm = user.Role switch
            {
                UserRole.Admin => new show_home(),
                UserRole.Master => new MasterHomeForm(),
                _ => null
            };

            if (homeForm == null)
            {
                _errorLabel.Text = "Для цієї ролі ще немає вікна";
                return;
            }

            homeForm.Show();
            Hide();
            homeForm.FormClosed += (s, args) => Close();
        }
    }
}