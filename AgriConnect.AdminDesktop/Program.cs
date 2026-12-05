using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AgriConnect.AdminDesktop
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AdminLoginForm());

            string tokenFromArgs = (args != null && args.Length > 0) ? args[0] : string.Empty;
            Application.Run(new AdminDashboard(tokenFromArgs));
        }
    }
}
