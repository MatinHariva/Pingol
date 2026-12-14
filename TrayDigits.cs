// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Pingol
{
    // One instance per native icon size. Outlines, brushes and cell metrics are
    // prepared once. Each completed sample needs only a handful of vector fills.
    internal sealed class TrayDigits : IDisposable
    {
        public static Color Hex(int rgb) => Color.FromArgb(unchecked((int)0xff000000) | rgb);
        public static readonly Color[] Background = { Hex(0x4ADE80), Hex(0xFFB347), Hex(0xC62828), Hex(0x374151) };
        public static readonly Color[] Inks = { Hex(0x102A17), Hex(0x302000), Color.White, Hex(0xF9FAFB) };
        public static int Band(long ms) => Config.UI.Band(ms);
        public static string Label(long ms) => ms < 0 ? "OFF" : ms > 1000 ? "1000+" : ms.ToString();

        public static double Luminance(Color color)
        {
            Func<double,double> linear = c => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
            return .2126 * linear(color.R / 255d) + .7152 * linear(color.G / 255d) + .0722 * linear(color.B / 255d);
        }

        public static Color Contrast(Color bg, Color preferred)
        {
            double a = Luminance(bg) + .05, b = Luminance(preferred) + .05;
            if (Math.Max(a,b) / Math.Min(a,b) >= 4.5) return preferred;
            return a > .229 ? Color.Black : Color.White;
        }

        readonly GraphicsPath tile;
        readonly GraphicsPath[,] digits=new GraphicsPath[4,10];
        readonly GraphicsPath thousand=new GraphicsPath(FillMode.Alternate);
        readonly GraphicsPath off,offSmall,plus;
        readonly SolidBrush[] paper=new SolidBrush[4], ink=new SolidBrush[4];
        readonly float scale;
        readonly Bitmap glass;
        readonly bool polished;
        readonly Look look;
        readonly Pen[] outlines=new Pen[4];
        public TrayDigits(int size):this(size,Config.UI) {}
        public TrayDigits(int size, Look options)
        {
            look=options;
            polished=look.Glass && look.Numbers && look.Style==0;
            scale=size/16f;
            if(polished)glass=Glass(size,look.Back,look.Opacity);
            tile=look.Style==1 && look.Numbers ? Hariva.Round(0,scale,size,14*scale,6*scale) : Hariva.Round(0,0,size,size,(polished?3.9f:3.55f)*scale);
            using(var face=new Font(look.Font==0?"Segoe UI Semibold":"Segoe UI",100,look.Font==1?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var bold=new Font(look.Font==2?"Segoe UI Semibold":"Segoe UI",100,look.Font==2?FontStyle.Regular:FontStyle.Bold,GraphicsUnit.Pixel))
            {
                for(int i=0;i<4;i++)
                {
                    Color bg=look.Style==0?look.Bands[i]:look.Back;
                    int alpha=look.Style==2?0:look.Opacity*255/100;
                    Color text=look.Style!=0 && look.Text[i]==Inks[i]?look.Bands[i]:look.Text[i];
                    if(look.Contrast && look.Style==0) text=Contrast(bg,text);
                    if(look.Contrast && look.Style==1)
                        text=Hariva.Readable(text,bg);
                    paper[i]=new SolidBrush(Color.FromArgb(alpha,bg));
                    if(polished)
                    {
                        text=GlassInk(look,i);
                        if(look.Contrast)text=Hariva.Readable(text,look.Back);
                    }
                    ink[i]=new SolidBrush(text);
                    if(polished)outlines[i]=new Pen(Color.FromArgb(224,5,6,9),.94f){LineJoin=LineJoin.Round};
                    else if(alpha<165)
                        outlines[i]=new Pen(Color.FromArgb(190,Luminance(text)>.24?Color.Black:Color.White),.82f){LineJoin=LineJoin.Round};
                }
                for(int n=0;n<10;n++)
                {
                    string digit=n.ToString();
                    digits[0,n]=Fit(face,digit,n==1?5.35f:9.6f,polished?14:13.4f);
                    digits[1,n]=Fit(face,digit,n==1?4f:6.55f,polished?13:12.25f);
                    digits[2,n]=Fit(bold,digit,n==1?3.05f:4.25f,polished?12.1f:10.6f);
                    digits[3,n]=Fit(bold,digit,n==1?2.5f:3.85f,6);
                }
                off=Fit(bold,"OFF",13.5f,6);
                offSmall=Fit(bold,"OFF",11,4.6f);
            }

            // At 16 px a scaled font would close the counters of the three zeros.
            // Hint their stems to pixel boundaries, retaining curved terminals.
            thousand.AddPolygon(new[]{new PointF(1,1.3f),new PointF(2.2f,0),new PointF(3,0),
                new PointF(3,10),new PointF(1.85f,10),new PointF(1.85f,1.8f),new PointF(1,2.4f)});
            for(int x=4;x<=12;x+=4)
            {
                using(var outer=Hariva.Round(x,0,3,10,1.5f))thousand.AddPath(outer,false);
                using(var inner=Hariva.Round(x+1.04f,1.16f,.92f,7.68f,.46f))thousand.AddPath(inner,false);
            }
            plus=new GraphicsPath(FillMode.Winding);
            // Snap the raised cross to complete pixels at the smallest tray size.
            plus.AddRectangle(new RectangleF(10,2,5,1));
            plus.AddRectangle(new RectangleF(12,0,1,5));
        }

        public static Color GlassInk(Look ui,int band)
        {
            if(ui.Text[band]!=Inks[band])return ui.Text[band];
            if(ui.Bands[band]!=Background[band])return ui.Bands[band];
            return Hex(band==0?0x43FF51:band==1?0xFFAB32:band==2?0xFF535A:0xCDD1D7);
        }

        // A single, status-independent glass surface. Coordinates use a 16 DIP
        // grid. Only the specular edge approaches opacity, even at full strength.
        static Bitmap Glass(int size,Color color,int strength)
        {
            var b=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            double unit=16d/size;
            double Sat(double t)=>Math.Min(1,Math.Max(0,t));
            double Bell(double t)=>Math.Exp(-t*t);
            Color core=Hariva.Mix(color,Hex(0x0B0B11),.50f);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                double u=(x+.5)*unit,v=(y+.5)*unit;
                double dx=Math.Abs(u-8)-4.2,dy=Math.Abs(v-8)-4.2;
                double d=3.8-Math.Sqrt(Math.Pow(Math.Max(0,dx),2)+Math.Pow(Math.Max(0,dy),2))-Math.Min(Math.Max(dx,dy),0);
                double cover=Sat(.5+d/unit);
                if(cover<=0)continue;
                double rim=Bell((d-.41)/Math.Max(.30,.46*unit));
                double glint=Bell((u-3.1)/2)*Bell((v-1)/1.2)+Bell((u-13.2)/2.3)*Bell((v-15)/1.4);
                double shine=.07*Bell((u+v-11)*.39)+.14*Sat((7.2-v-.39*u)*1.5);
                double warm=Sat(.40+.30*Math.Cos(.48*u+.25*v)+.25*glint);
                Color edge=Hariva.Mix(Hex(0xFBFDFF),Hex(0xFF8038),(float)warm);
                Color surface=Hariva.Mix(core,Color.White,(float)shine);
                surface=Hariva.Mix(surface,edge,(float)(rim*(.48+.38*glint)));
                int alpha=(int)Math.Round(strength*.01*cover*Math.Min(248,109+24*Sat(v/16)+rim*(55+75*glint)));
                b.SetPixel(x,y,Color.FromArgb(alpha,surface));
            }
            return b;
        }

        static GraphicsPath Fit(Font font,string text,float width,float height)
        {
            var path=new GraphicsPath();
            using(var format=StringFormat.GenericTypographic)
                path.AddString(text,font.FontFamily,(int)font.Style,100,PointF.Empty,format);
            var b=path.GetBounds();
            float sx=width/b.Width, sy=height/b.Height;
            using(var m=new Matrix(sx,0,0,sy,-width/2-b.X*sx,-b.Y*sy))path.Transform(m);
            return path;
        }

        public void Begin(Graphics g,Brush background)
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.FillPath(background,tile);
        }

        public void Draw(Graphics g,long ms,long seconds)
        {
            int band=look.Band(ms);
            if(look.Style==3 && look.Numbers)
            {
                g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
                float r=look.DotSize*scale/2f;
                if(look.Opacity<100)Hariva.Dot(g,Color.FromArgb((100-look.Opacity)*255/100,look.Back),8*scale,8*scale,8*scale);
                if(look.Ring)Hariva.Dot(g,Contrast(look.Bands[band],Color.White),8*scale,8*scale,r);
                Hariva.Dot(g,look.Bands[band],8*scale,8*scale,r-(look.Ring?scale:0));
                return;
            }
            if(polished)
            {
                g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImageUnscaled(glass,0,0);
            }
            else Begin(g,paper[band]);
            void Put(GraphicsPath path)
            {
                if(outlines[band]!=null)g.DrawPath(outlines[band],path);
                g.FillPath(ink[band],path);
            }
            g.ScaleTransform(scale,scale);
            try
            {
                if(ms>=1000)
                {
                    if(ms>1000)Put(plus);
                    g.TranslateTransform(0,ms>1000?5.25f:polished?1.8f:3f);
                    if(polished && ms==1000)g.ScaleTransform(1,1.24f);
                    Put(thousand);
                    return;
                }
                bool offline=ms<0;
                if(offline)
                {
                    g.TranslateTransform(8,seconds<0?5:1.75f);
                    Put(seconds<0?off:offSmall);
                    if(seconds<0)return;
                    g.TranslateTransform(-8,-1.75f);
                    ms=Math.Min(999,seconds);
                }
                int count=ms<10?1:ms<100?2:3;
                int style=offline?3:count-1;
                float step=count==2 && !offline?7.3f:5;
                float top=offline?8:polished?(count==1?1:count==2?1.5f:1.95f):count==1?1.3f:count==2?1.875f:2.7f;
                g.TranslateTransform(8+(count-1)*step/2,top);
                for(int i=0;i<count;i++)
                {
                    Put(digits[style,(int)(ms%10)]);
                    g.TranslateTransform(-step,0);
                    ms/=10;
                }
            }
            finally {g.ResetTransform();}
        }
        public void Dispose()
        {
            glass?.Dispose();
            foreach(var p in digits)p.Dispose();
            foreach(var pen in outlines)pen?.Dispose();
            foreach(var b in ink)b.Dispose();
            foreach(var b in paper)b.Dispose();
            off.Dispose();offSmall.Dispose();plus.Dispose();tile.Dispose();thousand.Dispose();
        }
    }
}
