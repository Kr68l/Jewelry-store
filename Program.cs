using System;
using System.Windows.Forms;

namespace JewelryStore
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            Database.Initialize();   // создаёт базу и заполняет её, если её ещё нет

            Application.Run(new show_all_people());
        }
    }
}