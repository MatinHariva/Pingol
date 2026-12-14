// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Media;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pingol
{
    internal sealed class NotificationIcon : IDisposable
    {
        const int BALLOON_TIP_TIME_OUT = 3000;
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
        readonly NotifyIcon notifyIcon = new NotifyIcon();
        readonly Control dispatcher = new Control();
        readonly MonitorService service;
        public readonly Archive Records;
        int received;
        string alertedHost;
        readonly Bitmap drawable;
        TrayDigits renderer;
        readonly Graphics g;
        readonly TrayMenu menu;
        readonly string mode;
        readonly bool trayTest;
        IntPtr hicon;
        volatile bool stopping;
        long lastValue = -2, lastSeconds = -2;
        Setting window;
        MiniWindow mini;
        int timeouts;
        string alarmStatus;
        public readonly System.Collections.Generic.Queue<string> Alerts=new System.Collections.Generic.Queue<string>();
        HoverCard hover;
        public History Data {get=>Config.Primary.Stats;set=>Config.Primary.Stats=value;}
        public bool IsTest => trayTest;
        public bool Diagnostic => trayTest || Verify;
        bool Verify => mode=="--verify-loopback" || mode=="--verify-live";
        public bool HasMini => mini!=null && !mini.IsDisposed;

        public void Dispatch(Action callback)
        {
            if(stopping || dispatcher.IsDisposed)return;
            try{dispatcher.BeginInvoke((Action)(()=>{if(!stopping)callback();}));}catch(InvalidOperationException){}
        }

        public NotificationIcon() : this("--tray") {}
        public NotificationIcon(string mode)
        {
            this.mode=mode;
            trayTest=mode=="--tray-test";
            if(Verify) {if(mode=="--verify-loopback")Config.TheIPAddress=IPAddress.Loopback; Config.Delay=1000;Config.Display=2;}
            else if(!trayTest) Config.Load();
            Records=new Archive(Diagnostic?null:System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Config.FileName),"History"),Config.Retention);
            service=new MonitorService(m=>Dispatch(()=>{if(!m.Session.IsCancellationRequested)Publish(m);}),Verify?21:0);
            dispatcher.CreateControl();
            var handle=dispatcher.Handle;
            Hariva.Refresh();
            menu=new TrayMenu(this);
            notifyIcon.ContextMenuStrip=menu;
            notifyIcon.MouseMove+=(s,e)=>{if(Config.HoverInfo && !menu.Visible){if(hover==null)hover=new HoverCard();hover.Pop();}};
            notifyIcon.MouseDown+=(s,e)=>hover?.Dismiss();
            notifyIcon.MouseClick+=(s,e)=>{ if(e.Button==MouseButtons.Left) ShowPage(0); };
            int size=Math.Max(16,SystemInformation.SmallIconSize.Width);
            drawable=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            renderer=new TrayDigits(size);
            g=Graphics.FromImage(drawable);
            renderer.Draw(g,-1,-1);
            SetIcon();
            notifyIcon.Text=Program.Title;
            SystemEvents.UserPreferenceChanged+=Preferences;
        }

        void Preferences(object sender, UserPreferenceChangedEventArgs e)
        {
            if(stopping || Config.Theme!="System") return;
            try { dispatcher.BeginInvoke((Action)RefreshTheme); } catch(InvalidOperationException) {}
        }

        public void RefreshTheme()
        {
            Hariva.Refresh();
            menu.Restyle();Tip();
            if(window!=null && !window.IsDisposed) window.Restyle();
            if(HasMini) mini.Apply();
        }

        public void Run()
        {
            UpdateDisplay();
            if(Verify || (!trayTest && mode!="--tray" && (mode!="--startup" || !Config.Minimized))) ShowPage(0);
            if(Verify) {window.Update();mini.Update();}
            if(trayTest)ThreadPool.QueueUserWorkItem(Simulate);
            else service.Reconcile();
            if(!Diagnostic && Config.AutoCheck && DateTime.UtcNow.Ticks-Config.LastCheck>=TimeSpan.TicksPerDay*7)
                Dispatch(async ()=>{Config.LastCheck=DateTime.UtcNow.Ticks;Save();await Updates.Check();if(window!=null&&!window.IsDisposed)window.Invalidate();});
            Application.Run();
        }

        public void BringBack()
        {
            if(stopping)return;
            try {dispatcher.BeginInvoke((Action)(()=>{if(!stopping)ShowPage(0);}));}catch(InvalidOperationException){}
        }
        public void ShowPage(int page)
        {
            if(window==null || window.IsDisposed) window=new Setting(this);
            window.Navigate(page);
            window.Show();
            window.WindowState=FormWindowState.Normal;
            window.Activate();
        }

        public void ToggleMini()
        {
            Config.Display=HasMini?0:2;
            if(Config.Display==0)Config.PassThrough=false;
            UpdateDisplay();Save();
            if(window!=null && !window.IsDisposed)window.WidgetChanged();
        }

        public void UpdateDisplay()
        {
            notifyIcon.Visible=Config.Display!=1;
            if(Config.Display==0)
            {
                if(HasMini){var closing=mini;mini=null;closing.Dismiss();}
                return;
            }
            if(!HasMini){mini=new MiniWindow(this);mini.Show();}
            else mini.Apply();
        }

        public void SkinChanged()
        {
            renderer.Dispose();renderer=new TrayDigits(drawable.Width);
            foreach(var node in Config.Nodes)node.Stats.Reclassify();
            lastValue=-2;
            DrawGraph(Config.Tray.Stats.Last().Value);
            Save();
            RefreshTheme();
        }

        public void Exit()
        {
            stopping=true;
            
            notifyIcon.Visible=false;
            Application.Exit();
        }

        public void ResetHistory()
        {
            Data=new History(); timeouts=0; alarmStatus=null;
            lastValue=-2;
            renderer.Draw(g,-1,-1);
            SetIcon();
            notifyIcon.Text="Waiting for "+Config.GetIPName;
            if(HasMini)mini.Invalidate();
            lastValue=-2;DrawGraph(Config.Tray.Stats.Last().Value);Tip();
        }

        public void SettingsChanged()
        {
            if(!trayTest)service.Reconcile();
            lastValue=-2;DrawGraph(Config.Tray.Stats.Last().Value);
            Tip();if(HasMini)mini.Invalidate();
            Save();
        }

        public void Save()
        {
            if(Diagnostic) return;
            try { Config.Save(); }
            catch(Exception e){ MessageBox.Show(L.T("Could not save preferences.")+" "+e.Message,Program.Title); }
        }

        void SetIcon()
        {
            Icon old=notifyIcon.Icon;
            IntPtr previous=hicon;
            hicon=drawable.GetHicon();
            notifyIcon.Icon=Icon.FromHandle(hicon);
            if(old!=null) old.Dispose();
            if(previous!=IntPtr.Zero) DestroyIcon(previous);
        }

        void DrawGraph(long value)
        {
            var Data=Config.Tray.Stats;
            long seconds=value<0 && Config.OfflineCounter ? Data.Seconds : -1;
            if(lastValue==value && seconds==lastSeconds && (Config.UseNumbers || value<0)) return;
            if(Config.UseNumbers || value<0)
                renderer.Draw(g,value,seconds);
            else
            {
                int size=drawable.Width;
                using(var bg=new SolidBrush(Color.FromArgb(Config.UI.Opacity*255/100,Config.BgColor))) renderer.Begin(g,bg);
                for(int i=0;i<Math.Min(size-2,Data.Count);i++)
                {
                    long sample=Data.Last(i).Value;
                    if(sample<0) continue;
                    int band=TrayDigits.Band(sample);
                    Color color=band==0 ? Config.GoodColor : band==1 ? Config.NormalColor : Config.BadColor;
                    int inset=i==0 || i==size-3 ? 2 : 1;
                    int height=1+(int)(Math.Min(sample,Config.MaxPing)*(size-2*inset-1)/Config.MaxPing);
                    using(var brush=new SolidBrush(color)) g.FillRectangle(brush,size-2-i,size-height-inset,1,height);
                }
            }
            SetIcon();
            lastValue=value; lastSeconds=seconds;
        }

        void Alarm(int index, string text, bool balloon, string sound)
        {
            if(!balloon && (string.IsNullOrEmpty(sound)||sound==Config.NONE_SFX) && text.IndexOf(" · ",StringComparison.Ordinal)<0)return;
            text=L.T(text);
            if(Alerts.Count>=120)Alerts.Dequeue();
            Alerts.Enqueue(DateTime.Now.ToString("HH:mm:ss")+"   "+text+(Config.Focused?"   ·   Focus":""));
            if(Diagnostic || Config.Focused)return;
            if(balloon && notifyIcon.Visible)notifyIcon.ShowBalloonTip(BALLOON_TIP_TIME_OUT,"Pingol",text,
                index==2 ? ToolTipIcon.Info : ToolTipIcon.Warning);
            if(string.IsNullOrEmpty(sound) || sound==Config.NONE_SFX)return;
            System.Threading.Tasks.Task.Run(()=>{
                try{
                    if(Config.Focused || stopping)return;
                    if(Config.ValidWave(sound)){using(var player=new SoundPlayer(sound))player.PlaySync();}
                    else SystemSounds.Asterisk.Play();
                }catch(Exception){}
            });
        }
        public void SetFocus(int minutes)
        {
            Config.Focus(minutes);Tip();Save();
            if(window!=null && !window.IsDisposed)window.Restyle();
        }

        void Tip()
        {
            var n=Config.Tray;var m=n.Stats.Last();
            string tip=(trayTest?L.T("Simulation")+" · ":"Pingol · ")+(m.Value>=0?m.Value+" ms":L.T(m.State))+" · "+n.Address;
            if(tip.Length>63)tip=tip.Substring(0,63);
            if(notifyIcon.Text!=tip)notifyIcon.Text=tip;
        }

        void Publish(Measurement m)
        {
            long ms=m.Value,completed=m.Completed,start=m.Started;
            var utc=m.Utc;var status=m.Status;
            m.Node.Stats.Add(ms,m.State,utc);
            Records.Add(m.Node,utc,ms,m.State);
            if(m.Node==Config.Tray)DrawGraph(ms);
            long rendered=Stopwatch.GetTimestamp();
            if(m.Node==Config.Tray){Tip();hover?.Invalidate();}
            if(window!=null && !window.IsDisposed)window.SampleChanged(m.Node==Config.Primary);
            if(m.Node==Config.Widget && HasMini) {mini.Invalidate();mini.Update();if(mini.Drawn>=completed)mini.Drawn=Stopwatch.GetTimestamp();}
            if(Diagnostic)
            {
                double unit=1000d/Stopwatch.Frequency;
                string TimeOf(long ticks)=>ticks<completed?"":utc.AddTicks((long)Math.Round((ticks-completed)*unit*10000)).ToString("O");
                string dashboard=window!=null && !window.IsDisposed && window.Drawn>=completed?window.Readout:"";
                string widget=HasMini && mini.Drawn>=completed?mini.Readout:"";
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1},{2:O},{3},{4:F4},{5:F4},{6},{7},{8},{9},{10},{11},{12},{13},{14}",
                    ms,TrayDigits.Label(lastValue),utc,TimeOf(rendered),(rendered-completed)*unit,(completed-start)*unit,start,status,
                    dashboard,dashboard==""?"":TimeOf(window.Drawn),widget,widget==""?"":TimeOf(mini.Drawn),notifyIcon.Text.Replace(" · "," / "),Config.GetIPName,Config.Delay));
            }
            if(Verify && m.Node==Config.Primary && ++received==21)Dispatch(Exit);
            var node=m.Node;var rule=node.Rule;
            node.Engine.Step(rule,node.Stats,utc,i=>Alarm(i,node.Name+" · "+L.T(AlarmEngine.Names[i]),rule.Banner,rule.Audio?(string.IsNullOrEmpty(rule.Wave)?"*":rule.Wave):Config.NONE_SFX));
            if(m.Node!=Config.Primary || rule.Enabled)return;
            if(alertedHost!=node.Id){alertedHost=node.Id;timeouts=0;alarmStatus=null;}
            if(ms>=0)
            {
                if(alarmStatus!=null && alarmStatus!="OK")
                    Alarm(2,"Ping resumed",Config.AlarmResumed,Config.SFXResumed);
                alarmStatus="OK"; timeouts=0;
            }
            else if(status==IPStatus.TimedOut)
            {
                if(++timeouts>=2)
                {
                    if(alarmStatus!="Timeout") Alarm(1,"Ping timed out",Config.AlarmTimeOut,Config.SFXTimeOut);
                    alarmStatus="Timeout";
                }
            }
            else
            {
                if(alarmStatus!="Lost") Alarm(0,"Connection lost",Config.AlarmConnectionLost,Config.SFXConnectionLost);
                alarmStatus="Lost"; timeouts=0;
            }

        }

        void Simulate(object unused)
        {
            while(!stopping)
            {
                string line=Console.ReadLine();
                if(line==null){Dispatch(Exit);return;}
                if(line.StartsWith(":"))
                {
                    dispatcher.Invoke((Action)(()=>TestView(line)));Console.WriteLine("OK");continue;
                }
                var parts=line.Split('/');
                int index=0;
                long ms;
                if((parts.Length>1 && !int.TryParse(parts[0],out index)) || index<0 || index>=Config.Nodes.Count ||
                    !long.TryParse(parts[parts.Length-1],out ms) || ms < -2 || ms > 60000){Console.WriteLine("Invalid");continue;}
                var m=new Measurement{Node=Config.Nodes[index],Value=Math.Max(-1,ms),
                    Status=ms>=0?IPStatus.Success:ms==-1?IPStatus.TimedOut:IPStatus.DestinationHostUnreachable,
                    State=ms>=0?"Connected":ms==-1?"Timed out":"Unreachable",Started=Stopwatch.GetTimestamp()};
                m.Completed=Stopwatch.GetTimestamp();m.Utc=DateTime.UtcNow;
                dispatcher.Invoke((Action)(()=>Publish(m)));
            }
        }

        // Explicit diagnostic launches can navigate the same UI without writing settings.
        void TestView(string line)
        {
            if(line==":dark" || line==":light") {Config.Theme=line==":dark"?"Dark":"Light";RefreshTheme();}
            if(line==":mini") ToggleMini();
            if(line==":clear"){ResetHistory();Records.Clear().Wait();}
            if(line.StartsWith(":style") && line.Length==7 && line[6]>='0' && line[6]<='3')
            {Config.UI.Style=line[6]-'0'; SkinChanged();}
            if(line==":same"){Config.UI.Low=50;Config.UI.Medium=500;Config.UI.Bands[1]=Config.UI.Bands[0];SkinChanged();}
            if(line==":reset"){Config.UI=new Look();SkinChanged();}
            if(line.StartsWith(":tab") && line.Length==5 && line[4]>='0' && line[4]<='3' && window!=null)window.Tab(line[4]-'0');
            if(line==":hide" && window!=null) window.Hide();
            if(line==":menu")
            {
                menu.Show(new Point(Screen.PrimaryScreen.WorkingArea.Right-320,Screen.PrimaryScreen.WorkingArea.Bottom-340));
                Console.WriteLine("{0},{1},{2},{3}",menu.Left,menu.Top,menu.Width,menu.Height);
            }
            if(line==":dismiss") menu.Close();
            if(line==":fa" || line==":en"){Config.Language=line==":fa"?"fa-IR":"en-US";RefreshTheme();}
            if(line==":multi" && Config.Nodes.Count==1){Config.Nodes.Add(new Destination{Name="Cloudflare DNS",Address="1.1.1.1"});Config.Nodes.Add(new Destination{Name="Quad9 DNS",Address="9.9.9.9"});}
            if(line==":focus")SetFocus(30);
            if(line==":unfocus")SetFocus(0);
            if(line==":hover"){if(hover==null)hover=new HoverCard();hover.Pop();}
            if(line.Length==2 && line[1]>='0' && line[1]<='7') ShowPage(line[1]-'0');
        }

        public void Dispose()
        {
            stopping=true;
            SystemEvents.UserPreferenceChanged-=Preferences;
            
            var old=notifyIcon.Icon;
            notifyIcon.Dispose();
            if(old!=null) old.Dispose();
            if(hicon!=IntPtr.Zero) DestroyIcon(hicon);
            menu.Dispose();
            if(window!=null) window.Dispose();
            if(mini!=null) mini.Dispose();
            hover?.Dispose();
            dispatcher.Dispose();
            g.Dispose(); drawable.Dispose(); renderer.Dispose();
            service.Dispose();Records.Dispose();
        }
    }
}
