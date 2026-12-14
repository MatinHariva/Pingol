// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pingol
{
    // HARIVA Fluid Design 1.0. All dimensions below are logical pixels.
    internal static class Hariva
    {
        public static Color Bg, Card, Raised, Border, Ink, Muted, Brand, Accent, Tint, Hover, PrimaryText, Grid;
        public static bool Dark;
        public static Font Type(int px,bool strong=false)=>Faces.Get(px,strong?600:400,false);
        public static Color C(int rgb) => TrayDigits.Hex(rgb);
        public static void Refresh()
        {
            bool dark=true;
            if(Config.Theme=="System")
            {
                try { dark=Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0; }
                catch { dark=true; }
            }
            else dark=Config.Theme=="Dark";
            Dark=dark;
            Bg=C(dark?0x111113:0xF5F5F8);
            Card=C(dark?0x1C1C20:0xFFFFFF);
            Raised=C(dark?0x202024:0xEDEDF2);
            Border=C(dark?0x303033:0xDDDDE5);
            Ink=C(dark?0xF5F5F7:0x15151A);
            Muted=C(dark?0x929299:0x5F606C);
            Grid=C(dark?0x38383F:0xE1E1E9);
            Brand=Config.UI.Accent;
            Accent=Readable(Brand,Card);
            Tint=Mix(Bg,Brand,dark?.44f:.09f);
            Hover=C(dark?0x2B2B31:0xE6E6ED);
            PrimaryText=TrayDigits.Contrast(Brand,Color.White);
        }
        public static Color Signal(int i)
        {
            return i==3?Muted:Readable(Config.UI.Bands[i],Card);
        }
        public static Color Mix(Color a,Color b,float t)
        {
            t=Math.Min(1,Math.Max(0,t));
            return Color.FromArgb((int)Math.Round(a.R+(b.R-a.R)*t),(int)Math.Round(a.G+(b.G-a.G)*t),(int)Math.Round(a.B+(b.B-a.B)*t));
        }
        public static Color Readable(Color ink,Color background)
        {
            double b=TrayDigits.Luminance(background)+.05;
            for(int i=0;i<20;i++)
            {
                var c=Mix(ink,b>.229?Color.Black:Color.White,i*.05f);
                double l=TrayDigits.Luminance(c)+.05;
                if(Math.Max(b,l)/Math.Min(b,l)>=4.5)return c;
            }
            return b>.229?Color.Black:Color.White;
        }
        public static void Wordmark(Graphics g,float x,float y,float size)
        {
            var state=g.Save();
            L.Unflip(g,x,size*3.35f);
            using(var brush=new SolidBrush(Ink))
            using(var fmt=StringFormat.GenericTypographic)g.DrawString("Pingol",Faces.Get((int)size,700,false),brush,x,y,fmt);
            g.Restore(state);
        }
        public static GraphicsPath Round(float x,float y,float w,float h,float r)
        {
            var p=new GraphicsPath();
            float d=2*Math.Min(r,Math.Min(w,h)/2);
            if(d<=0) p.AddRectangle(new RectangleF(x,y,w,h));
            else
            {
                p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
                p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);
                p.CloseFigure();
            }
            return p;
        }
        public static void Box(Graphics g,float x,float y,float w,float h,float radius, Color fill,Color edge=default(Color))
        {
            using(var p=Round(x,y,w,h,radius))
            {
                using(var brush=new SolidBrush(fill))g.FillPath(brush,p);
                if(!edge.IsEmpty)using(var pen=new Pen(edge))g.DrawPath(pen,p);
            }
        }
        public static void Line(Graphics g,Color c,float x,float y,float x2,float y2)
        {
            using(var p=new Pen(c)) g.DrawLine(p,x,y,x2,y2);
        }
        public static void Dot(Graphics g,Color c,float x,float y,float r)
        {
            using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
        }
        public static void TextAt(Graphics g,string s,float x,float y,float w,float h,int size,Color color,bool strong=false,int align=0,int weight=0)
        {
            using(var format=new StringFormat(StringFormat.GenericTypographic))
            using(var brush=new SolidBrush(color))
            {
                s=L.T(s);
                var state=g.Save();
                bool rtl=L.Unflip(g,x,w),arabic=L.Arabic(s);
                format.Alignment=(StringAlignment)(rtl!=arabic?2-align:align);
                format.LineAlignment=StringAlignment.Center;
                format.FormatFlags=StringFormatFlags.NoWrap|(arabic?StringFormatFlags.DirectionRightToLeft:0);
                format.Trimming=StringTrimming.EllipsisCharacter;
                int chosen=weight>0?weight:strong&&size>=18?700:strong?600:400;
                var font=Faces.Get(size,chosen,arabic);
                if(arabic && size>=12)
                {
                    while(size>11 && g.MeasureString(s,font,1600,format).Width>w-1)font=Faces.Get(--size,chosen,true);
                }
                g.DrawString(s,font,brush,new RectangleF(x,y,w,h),format);
                g.Restore(state);
            }
        }
        public static void Setup(Graphics g,float scale)
        {
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        }

        public static void Glyph(Graphics g,string id,float x,float y,float size,Color color)
        {
            var state=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(size/24f,size/24f);
            using(var p=new Pen(color,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            {
                Action<int[]> path=points=>{
                    var a=new Point[points.Length/2];
                    for(int i=0;i<a.Length;i++)a[i]=new Point(points[i*2],points[i*2+1]);
                    g.DrawLines(p,a);
                };
                switch(id)
                {
                    case "pulse": path(new[]{2,12,6,12,10,4,14,20,18,12,22,12});break;
                    case "stats": g.DrawLine(p,4,20,4,12);g.DrawLine(p,11,20,11,4);g.DrawLine(p,18,20,18,8);break;
                    case "settings":
                        for(int i=0;i<3;i++){int j=i==1?15:8,k=5+7*i;
                            g.DrawLine(p,2,k,j-2,k);g.DrawEllipse(p,j-2.25f,k-2.25f,4.5f,4.5f);g.DrawLine(p,j+2,k,22,k);}
                        break;
                    case "theme":g.DrawEllipse(p,3,3,18,18);using(var b=new SolidBrush(color))g.FillPie(b,6,6,12,12,90,180);break;
                    case "info":g.DrawEllipse(p,3,3,18,18);g.DrawLine(p,12,11,12,16);Dot(g,color,12,8,1);break;
                    case "mini":using(var r=Round(2,4,20,16,3))g.DrawPath(p,r);g.DrawRectangle(p,11,11,7,5);break;
                    case "target":g.DrawEllipse(p,4,4,16,16);g.DrawEllipse(p,9,9,6,6);
                        g.DrawLine(p,12,1,12,5);g.DrawLine(p,12,19,12,23);g.DrawLine(p,1,12,5,12);g.DrawLine(p,19,12,23,12);break;
                    case "clock":g.DrawEllipse(p,3,3,18,18);path(new[]{12,7,12,12,16,14});break;
                    case "down":path(new[]{5,5,19,19,8,19});g.DrawLine(p,19,19,19,8);break;
                    case "up":path(new[]{5,19,19,5,8,5});g.DrawLine(p,19,5,19,16);break;
                    case "loss":path(new[]{3,7,12,2,21,7,21,17,12,22,3,17,3,7,12,12,21,7});g.DrawLine(p,12,12,12,21);break;
                    case "avg":path(new[]{2,9,7,6,17,10,22,7});path(new[]{2,16,7,13,17,17,22,14});break;
                    case "close":g.DrawLine(p,5,5,19,19);g.DrawLine(p,5,19,19,5);break;
                    case "min":g.DrawLine(p,4,12,20,12);break;
                    case "check":path(new[]{3,12,9,18,21,5});break;
                    case "reset":g.DrawArc(p,4,4,16,16,205,296);path(new[]{4,3,4,9,10,9});break;
                    case "exit":path(new[]{10,4,4,4,4,20,10,20});g.DrawLine(p,10,12,22,12);path(new[]{17,7,22,12,17,17});break;
                    case "speaker":path(new[]{3,9,7,9,12,5,12,19,7,15,3,15,3,9});g.DrawArc(p,10,7,8,10,-55,110);g.DrawArc(p,8,4,14,16,-55,110);break;
                    case "expand":path(new[]{4,10,4,4,10,4});path(new[]{14,20,20,20,20,14});g.DrawLine(p,4,4,20,20);break;
                }
            }
            g.Restore(state);
        }
        public static void Mark(Graphics g,float x,float y,float size)
        {
            var original=g.Save();L.Unflip(g,x,size);
            Box(g,x,y,size,size,size*.265f,C(0x800020));
            var save=g.Save(); g.TranslateTransform(x,y);g.ScaleTransform(size/32f,size/32f);
            // The open counter of a P doubles as a signal returning to its origin.
            using(var p=new Pen(C(0xFFF9F7),3.1f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var path=new GraphicsPath())
            {
                path.AddLine(8,25,8,14);
                path.AddBezier(8,14,8,4,24,4,24,14);
                path.AddBezier(24,14,24,18,21,21,17,21);
                path.AddLine(17,21,14,21);
                g.DrawPath(p,path);
                Dot(g,C(0xFFF9F7),16,14,2.4f);
            }
            g.Restore(save);g.Restore(original);
        }
    }

    internal sealed class ActionButton : Button
    {
        public string GlyphName, Kind;
        public bool Active;
        public float ScaleFactor;
        float heat,travel;
        bool hot,down,ready;
        readonly Motion hover=new Motion(),slide=new Motion();
        public ActionButton()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            UseVisualStyleBackColor=false;
            Cursor=Cursors.Hand;
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){hover.Dispose();slide.Dispose();}
            base.Dispose(disposing);
        }
        void Animate()
        {
            float a=heat,b=down?1:hot?.64f:0;
            hover.Start(120,t=>{heat=a+(b-a)*t;Invalidate();});
        }
        public void SetToggle(bool value)
        {
            Active=value;
            float a=travel,b=value?1:0;
            slide.Start(155,t=>{travel=a+(b-a)*t;Invalidate();});
        }
        protected override void OnMouseEnter(EventArgs e){ hot=true;Animate();base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e){ hot=down=false;Animate();base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e){ down=true;Animate();base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e){ down=false;Animate();base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            if(!ready){travel=Active?1:0;ready=true;}
            var g=e.Graphics;
            g.Clear(Kind=="swatch" ? Hariva.Card : BackColor);
            Hariva.Setup(g,ScaleFactor);
            float w=Width/ScaleFactor,h=Height/ScaleFactor;
            L.Mirror(g,w);
            bool nav=Kind=="nav",primary=Kind=="primary",segment=Kind=="seg";
            var fg=primary ? Hariva.PrimaryText : Active ? Hariva.Ink :
                (nav || segment || Kind=="bare") && !hot ? Hariva.Muted : Hariva.Ink;
            var fill=primary ? Hariva.Brand : Active ? Hariva.Tint : Kind=="normal" || segment ? Hariva.Raised : BackColor;
            fill=Hariva.Mix(fill,primary||Active?Hariva.Ink:Hariva.Hover,heat*(primary||Active?.16f:1f));
            Color edge=Focused && ShowFocusCues ? Hariva.Accent : Kind=="normal"?Hariva.Border:segment&&Active?Hariva.Mix(Hariva.Accent,Hariva.Card,.41f):Color.Empty;
            if(Kind=="foot")
            {
                Hariva.TextAt(g,Text,0,0,w,h,10,hot?Hariva.Accent:Hariva.Muted,false,2);
                return;
            }
            if(Kind=="choice")
            {
                Hariva.Box(g,1,1,w-2,h-2,7,Hariva.Mix(Hariva.Raised,Hariva.Hover,heat),hot?Hariva.Accent:Hariva.Border);
                Hariva.TextAt(g,Text,11,0,w-38,h,13,Hariva.Ink,true);
                using(var p=new Pen(Hariva.Muted,1.5f)){g.DrawLine(p,w-21,h/2-2,w-17,h/2+2);g.DrawLine(p,w-17,h/2+2,w-13,h/2-2);}
                return;
            }
            if(Kind=="toggle")
            {
                Hariva.Box(g,2,3,w-4,h-6,11,Hariva.Mix(Hariva.Grid,Hariva.Brand,travel),hot?Hariva.Accent:edge);
                Hariva.Dot(g,Hariva.Mix(Hariva.Ink,Hariva.PrimaryText,travel),12+(w-24)*travel,h/2,6+heat*.7f);
                return;
            }
            if(Kind=="swatch") {Hariva.Box(g,2,2,w-4,h-4,7,BackColor,hot?Hariva.Ink:Hariva.Border);return;}
            Hariva.Box(g,1,1,w-2,h-2,segment?7:8,fill,edge);
            if(GlyphName!=null)
            {
                int size=nav?20:17;
                var savedGlyph=g.Save();if(L.Fa && GlyphName=="check")L.Unflip(g,10,size);
                Hariva.Glyph(g,GlyphName,Text.Length==0?(w-size)/2:nav?13:10,(h-size)/2,size,fg);g.Restore(savedGlyph);
            }
            if(Text.Length!=0)
            {
                int left=GlyphName==null?0:nav?43:34;
                Hariva.TextAt(g,Text,left,0,w-left-(left>0?4:0),h,nav?14:13,fg,true,left==0?1:0,nav?500:600);
            }
        }
    }
}
