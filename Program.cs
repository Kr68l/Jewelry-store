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

            Application.Run(new find_people());
        }
    }
}
