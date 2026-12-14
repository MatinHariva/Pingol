// SPDX-License-Identifier: MIT
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed class MiniWindow : ShellForm
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
        readonly Motion fade=new Motion();
        readonly float dpi;
        bool resizing,closing;
        int downX,downWidth;
        readonly ActionButton open,close;
        public MiniWindow(NotificationIcon app):base(app,200,110)
        {
            Compact=true;ShowInTaskbar=false;dpi=Zoom;
            StartPosition=FormStartPosition.Manual;
            Text="Pingol widget";
            open=ButtonAt(0,0,24,24,"","bare",()=>App.ShowPage(0),"expand",false,"Open Pingol");
            close=ButtonAt(0,0,24,24,"","bare",App.ToggleMini,"close",false,"Hide widget");
            Apply();
            if(Motion.Enabled)Opacity=.1;
            Shown+=(s,e)=>fade.Start(155,t=>Opacity=(.1+.9*t)*Config.WidgetOpacity/100d);
            ResizeEnd+=(s,e)=>Remember();
        }
        public void Dismiss()
        {
            if(closing)return;
            closing=true;
            var opacity=Opacity;
            fade.Start(120,t=>{if(t==1)Close();else Opacity=opacity*(1-t);});
        }
        protected override void Dispose(bool d){if(d)fade.Dispose();base.Dispose(d);}
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if(!closing && e.CloseReason==CloseReason.UserClosing)
            {
                e.Cancel=true;BeginInvoke((Action)App.ToggleMini);return;
            }
            base.OnFormClosing(e);
        }
        void Remember(){Config.WidgetX=Left;Config.WidgetY=Top;App.Save();}
        public void Apply()
        {
            Zoom=dpi*Config.WidgetWidth/200f;
            ClientSize=new Size(Px(W),Px(H));
            using(var path=Round(0,0,Width,Height,Px(15)))Region=new Region(path);
            var proposed=new Rectangle(Config.WidgetX,Config.WidgetY,Width,Height);
            var area=Screen.PrimaryScreen.WorkingArea;
            if(Config.WidgetX!=int.MinValue)
            {
                var screen=Screen.FromRectangle(proposed).WorkingArea;
                if(screen.IntersectsWith(proposed))area=screen;
            }
            Location=Config.WidgetX==int.MinValue?new Point(area.Right-Width-22,area.Bottom-Height-22):
                new Point(Math.Max(area.Left,Math.Min(area.Right-Width,proposed.X)),Math.Max(area.Top,Math.Min(area.Bottom-Height,proposed.Y)));
            TopMost=Config.Top;
            Opacity=Config.WidgetOpacity/100d;
            int style=GetWindowLong(Handle,-20)|0x80000;
            SetWindowLong(Handle,-20,Config.PassThrough && Config.Display==2 ? style|0x20 : style&~0x20);
            open.ScaleFactor=close.ScaleFactor=Zoom;
            open.Bounds=new Rectangle(Px(X(140,24)),Px(6),Px(24),Px(24));
            close.Bounds=new Rectangle(Px(X(166,24)),Px(6),Px(24),Px(24));
            Restyle();
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if(e.Button==MouseButtons.Right){App.ShowPage(2);return;}
            if(Config.Locked)return;
            if((L.Fa?e.X<Px(19):e.X>Width-Px(19)) && e.Y>Height-Px(19))
            {
                resizing=Capture=true;downX=MousePosition.X;downWidth=Config.WidgetWidth;return;
            }
            base.OnMouseDown(e);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if(resizing && Capture)
            {
                Config.WidgetWidth=Math.Max(170,Math.Min(360,downWidth+(int)((MousePosition.X-downX)/dpi)));
                Apply();
            }
            Cursor=!Config.Locked && (L.Fa?e.X<Px(19):e.X>Width-Px(19)) && e.Y>Height-Px(19)?Cursors.SizeNWSE:Config.Locked?Cursors.Default:Cursors.SizeAll;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if(resizing){resizing=Capture=false;Remember();}
            base.OnMouseUp(e);
        }
        public override void Restyle(){foreach(Control c in Controls)c.BackColor=Bg;base.Restyle();}
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;var sample=Config.Widget.Stats.Last();
            Color color=Signal(TrayDigits.Band(sample.Value));
            Dot(g,color,18,18,3.8f);
            TextAt(g,sample.State,30,6,109,24,12,Ink,true);
            string value=sample.Value<0?"—":sample.Value.ToString();
            float y=Config.Host || Config.Graph?24:33;
            TextAt(g,value,13,y,157,49,36,Ink,true);
            float width=g.MeasureString(value,Type(36,true),200,StringFormat.GenericTypographic).Width;
            TextAt(g,"ms",20+width,y+15,38,25,14,Muted);
            if(Config.Host)TextAt(g,App.IsTest?"Simulated":Config.Widget.Address,15,Config.WidgetJitter?61:73,Config.Graph?85:164,24,12,Muted);
            if(Config.WidgetJitter)TextAt(g,"J  "+Config.Widget.Stats.Variation,15,82,91,19,11,Muted);
            if(Config.Graph)
            {
                int count=Math.Min(24,Config.Widget.Stats.Count);
                long peak=1;
                for(int i=0;i<count;i++)peak=Math.Max(peak,Config.Widget.Stats.Last(i).Value);
                PointF? prev=null;
                using(var pen=new Pen(Accent,1.7f){LineJoin=System.Drawing.Drawing2D.LineJoin.Round})
                for(int i=0;i<count;i++)
                {
                    long n=Config.Widget.Stats.Last(i).Value;
                    if(n<0){prev=null;continue;}
                    var point=new PointF(182-i*(Config.Host?3.35f:7.15f),96-24f*n/peak);
                    if(prev.HasValue)g.DrawLine(pen,prev.Value,point);
                    if(i==0)Dot(g,color,point.X,point.Y,2.4f);
                    prev=point;
                }
            }
            if(!Config.Locked){Line(g,Muted,183,104,194,93);Line(g,Muted,189,104,194,99);}
            Readout=value;Drawn=Stopwatch.GetTimestamp();
        }
    }
}
