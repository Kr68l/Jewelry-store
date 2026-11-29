using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace JewelryStore
{
    // Переключение между окнами приложения
    public static class Navigator
    {
        private static readonly Dictionary<Type, Form> forms = new();

        // Вызывается из BaseShellForm: запоминает окно и закрывает приложение вместе с ним
        public static void Register(Form form)
        {
            forms[form.GetType()] = form;
            form.FormClosed += (s, e) => Application.Exit();
        }

        public static void Open<T>(Form current) where T : Form, new()
        {
            if (current is T)
                return;

            if (!forms.TryGetValue(typeof(T), out var next) || next.IsDisposed)
                next = new T();   // конструктор сам зарегистрирует окно

            next.StartPosition = FormStartPosition.Manual;
            next.Location = current.Location;
            next.Size = current.Size;
            next.WindowState = current.WindowState;

            next.Show();
            current.Hide();
        }
    }
}