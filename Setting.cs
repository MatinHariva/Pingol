// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Net;
using System.Runtime.InteropServices;
using static Pingol.Hariva;

namespace Pingol
{
    internal class ShellForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
        protected float Zoom;
        public string Readout;
        public long Drawn;
        static readonly Icon Logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        protected int X(int x,int w)=>L.Fa?W-x-w:x;
        protected int Px(float n) => (int)Math.Round(n*Zoom);
        protected readonly NotificationIcon App;
        protected int W,H;
        protected bool Compact;

        protected ShellForm(NotificationIcon app,int width,int height)
        {
            App=app; W=width;H=height;
            FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;
            DoubleBuffered=true; KeyPreview=true;
            StartPosition=FormStartPosition.CenterScreen;
            Text=Program.Title; Icon=Logo;
            Rectangle screen=Screen.PrimaryScreen.WorkingArea;
            using(var g=CreateGraphics()) Zoom=Math.Min(g.DpiX/96f,Math.Min((screen.Width-12f)/W,(screen.Height-12f)/H));
            ClientSize=new Size(Px(W),Px(H));
            BackColor=Bg;
            using(var path=Round(0,0,Width,Height,Px(12))) Region=new Region(path);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left && (Compact || e.Y<=Px(52)))
            {
                ReleaseCapture(); SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);
            }
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if(e.KeyCode==Keys.Escape){Close();e.Handled=true;}
            base.OnKeyDown(e);
        }

        protected ActionButton ButtonAt(int x,int y,int w,int h,string text,string kind,Action click,
            string glyph=null,bool active=false,string hint=null,Color background=default(Color))
        {
            var b=new ActionButton{ Bounds=new Rectangle(Px(X(x,w)),Px(y),Px(w),Px(h)),Text=text,
                Kind=kind,Active=active,GlyphName=glyph,ScaleFactor=Zoom,
                BackColor=background.IsEmpty ? kind=="nav"||kind=="bare"||kind=="primary"?Bg:Card : background,
                AccessibleName=L.T(hint??text),TabIndex=Controls.Count };
            b.Click+=(s,e)=>click();
            Controls.Add(b);
            return b;
        }

        public virtual void Restyle()
        {
            BackColor=Bg;
            Invalidate(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Setup(e.Graphics,Zoom);L.Mirror(e.Graphics,W);
            Box(e.Graphics,.5f,.5f,W-1,H-1,12,Bg,Border);
        }
    }

    internal sealed partial class Setting : ShellForm
    {
        public static readonly string[] Titles = {"Overview","Network Statistics","Settings","Appearance","About","Connections","History","Alerts"};
        public static readonly string[] Symbols = {"pulse","stats","settings","theme","info","target","clock","speaker"};
        static readonly int[] Order={0,5,1,6,7,3,2,4};
        int page, samples=60;
        TextBox address;
        readonly SoundPlayer preview=new SoundPlayer();
        readonly ToolTip help=new ToolTip();
        string feedback="";
        bool badAddress;

        int settingsTab,appearanceTab;
        Look draft;
        TextBox first,second;
        Color[] bands;
        string notice="";
        Transition transition;
        readonly Motion selection=new Motion();
        float rail=99;
        public Setting(NotificationIcon app):base(app,884,588)
        {
            help.InitialDelay=380;help.ReshowDelay=110;help.AutoPopDelay=5300;help.UseAnimation=help.UseFading=Motion.Enabled;
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){historyCancel?.Cancel();preview.Dispose();help.Dispose();selection.Dispose();}
            base.Dispose(disposing);
        }
        public override void Restyle(){base.Restyle();Navigate(page);}
        public void WidgetChanged(){if(page==2 && settingsTab==2)Navigate(2);}
        public void SampleChanged(bool primary)
        {
            if(!primary && page<=1)return;
            if(Visible && WindowState!=FormWindowState.Minimized && (page<=1||page==5||page==7||page==6))
            {
                if(page==6){RefreshLog();return;}
                if(transition!=null && !transition.IsDisposed)transition.Dispose();
                Invalidate(new Rectangle(Px(X(211,670)),Px(56),Px(670),Px(530)));
                Update();
                if(page==0)Drawn=Stopwatch.GetTimestamp();
            }
        }
        Bitmap CaptureClient()
        {
            var image=new Bitmap(Width,Height);
            DrawToBitmap(image,ClientRectangle);
            return image;
        }
        static int NavY(int id){int i=Array.IndexOf(Order,id);return 72+i*45+(i>=5?20:0);}
        public void Navigate(int index)
        {
            if(IsDisposed)return;
            int previous=page;
            bool animate=Visible && previous!=index && Motion.Enabled && WindowState==FormWindowState.Normal;
            transition?.Dispose();transition=null;
            Bitmap snapshot=animate?CaptureClient():null;
            string target=page==2 && index==2 && address!=null ? address.Text : Config.GetIPName;
            if(index!=page){editRule=null;historyCancel?.Cancel();historyBusy=false;notice=feedback="";badAddress=false;draft=null;bands=null;}
            page=index;
            SuspendLayout();
            help.RemoveAll();
            while(Controls.Count>0)Controls[0].Dispose();
            address=null;
            foreach(int id in Order)
            {
                ButtonAt(15,NavY(id),179,41,Titles[id],"nav",()=>Navigate(id),Symbols[id],page==id);
            }
            float from=rail,to=NavY(page)+20;
            if(animate)selection.Start(195,t=>{rail=from+t*(to-from);Invalidate(new Rectangle(Px(X(5,9)),Px(66),Px(9),Px(406)));});
            else if(previous!=page || !Visible)rail=to;
            ButtonAt(15,515,179,41,"Open widget","nav",()=>{
                if(!App.HasMini)App.ToggleMini();
                Close();
            },"mini");
            help.SetToolTip(ButtonAt(795,9,36,35,"","bare",()=>WindowState=FormWindowState.Minimized,"min",false,"Minimize"),L.T("Minimize"));
            help.SetToolTip(ButtonAt(835,9,36,35,"","bare",Close,"close",false,"Hide dashboard"),L.T("Hide dashboard"));
            if(page==0)
            {
                int[] ranges={30,60,120};
                Segments(683,260,154,29,new[]{"30","60","120"},Array.IndexOf(ranges,samples),i=>{samples=ranges[i];Navigate(0);});
            }
            if(page==1)
                ButtonAt(733,77,124,34,"Reset stats","normal",()=>{
                    if(MessageBox.Show(this,L.T("Clear the session statistics and chart?"),L.T("Reset statistics"),
                        MessageBoxButtons.OKCancel,MessageBoxIcon.Question)==DialogResult.OK)
                    {App.ResetHistory();Invalidate();}
                },"reset",false,null,Bg);
            if(page==5)ConnectionControls();
            if(page==6)LogControls();
            if(page==7)AlarmControls();
            if(page==2) SettingsControls(target);
            if(page==3) AppearanceControls();
            if(page==4)
            {
                ButtonAt(258,408,196,36,"Source repository","primary",()=>Process.Start(Program.Repository),"up",false,null,Card);
                ButtonAt(465,408,128,36,"MIT license","normal",ShowLicense,"info");
                ButtonAt(754,516,76,23,"Source","foot",()=>Process.Start("https://github.com/EFLFE/PingoMeter"),null,false,"Original project",Card);
                ButtonAt(444,78,130,34,"Credits","normal",Credits,"info",false,null,Bg);
                ButtonAt(581,78,159,34,"Check for Updates","normal",()=>Updates.Show(this),null,false,null,Bg);
                ButtonAt(746,78,111,34,"Exit Pingol","normal",App.Exit,"exit",false,null,Bg);
            }
            ResumeLayout(false);
            if(snapshot!=null)
            {
                transition=new Transition(snapshot,CaptureClient(),new Rectangle(L.Fa?Px(2):Px(207),Px(55),Width-Px(209),Height-Px(57)),(L.Fa?-1:1)*Math.Sign(Array.IndexOf(Order,index)-Array.IndexOf(Order,previous)));
                Controls.Add(transition);transition.BringToFront();transition.Play();
            }
            Invalidate(true);
        }
        public void Tab(int i)
        {
            notice="";
            if(page==2){settingsTab=i;bands=null;}
            if(page==3)appearanceTab=i;
            if(page==6)historyTab=Math.Min(2,i);
            if(page==7)alarmTab=Math.Min(2,i);
            Navigate(page);
        }
        void Segments(int x,int y,int width,int height,string[] options,int chosen,Action<int> change,bool header=false)
        {
            for(int i=0;i<options.Length;i++)
            {
                int item=i;
                ButtonAt(x+width*i/options.Length,y,width*(i+1)/options.Length-width*i/options.Length-2,
                    height,options[i],"seg",()=>change(item),null,i==chosen,null,header?Bg:Card);
            }
        }
        void Toggle(int y,string label,bool value,Action<bool> apply,bool save=true,int x=788)
        {
            ActionButton b=null;
            b=ButtonAt(x,y-14,44,28,"","toggle",()=>{
                try{
                    apply(!b.Active);
                    if(!b.IsDisposed){b.SetToggle(!b.Active);b.AccessibleName=label+(b.Active?" on":" off");}
                    if(save) App.Save();
                    Invalidate();
                }catch(Exception e){MessageBox.Show(this,L.T("Could not save preferences.")+" "+e.Message,Program.Title);}
            },null,value,label+(value?" on":" off"));
            b.AccessibleRole=AccessibleRole.CheckButton;
            help.SetToolTip(b,L.T(label));
        }
        TextBox Field(int x,int y,int w,string name,string text,int limit=46)
        {
            var box=new TextBox{Text=text,BorderStyle=BorderStyle.None,ForeColor=Ink,BackColor=Raised,
                Font=new Font("Segoe UI",14*Zoom,FontStyle.Regular,GraphicsUnit.Pixel),
                AccessibleName=name,MaxLength=limit,Bounds=new Rectangle(Px(X(x,w)),Px(y),Px(w),Px(22))};
            var font=box.Font;
            box.Disposed+=(s,e)=>font.Dispose();Controls.Add(box);return box;
        }
        void Slider(int x,int y,int width,int low,int high,int initial,string name,Action<int> change,Action<int> commit=null)
        {
            Controls.Add(new Level(low,high,initial,change,commit){AccessibleName=name,Bounds=new Rectangle(Px(X(x,width)),Px(y),Px(width),Px(32))});
        }

        void SettingsControls(string target)
        {
            Segments(231,126,628,36,new[]{"Monitoring","Latency Thresholds","Desktop widget","Preferences"},settingsTab,Tab,true);
            if(settingsTab==3){GeneralControls();return;}
            if(settingsTab==1){ThresholdControls();return;}
            if(settingsTab==2){WidgetControls();return;}
            ButtonAt(713,77,144,34,"Reset defaults","normal",()=>{
                if(MessageBox.Show(this,L.T("Reset monitoring, appearance, widget and alerts? Your startup choice will be kept."),
                    L.T("Reset defaults"),MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
                Config.Reset();
                address.Text=Config.GetIPName; feedback=""; badAddress=false;
                App.UpdateDisplay();App.SettingsChanged();App.SkinChanged();
            },"reset",false,null,Bg);
            address=Field(478,199,251,"Target IP address",target);
            address.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;ApplyAddress();}};
            ButtonAt(751,190,82,36,"Apply","primary",ApplyAddress,null,false,null,Card);
            int[] delays={250,500,1000,2000,3000};
            string[] labels={"250 ms","500 ms","1 s","2 s","3 s"};
            if(Array.IndexOf(delays,Config.Delay)<0)
            {
                Array.Resize(ref delays,6);delays[5]=Config.Delay;
                Array.Resize(ref labels,6);labels[5]=Config.Delay+" ms";
            }
            Segments(420,247,414,32,labels,Array.IndexOf(delays,Config.Delay),i=>{
                Config.Delay=delays[i];App.SettingsChanged();Navigate(2);
            });
            for(int i=0;i<3;i++)
            {
                int item=i;
                string path=Sound(i);
                bool has=!string.IsNullOrEmpty(path) && path!=Config.NONE_SFX;
                var btn=ButtonAt(633,336+i*38,136,30,has?Path.GetFileName(path):"No sound","normal",()=>PickSound(item),"speaker");
                btn.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right){SetSound(item,Config.NONE_SFX);App.Save();Navigate(2);}};
                help.SetToolTip(btn,has?path+"   ·   "+L.T("Right-click to remove"):L.T("Choose a WAV sound"));
                Toggle(351+i*38,AlertNames[i],i==0?Config.AlarmConnectionLost:i==1?Config.AlarmTimeOut:Config.AlarmResumed,
                    v=>{if(item==0)Config.AlarmConnectionLost=v;else if(item==1)Config.AlarmTimeOut=v;else Config.AlarmResumed=v;});
            }
            Toggle(489,"Start Pingol automatically with Windows",Config.RunOnStartup,enabled=>{
                if(!App.Diagnostic){Program.AutoStart=enabled;Config.RunOnStartup=Program.AutoStart;}
            });
            Toggle(533,"Start minimized to system tray",Config.Minimized,v=>Config.Minimized=v);
        }
        void ApplyAddress()
        {
            IPAddress ip;
            badAddress=!IPAddress.TryParse(address.Text.Trim(),out ip);
            feedback=badAddress?"Enter an IPv4 or IPv6 address.":"Target saved";
            if(!badAddress && Config.Nodes.Exists(n=>n!=Config.Primary && n.Address==ip.ToString())){badAddress=true;feedback="Duplicate address";}
            if(!badAddress)
            {
                if(Config.GetIPName!=ip.ToString())
                {
                    var n=Config.Primary;App.Records.Break(n);string id=n.Id;
                    n.Id=Guid.NewGuid().ToString("N");n.Name=ip.ToString();n.Stats=new History();n.Engine=new AlarmEngine();Config.MainId=n.Id;
                    if(Config.TrayId==id)Config.TrayId=n.Id;if(Config.WidgetId==id)Config.WidgetId=n.Id;
                }
                Config.TheIPAddress=ip;
                App.SettingsChanged();
                address.Text=Config.GetIPName;
            }
            Invalidate();
        }

        static readonly string[] AlertNames={"Connection lost","Ping timeout","Connection restored"};
        string Sound(int i)=>i==0?Config.SFXConnectionLost:i==1?Config.SFXTimeOut:Config.SFXResumed;
        void SetSound(int i,string value)
        {
            if(i==0)Config.SFXConnectionLost=value;
            else if(i==1)Config.SFXTimeOut=value;
            else Config.SFXResumed=value;
        }
        void PickSound(int i)
        {
            using(var picker=new OpenFileDialog{Filter="Wave audio (*.wav)|*.wav",Title=L.T("Choose alert sound")})
            {
                if(picker.ShowDialog(this)!=DialogResult.OK)return;
                try
                {
                    if(!Config.ValidWave(picker.FileName)){MessageBox.Show(this,L.T("Choose a local PCM WAV under 8 MB."));return;}
                    preview.SoundLocation=picker.FileName;preview.Load();preview.Play();
                    SetSound(i,picker.FileName);App.Save();Navigate(2);
                }
                catch(Exception ex){MessageBox.Show(this,L.T("Unable to play alert sound")+" "+ex.Message,Program.Title);}
            }
        }

        void Credits()
        {
            string body=L.T("Created by")+"\r\nMatinHariva & mekabiz (Mahdi)\r\n\r\n"+
                L.T("Maintainers")+"\r\nMatinHariva\r\n\r\n"+L.T("Contributors")+" · "+L.T("Update developers")+"\r\n"+
                L.T("No additional credits in Version 01.")+"\r\n\r\n"+L.T("Open-source licenses")+"\r\nEFLFE © 2017 · MIT\r\nInter + Vazirmatn · SIL OFL 1.1";
            foreach(string resource in typeof(Setting).Assembly.GetManifestResourceNames())
                if(resource.EndsWith("-OFL.txt"))
                    using(var reader=new StreamReader(typeof(Setting).Assembly.GetManifestResourceStream(resource)))body+="\r\n\r\n"+reader.ReadToEnd();
            using(var dlg=new Form{Text=L.T("Credits"),StartPosition=FormStartPosition.CenterParent,BackColor=Card,ClientSize=new Size(Px(554),Px(414)),Padding=new Padding(Px(18))})
            {
                dlg.Controls.Add(new TextBox{ReadOnly=true,Multiline=true,Text=body,BackColor=Card,ForeColor=Ink,ScrollBars=ScrollBars.Vertical,
                    BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",10f),Dock=DockStyle.Fill,RightToLeft=L.Fa?RightToLeft.Yes:RightToLeft.No});
                dlg.ShowDialog(this);
            }
        }
        void ShowLicense()
        {
            using(var reader=new StreamReader(typeof(Setting).Assembly.GetManifestResourceStream("Pingol.LICENSE")))
            using(var dlg=new Form{Text=L.T("MIT license · EFLFE"),StartPosition=FormStartPosition.CenterParent,
                ClientSize=new Size(Px(610),Px(440)),BackColor=Card,Padding=new Padding(Px(20)),MinimizeBox=false,MaximizeBox=false})
            {
                dlg.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,
                    BackColor=Card,ForeColor=Ink,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",10f),
                    Dock=DockStyle.Fill,Text=reader.ReadToEnd().Replace("\r","").Replace("\n",Environment.NewLine)});
                dlg.ShowDialog(this);
            }
        }
    }
}
