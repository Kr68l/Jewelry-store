
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace JewelryStore
{
    // Переключение между окнами приложения
    public static class Navigator
    {
        private static readonly Dictionary<Type, Form> forms = new();

        public static void Register(Form form)
        {
            forms[form.GetType()] = form;

            form.FormClosed += (s, e) =>
            {
                forms.Remove(form.GetType());
                Application.Exit();
            };
        }

        public static void Open<T>(Form current) where T : Form, new()
        {
            if (current is T)
                return;

            try
            {
                Type type = typeof(T);

                if (!forms.TryGetValue(type, out Form? next) ||
                    next == null ||
                    next.IsDisposed ||
                    next.Disposing)
                {
                    next = new T();
                }

                next.StartPosition = FormStartPosition.Manual;
                next.Location = current.Location;
                next.Size = current.Size;
                next.WindowState = current.WindowState;

                if (!next.Visible)
                    next.Show();

                current.Hide();
                next.Activate();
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
