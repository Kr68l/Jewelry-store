
using JewelryStore.Forms.Admin;
using JewelryStore.Forms.Auth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace JewelryStore
{
    public static class Navigator
    {
        private static readonly Dictionary<Type, Form> forms = new();
        private static readonly HashSet<Form> sessionForms = new();

        private static LoginForm? loginForm;
        private static bool endingSession;

        internal static void AttachLogin(LoginForm form)
        {
            loginForm = form;
        }

        public static void Register(Form form)
        {
            Type type = form.GetType();

            if (forms.TryGetValue(type, out Form? oldForm) &&
                oldForm != null &&
                !ReferenceEquals(oldForm, form))
            {
                forms.Remove(type);
            }

            forms[type] = form;
            sessionForms.Add(form);

            form.FormClosed -= OnFormClosed;
            form.FormClosed += OnFormClosed;
        }

        private static void OnFormClosed(
            object? sender,
            FormClosedEventArgs e)
        {
            if (sender is not Form form)
                return;

            sessionForms.Remove(form);

            Type type = form.GetType();

            if (forms.TryGetValue(type, out Form? registered) &&
                ReferenceEquals(registered, form))
            {
                forms.Remove(type);
            }

            if (!endingSession &&
                e.CloseReason == CloseReason.UserClosing)
            {
                EndSession(returnToLogin: false);
            }
        }

        public static void Logout(Form current)
        {
            if (endingSession || CurrentSession.UserId <= 0)
                return;

            var answer = MessageBox.Show(
                current,
                "Завершити поточну зміну та повернутися до вікна входу?\n" +
                "Незбережені зміни буде втрачено.",
                "Вихід з облікового запису",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes)
                return;

            try
            {
                EndSession(returnToLogin: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    current,
                    "Не вдалося завершити зміну. Спробуйте ще раз.\n\n" +
                    ex.Message,
                    "JewelryStore",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        internal static void AbortLogin()
        {
            EndSession(returnToLogin: true);
        }

        private static void EndSession(bool returnToLogin)
        {
            if (endingSession)
                return;

            endingSession = true;

            try
            {
                ShiftTracker.End();

                CurrentSession.UserId = 0;

                try
                {
                    foreach (Form page in sessionForms.ToArray())
                    {
                        if (page.IsDisposed)
                            continue;

                        page.Close();

                        if (!page.IsDisposed)
                            page.Dispose();
                    }

                    forms.Clear();
                    sessionForms.Clear();

                    if (returnToLogin &&
                        loginForm is { IsDisposed: false })
                    {
                        loginForm.ReturnToLogin();
                    }
                    else
                    {
                        CloseApplication();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Не вдалося закрити всі вікна. " +
                        "Програму буде завершено.\n\n" + ex.Message,
                        "JewelryStore",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    CloseApplication();
                }
            }
            finally
            {
                endingSession = false;
            }
        }

        private static void CloseApplication()
        {
            try
            {
                loginForm?.Close();
            }
            finally
            {
                Application.ExitThread();
            }
        }

        public static void Open<T>(
            Form current,
            Action<T>? prepare = null)
            where T : Form, new()
        {
            if (endingSession || CurrentSession.UserId <= 0)
                return;

            if (current is T same)
            {
                prepare?.Invoke(same);
                return;
            }

            try
            {
                Type type = typeof(T);

                if (!forms.TryGetValue(type, out Form? next) ||
                    next == null ||
                    next.IsDisposed ||
                    next.Disposing)
                {
                    next = new T();
                    Register(next);
                }

                prepare?.Invoke((T)next);

                next.StartPosition = FormStartPosition.Manual;
                next.Location = current.Location;
                next.Size = current.Size;
                next.WindowState = current.WindowState;

                if (!next.Visible)
                    next.Show();

                current.Hide();

                next.Activate();
                next.BringToFront();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не вдалося відкрити сторінку " +
                    typeof(T).Name +
                    ":\n\n" + ex.Message +
                    "\n\nДеталі:\n" + ex,
                    "Помилка відкриття сторінки",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        public static void OpenReport(
            Form current,
            string reportId)
        {
            Open<show_reports>(current);

            if (forms.TryGetValue(
                    typeof(show_reports),
                    out Form? form) &&
                form is show_reports reports)
            {
                reports.SelectReport(reportId);
            }
        }
    }
}
