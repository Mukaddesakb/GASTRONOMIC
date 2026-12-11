using System;
using System.Windows.Forms;

namespace Gastronomic.UI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new FrmGiris());
        }
    }
}