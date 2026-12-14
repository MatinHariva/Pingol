// SPDX-License-Identifier: MIT
// Build independently as PingolTests.exe in a disposable copy of the release directory.
using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Linq;
using System.Windows.Forms;
using Pingol;
class Profile
{
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr p,int type);
    [STAThread] static int Main(string[] args)
    {
        try{
            if(args[0]=="check"){
                Updates.Check().GetAwaiter().GetResult();
                Console.WriteLine("Official GitHub response: "+Updates.Status+" "+Updates.Latest);return 0;
            }
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            int count=int.Parse(args[0]);bool dashboard=args[1]=="open",widget=args[2]=="both",persist=args[3]=="disk";
            var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Instrument"+Guid.NewGuid().ToString("N"));
            typeof(Config).GetField("FileName").SetValue(null,Path.Combine(dir,"preferences.txt"));
            Config.Display=widget?2:0;Config.Delay=500;Config.Retention=persist?1:0;
            Config.Nodes.Clear();
            for(int i=1;i<=count;i++)Config.Nodes.Add(new Destination{Name="Loopback "+i,Address="127.0.0."+i});
            Config.Save();
            using(var app=new NotificationIcon(dashboard?"":"--tray"))
            using(var timer=new Timer{Interval=1000})
            using(var proc=Process.GetCurrentProcess())
            {
                int ticks=0,gd=0,ud=0;TimeSpan cpu=TimeSpan.Zero;long mem=0;
                var clock=new Stopwatch();
                timer.Tick+=(s,e)=>{
                    ticks++;
                    if(ticks==4)
                    {
                        proc.Refresh();gd=GetGuiResources(proc.Handle,0);ud=GetGuiResources(proc.Handle,1);mem=proc.WorkingSet64;
                        cpu=proc.TotalProcessorTime;clock.Start();
                    }
                    if(ticks==int.Parse(args[4])+4)
                    {
                        timer.Stop();clock.Stop();proc.Refresh();
                        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                            "{0},{1},{2},{3},{4},{5:F2},{6},{7},{8},{9},{10},{11},{12},{13},{14}",count,dashboard,widget,persist,clock.ElapsedMilliseconds,
                            (proc.TotalProcessorTime-cpu).TotalMilliseconds,mem,proc.WorkingSet64,gd,GetGuiResources(proc.Handle,0),ud,GetGuiResources(proc.Handle,1),
                            Config.Nodes.Sum(n=>n.Stats.Sent),Config.Nodes.Sum(n=>n.Stats.Replies),app.Records.Error));
                        app.Exit();
                    }
                };
                timer.Start();app.Run();
            }
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
