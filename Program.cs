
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

            Database.Initialize();

            Application.Run(new show_home());
        }
    }
}
