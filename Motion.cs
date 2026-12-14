// SPDX-License-Identifier: MIT
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pingol
{
    // One-shot tweens. There is no global animation loop or idle frame timer.
    internal sealed class Motion : IDisposable
    {
        [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint code,uint n,out int enabled,uint flags);
        public static bool Enabled
        {
            get
            {
                int enabled;
                return Config.UI.Fluid && !SystemInformation.HighContrast &&
                    SystemParametersInfo(0x1042,0,out enabled,0) && enabled!=0;
            }
        }
        Timer timer;
        readonly Stopwatch clock=new Stopwatch();
        Action<float> paint;
        int ms;
        public void Start(int duration,Action<float> apply)
        {
            if(timer!=null)timer.Stop();
            if(!Enabled){apply(1);return;}
            if(timer==null){timer=new Timer{Interval=15};timer.Tick+=Tick;}
            ms=duration;paint=apply;clock.Restart();timer.Start();apply(0);
        }
        void Tick(object sender,EventArgs e)
        {
            float t=Math.Min(1,clock.ElapsedMilliseconds/(float)ms);
            if(t>=1 || !Enabled)
            {
                timer.Stop();clock.Stop();var last=paint;paint=null;last?.Invoke(1);
            }
            else paint?.Invoke(1-(1-t)*(1-t)*(1-t));
        }
        public void Dispose(){timer?.Dispose();timer=null;paint=null;}
    }

    internal sealed class Transition : Control
    {
        readonly Bitmap before,after;
        readonly int direction;
        readonly Motion motion=new Motion();
        float fraction;
        public Transition(Bitmap oldPage,Bitmap newPage,Rectangle bounds,int sign)
        {
            before=oldPage;after=newPage;direction=sign;
            Bounds=bounds;Enabled=false;TabStop=false;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
            base.WndProc(ref m);
        }
        public void Play()=>motion.Start(195,t=>{fraction=t;if(t>=1)Dispose();else Invalidate();});
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            g.Clear(Hariva.Bg);
            g.DrawImageUnscaled(after,-Left,-Top+(int)Math.Round(direction*(1-fraction)*7));
            using(var attr=new ImageAttributes())
            {
                attr.SetColorMatrix(new ColorMatrix{Matrix33=1-fraction});
                g.DrawImage(before,new Rectangle(0,-(int)Math.Round(direction*6*fraction),Width,Height),Left,Top,Width,Height,GraphicsUnit.Pixel,attr);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){motion.Dispose();before.Dispose();after.Dispose();}
            base.Dispose(disposing);
        }
    }

    internal sealed class Level : Control
    {
        readonly int min,max;
        readonly Action<int> changed,commit;
        int value;
        float heat;
        readonly Motion motion=new Motion();
        public Level(int low,int high,int start,Action<int> onChange,Action<int> onCommit)
        {
            min=low;max=high;value=start;changed=onChange;commit=onCommit;
            TabStop=true;AccessibleRole=AccessibleRole.Slider;Cursor=Cursors.Hand;BackColor=Hariva.Card;
            SetStyle(ControlStyles.Selectable|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
        }
        void Set(int n)
        {
            value=Math.Max(min,Math.Min(max,n));Invalidate();changed(value);
        }
        void Adjust(int x)=>Set(min+(int)Math.Round((max-min)*(x-12d)/(Width-24d)));
        protected override void OnMouseDown(MouseEventArgs e){Focus();Capture=true;Adjust(e.X);}
        protected override void OnMouseMove(MouseEventArgs e){if(Capture)Adjust(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){Capture=false;commit?.Invoke(value);}
        protected override bool IsInputKey(Keys k)=>k==Keys.Left||k==Keys.Right||base.IsInputKey(k);
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if(e.KeyCode==Keys.Left || e.KeyCode==Keys.Right){Set(value+(e.KeyCode==Keys.Left?-1:1));commit?.Invoke(value);}
            base.OnKeyDown(e);
        }
        protected override void OnMouseEnter(EventArgs e){motion.Start(125,t=>{heat=t;Invalidate();});}
        protected override void OnMouseLeave(EventArgs e){motion.Start(125,t=>{heat=1-t;Invalidate();});}
        protected override void Dispose(bool d){if(d)motion.Dispose();base.Dispose(d);}
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;Hariva.Setup(g,1);
            float y=Height/2f,x=12+(Width-24f)*(value-min)/(max-min);
            Hariva.Box(g,12,y-2,Width-24,4,2,Hariva.Grid);
            if(x>12)Hariva.Box(g,12,y-2,x-12,4,2,Hariva.Accent);
            Hariva.Dot(g,Hariva.Accent,x,y,7+heat*2);Hariva.Dot(g,Hariva.Card,x,y,4);
            if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,ClientRectangle);
        }
    }
}
