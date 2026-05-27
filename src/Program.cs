using System;
using System.Threading;
using System.Windows.Forms;

namespace AutoClickerLite
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "AutoClickerLite_v1_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("autoclicker.lite is already running.",
                        "Already Running", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
