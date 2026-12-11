
using JewelryStore.Forms.Admin;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace JewelryStore
{
    public static class Navigator
    {
        private static readonly Dictionary<Type, Form> forms = new();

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

            form.FormClosed -= OnFormClosed;
            form.FormClosed += OnFormClosed;
        }

        private static void OnFormClosed(object? sender, FormClosedEventArgs e)
        {
            if (sender is Form form)
            {
                Type type = form.GetType();

                if (forms.TryGetValue(type, out Form? registered) &&
                    ReferenceEquals(registered, form))
                {
                    forms.Remove(type);
                }
            }
        }

        public static void Open<T>(Form current, Action<T>? prepare = null)
            where T : Form, new()
        {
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
                    "Не вдалося відкрити сторінку " + typeof(T).Name +
                    ":\n\n" + ex.Message +
                    "\n\nДеталі:\n" + ex,
                    "Помилка відкриття сторінки",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // Открыть страницу отчётов на выбранном отчёте
        public static void OpenReport(Form current, string reportId)
        {
            Open<show_reports>(current);

            if (forms.TryGetValue(typeof(show_reports), out Form? form) &&
                form is show_reports reports)
            {
                reports.SelectReport(reportId);
            }
        }
    }
}
