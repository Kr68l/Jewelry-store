using System;
using System.Windows.Forms;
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

            Database.Initialize();
            UserRepository.EnsureSeedUsers();

            Application.Run(new LoginForm());
        }
    }
}