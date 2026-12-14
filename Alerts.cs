// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;
using System.Media;
using System.Net.NetworkInformation;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed class Rule
    {
        public bool Enabled, High=true, Loss=true, Return=true, Packet, Jitter, Recovery, Banner=true, Audio;
        public int Latency=250, Duration=10, Failures=2, Cooldown=60, Variation=40, Percent=20;
        public string Wave="";
        public bool Valid()=>Latency>=1 && Latency<=60000 && Duration>=0 && Duration<=3600 &&
            Failures>0&&Failures<=100 && Cooldown>=0&&Cooldown<=86400 && Variation>=1&&Variation<=5000 && Percent>=1&&Percent<=100;
    }
    internal static partial class Config
    {
        public static long FocusEnd;
        public static bool HoverInfo=true,WidgetJitter;
        public static bool FocusedAt(DateTime utc)=>utc.Ticks<FocusEnd;
        public static bool Focused=>FocusedAt(DateTime.UtcNow);
        public static void Focus(int minutes)
        {
            FocusEnd=minutes<0?DateTime.MaxValue.Ticks:minutes==0?0:DateTime.UtcNow.AddMinutes(minutes).Ticks;
        }
        public static bool ValidWave(string file)
        {
            try
            {
                if(string.IsNullOrEmpty(file) || !Path.IsPathRooted(file) || file.StartsWith("\\") ||
                    !file.EndsWith(".wav",StringComparison.OrdinalIgnoreCase) || new FileInfo(file).Length>8*1024*1024)return false;
                using(var f=new BinaryReader(File.OpenRead(file)))
                    return f.ReadUInt32()==0x46464952 && f.ReadUInt32()>28 && f.ReadUInt32()==0x45564157 &&
                           f.ReadUInt32()==0x20746d66 && f.ReadUInt32()>=16 && f.ReadUInt16()==1;
            }catch(Exception){return false;}
        }
    }

    internal sealed class AlarmEngine
    {
        sealed class Edge
        {
            public DateTime Since,Next;
            public bool Active;
        }
        readonly Edge[] state=Enumerable.Range(0,6).Select(i=>new Edge()).ToArray();
        int failed;
        bool lost;
        public static readonly string[] Names={"High latency","Connection lost","Connection restored","Packet loss","High jitter","Latency normal"};
        public void Step(Rule r,History data,DateTime utc,Action<int> emit)
        {
            if(!r.Enabled)return;
            long ms=data.Last().Value;
            void Raise(int i,bool on)
            {
                if(!on || utc<state[i].Next)return;
                state[i].Next=utc.AddSeconds(r.Cooldown);
                emit(i);
            }
            void Check(int i,double value,double limit,bool on)
            {
                var e=state[i];
                if(double.IsNaN(value) || value<=limit)
                {
                    if(e.Active && !double.IsNaN(value) && value>limit*.9)return;
                    if(i==0 && e.Active && !double.IsNaN(value))Raise(5,r.Recovery);
                    e.Active=false;e.Since=default(DateTime);return;
                }
                if(e.Since==default(DateTime))e.Since=utc;
                if(!e.Active && (utc-e.Since).TotalSeconds>=r.Duration)
                {e.Active=true;Raise(i,on);}
            }
            if(ms<0)
            {
                if(++failed>=r.Failures && !lost){lost=true;Raise(1,r.Loss);}
            }
            else
            {
                if(lost)Raise(2,r.Return);
                lost=false;failed=0;
            }
            Check(0,ms<0?double.NaN:ms,r.Latency,r.High);
            Check(4,ms<0?double.NaN:data.Rolling,r.Variation,r.Jitter);
            int count=Math.Min(data.Count,Config.Window),miss=0;
            for(int i=0;i<count;i++)if(data.Last(i).Value<0)miss++;
            Check(3,count<Config.Window?double.NaN:100d*miss/count,r.Percent,r.Packet);
        }
    }

    internal sealed class HoverCard : Form
    {
        readonly Timer lifetime=new Timer{Interval=300};
        readonly float zoom;
        Point anchor;
        int age;
        public HoverCard()
        {
            FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;TopMost=true;DoubleBuffered=true;
            using(var g=CreateGraphics())zoom=g.DpiX/96f;
            ClientSize=new Size((int)(301*zoom),(int)(176*zoom));
            using(var path=Round(0,0,Width,Height,11*zoom))Region=new Region(path);
            lifetime.Tick+=(s,e)=>{
                if(Math.Abs(Cursor.Position.X-anchor.X)>18 || Math.Abs(Cursor.Position.Y-anchor.Y)>18 || ++age>=18)Dismiss();
                else if(age%3==0)Invalidate();
            };
        }
        protected override bool ShowWithoutActivation=>true;
        protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
        public void Pop()
        {
            if(Visible || !Config.HoverInfo)return;
            anchor=Cursor.Position;age=0;
            var a=Screen.FromPoint(anchor).WorkingArea;
            Location=new Point(Math.Max(a.Left,Math.Min(a.Right-Width-8,anchor.X-Width/2)),
                anchor.Y-Height-50<a.Top?Math.Min(a.Bottom-Height,anchor.Y+50):anchor.Y-Height-50);
            BackColor=Card;Show();lifetime.Start();
        }
        public void Dismiss(){lifetime.Stop();Hide();}
        protected override void Dispose(bool d){if(d)lifetime.Dispose();base.Dispose(d);}
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;Setup(g,zoom);L.Mirror(g,301);
            var n=Config.Tray;var h=n.Stats;var r=h.Last();
            Box(g,.5f,.5f,299,174,11,Card,Border);
            Dot(g,Signal(TrayDigits.Band(r.Value)),19,22,4);
            TextAt(g,n.Name,32,8,251,26,15,Ink,true);
            TextAt(g,n.Address,17,34,268,22,12,Muted);
            TextAt(g,r.Value<0?"—":r.Value+" ms",17,56,136,35,23,Ink,true);
            TextAt(g,r.State,149,58,136,30,13,Signal(TrayDigits.Band(r.Value)),true,2);
            Line(g,Border,17,98,283,98);
            string[] headings={"Average","Jitter","Packet loss"};
            string[] values={h.Replies==0?"—":h.Mean+" ms",h.Variation,h.Loss};
            for(int i=0;i<3;i++){TextAt(g,headings[i],17+92*i,102,87,20,12,Muted);TextAt(g,values[i],17+92*i,122,87,22,13,Ink,true);}
            TextAt(g,h.Sent==0?"Waiting":Math.Max(0,(int)(DateTime.Now-r.At).TotalSeconds)+" s",17,146,101,21,12,Muted);
            TextAt(g,Config.Focused?"Focus on":"Focus off",126,146,158,21,12,Muted,false,2);
        }
    }
}
