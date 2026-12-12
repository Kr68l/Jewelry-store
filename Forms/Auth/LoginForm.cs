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
        private readonly Label _errorLabel = new() { Left = 40, Top = 158, Width = 400, Height = 48, ForeColor = Color.Red };
        private int failures;
        private DateTime blockedUntil = DateTime.MinValue;

        private bool CanAttempt()
        {
            if (DateTime.UtcNow < blockedUntil)
            {
                _errorLabel.Text = "Забагато спроб. Спробуйте через " + Math.Ceiling((blockedUntil - DateTime.UtcNow).TotalSeconds) + " с.";
                return false;
            }
            return true;
        }
        private void FailedAttempt()
        {
            failures++;
            _errorLabel.Text = "Невірний логін або пароль";
            if (failures >= 5)
            {
                blockedUntil = DateTime.UtcNow.AddSeconds(30);
                failures = 0;
                _errorLabel.Text = "Забагато спроб. Спробуйте через 30 с.";
            }
            _passwordBox.Clear();
        }

        public LoginForm()
        {
            Text = "JewelryStore — Вхід";
            ClientSize = new Size(480, 265);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "Логін:", Left = 40, Top = 83, AutoSize = true });
            Controls.Add(new Label { Text = "Пароль:", Left = 40, Top = 123, AutoSize = true });
            Controls.Add(_loginBox);
            Controls.Add(_passwordBox);
            Controls.Add(_errorLabel);

            var loginButton = new Button { Text = "Увійти", Left = 180, Top = 215, Width = 120, Height = 32 };
            loginButton.Click += OnLoginClick;
            Controls.Add(loginButton);
            AcceptButton = loginButton;
            Navigator.AttachLogin(this);
        }

        private void OnLoginClick(object? sender, EventArgs e)
        {
            if (!CanAttempt()) return;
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
                FailedAttempt();
                return;
            }

            failures = 0;
            blockedUntil = DateTime.MinValue;
            _passwordBox.Clear();
            if (user.Role is not (UserRole.Admin or UserRole.Master))
            {
                _errorLabel.Text = "Для цієї ролі ще немає вікна";
                return;
            }

            CurrentSession.UserId = user.Id;
            try
            {
                ShiftTracker.Start();

                if (user.Role == UserRole.Admin)
                {
                    // Демонстраційна поставка без генерального менеджера:
                    // при кожному вході адміністратора вона знову показується як "Нова".
                    DeliveryRepository.ResetDemoDeliveryForLogin();
                }

                Form homeForm = user.Role == UserRole.Admin
                    ? new show_home()
                    : new MasterHomeForm();

                Navigator.Register(homeForm);
                homeForm.Show();
                Hide();
            }
            catch (Exception ex)
            {
                Navigator.AbortLogin();
                _errorLabel.Text = "Не вдалося відкрити сеанс: " + ex.Message;
            }
        }

        internal void ReturnToLogin()
        {
            _loginBox.Clear();
            _passwordBox.Clear();
            _errorLabel.Text = "";
            Show();
            Activate();
            _loginBox.Focus();
        }
    }
}
