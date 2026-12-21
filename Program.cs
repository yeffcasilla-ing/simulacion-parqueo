using System;
using System.Windows.Forms;
using Parqueo.Forms;

namespace Parqueo
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }
}
