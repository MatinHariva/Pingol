// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pingol
{
    internal static class Program
    {
        public const string VERSION="01", Title="Pingol";
        public const string Repository="https://github.com/MatinHariva/Pingol";
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static string Registration => "\""+Application.ExecutablePath+"\" --startup";
        public static bool AutoStart
        {
            get => string.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+RunKey,Title,null) as string,Registration,StringComparison.OrdinalIgnoreCase);
            set
            {
                using(var key=Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if(value)key.SetValue(Title,Registration);
                    else if(AutoStart)key.DeleteValue(Title,false);
                }
            }
        }

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var mode=args.Length==1?args[0]:"";
                if(mode=="--tray-test" || mode=="--verify-loopback" || mode=="--verify-live")
                {
                    using(var diagnostic=new NotificationIcon(mode))diagnostic.Run();
                    return;
                }
                bool first;
                using(var mutex=new Mutex(false,@"Local\Pingol-01-Instance",out first))
                using(var activate=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Pingol-01-Show"))
                {
                    if(!first){if(mode!="--startup") activate.Set();return;}
                    using(var app=new NotificationIcon(mode))
                    {
                        var registration=ThreadPool.RegisterWaitForSingleObject(activate,(s,t)=>app.BringBack(),null,-1,false);
                        try { app.Run(); } finally { registration.Unregister(null); }
                    }
                }
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
            finally {Faces.Close();}
        }
    }
}
