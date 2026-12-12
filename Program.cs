using System;
using System.Windows.Forms;
using System.IO;
using JewelryStore.Data;
using JewelryStore.Forms.Admin;
using JewelryStore.Forms.Auth;

namespace JewelryStore
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            FileStream? instanceLock = null;
            try
            {
                instanceLock = DatabaseStorage.AcquireInstanceLock();
                string? importPath = null;
                if (DatabaseStorage.NeedsInitialImportChoice)
                {
                    var choice = MessageBox.Show("У новій папці даних немає бази JewelryStore.\n\n" +
                        "Так — вибрати наявну базу даних.\nНі — створити нову демонстраційну базу.\nСкасувати — вийти.",
                        "Перший запуск JewelryStore", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                    if (choice == DialogResult.Cancel)
                    {
                        instanceLock.Dispose();
                        return;
                    }
                    if (choice == DialogResult.Yes)
                    {
                        using var dialog = new OpenFileDialog
                        {
                            Filter = "База SQLite (*.db)|*.db|Усі файли (*.*)|*.*",
                            CheckFileExists = true
                        };
                        if (dialog.ShowDialog() != DialogResult.OK)
                        {
                            instanceLock.Dispose();
                            return;
                        }
                        importPath = dialog.FileName;
                    }
                }
                DatabaseStorage.PrepareBeforeStartup(importPath);
                DatabaseInitializer.Initialize();
                DatabaseStorage.CompleteStartup();
            }
            catch (Exception ex)
            {
                instanceLock?.Dispose();
                MessageBox.Show("Не вдалося підготувати базу даних. Не видаляйте файл БД.\n\n" + ex.Message,
                    "Помилка бази даних", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (instanceLock)
            {
                try
                {
                    using var login = new LoginForm();
                    Application.Run(login);
                }
                finally
                {
                    ShiftTracker.End();
                    CurrentSession.UserId = 0;
                }
            }
        }
    }
}