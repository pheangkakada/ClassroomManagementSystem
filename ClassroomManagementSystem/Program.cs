using System;
using System.Windows.Forms;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
           

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Forms.LoginForm());
        }
    }
}