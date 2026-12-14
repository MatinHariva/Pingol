// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed partial class Setting
    {
        static void Panel(Graphics g,int top,int height)
        {
            Box(g,231,top,626,height,11,Card,Border);
        }
        static void Caption(Graphics g,string t,int x,int y,int w)
        {
            TextAt(g,t,x,y,w,22,13,Muted);
        }
        static void Heading(Graphics g,string t,int x,int y,int w)
        {
            TextAt(g,t,x,y,w,24,15,Ink,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            Mark(g,19,13,28);
            Wordmark(g,58,14,20);
            TextAt(g,"01",135,13,39,28,12,Muted,true);
            Box(g,7,rail-10,3.5f,20,1.75f,Accent);
            if(App.IsTest) TextAt(g,"Simulation",667,13,110,28,12,Muted,false,2);
            Line(g,Border,0,54,W,54); Line(g,Border,206,54,206,H);
            Line(g,Border,25,304,181,304); Line(g,Border,25,500,181,500);
            TextAt(g,Titles[page],230,72,425,42,26,Ink,true);
            if(Config.Focused)TextAt(g,"Focus on",447,11,166,32,13,Accent,true,1);
            switch(page)
            {
                case 0: Overview(g);break;
                case 1: Statistics(g);break;
                case 2: SettingsPage(g);break;
                case 3: AppearancePage(g);break;
                case 4: About(g);break;
                case 5: Connections(g);break;
                case 6: LogPage(g);break;
                case 7: AlarmPage(g);break;
            }
        }

        void Overview(Graphics g)
        {
            History data=App.Data;
            var latest=data.Last();
            Color signal=Signal(TrayDigits.Band(latest.Value));
            string state=latest.Value>Config.UI.Medium ? "High latency" : latest.Value>Config.UI.Low ? "Moderate" : latest.State;
            int width=state.Length>10?127:115;
            Box(g,857-width,78,width,30,15,Color.FromArgb(Dark?25:22,signal));
            Dot(g,signal,874-width,93,4);
            TextAt(g,state,888-width,78,width-36,30,13,signal,true);
            Panel(g,132,303);
            TextAt(g,"Current latency",255,151,275,23,14,Muted);
            string value=latest.Value<0 ? "—" : latest.Value.ToString();
            TextAt(g,value,253,169,252,67,52,Ink,true);
            Readout=value;Drawn=System.Diagnostics.Stopwatch.GetTimestamp();
            float measured=g.MeasureString(value,Type(52,true),400,StringFormat.GenericTypographic).Width;
            TextAt(g,"ms",262+measured,193,52,35,20,Muted);
            Glyph(g,"target",524,163,17,Muted);Glyph(g,"clock",524,199,17,Muted);
            Caption(g,"Target host",551,160,103);
            Caption(g,"Interval",551,196,103);
            TextAt(g,"Jitter",429,194,83,18,12,Muted);
            TextAt(g,data.Variation,429,212,88,22,14,Ink,true);
            TextAt(g,Config.GetIPName,648,160,183,22,14,Ink,true,2);
            TextAt(g,Config.Delay+" ms",648,196,183,22,14,Ink,true,2);
            Line(g,Border,255,247,833,247);
            Heading(g,"Latency history",255,262,180);
            Chart(g,data);
            string[] names={"Minimum","Average","Maximum","Packet loss"};
            string[] icons={"down","avg","up","loss"};
            string[] labels={data.Low,data.Mean,data.High,data.Loss};
            for(int i=0;i<4;i++)
            {
                int x=231+i*159;
                Box(g,x,451,149,109,11,Card,Border);
                Glyph(g,icons[i],x+16,471,17,Muted);
                TextAt(g,names[i],x+40,467,104,24,13,Muted);
                int font=labels[i].Length>5 ? 21 : 26;
                TextAt(g,labels[i],x+16,498,116,43,font,Ink,true);
                if(i!=3 && labels[i]!="—")
                {
                    float m=g.MeasureString(labels[i],Type(font,true),180,StringFormat.GenericTypographic).Width;
                    TextAt(g,"ms",x+22+m,505,32,33,14,Muted);
                }
            }
        }

        void Chart(Graphics g,History data)
        {
            int shown=Math.Min(samples,data.Count);
            long max=0;
            for(int i=0;i<shown;i++) max=Math.Max(max,data.Last(i).Value);
            int step=max<=25?10:max<=60?25:max<=130?50:max<=270?100:max<=675?250:max<=1350?500:1000;
            int ceiling=Math.Max(step*3,(int)Math.Ceiling(max*1.08/(step*3))*step*3);
            const float left=306,right=829,baseline=389,height=82;
            using(var pen=new Pen(Grid,1){DashPattern=new float[]{3,4}})
            for(int i=0;i<4;i++)
            {
                float y=baseline-height*i/3;
                g.DrawLine(pen,left,y,right,y);
                TextAt(g,(ceiling*i/3).ToString(),247,y-10,46,20,12,Muted,false,2);
            }
            TextAt(g,"Last "+samples+" probes",left,394,146,28,12,Muted);
            TextAt(g,"Latest",735,394,98,28,12,Muted,false,2);
            if(shown==0)
            {
                TextAt(g,"Waiting for a reply",374,329,360,40,14,Muted,false,1);
                return;
            }
            using(var pen=new Pen(Accent,2){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
            using(var fill=new LinearGradientBrush(new PointF(0,baseline-height),new PointF(0,baseline+1),
                Color.FromArgb(Dark?55:48,Accent),Color.FromArgb(3,Accent)))
            {
                var points=new System.Collections.Generic.List<PointF>();
                for(int i=shown-1;i>=-1;i--)
                {
                    long ms=i<0?-1:data.Last(i).Value;
                    float x=right-i*(right-left)/(samples-1);
                    if(ms>=0) points.Add(new PointF(x,baseline-(height-1)*ms/ceiling));
                    if(ms<0)
                    {
                        if(points.Count>1)
                        {
                            var line=points.ToArray();
                            points.Add(new PointF(line[line.Length-1].X,baseline));
                            points.Add(new PointF(line[0].X,baseline));
                            g.FillPolygon(fill,points.ToArray());
                            g.DrawLines(pen,line);
                        }
                        else if(points.Count==1) Dot(g,Accent,points[0].X,points[0].Y,2);
                        if(i<0 && points.Count>0)
                        {
                            var end=points[points.Count>1?points.Count-3:0];
                            Dot(g,Color.FromArgb(48,Accent),end.X,end.Y,7);
                            Dot(g,Signal(TrayDigits.Band(data.Last().Value)),end.X,end.Y,3.8f);
                        }
                        if(i>=0)Dot(g,Muted,x,baseline,1.8f);
                        points.Clear();
                    }
                }
            }
        }

        void Statistics(Graphics g)
        {
            var data=App.Data;
            Panel(g,132,103);
            string[] labels={"Sent","Received","Lost","Jitter"};
            string[] values={data.Sent.ToString("N0"),data.Replies.ToString("N0"),(data.Sent-data.Replies).ToString("N0"),
                data.Pairs==0?"—":((double)data.JitterSum/data.Pairs).ToString("0.#")+" ms"};
            for(int i=0;i<4;i++)
            {
                int x=254+154*i;
                if(i>0)Line(g,Border,x-21,153,x-21,214);
                Caption(g,labels[i],x,149,125);
                TextAt(g,values[i],x,175,132,40,values[i].Length>8?17:23,Ink,true);
            }
            Panel(g,251,119);
            Heading(g,"Response distribution",254,267,230);
            TextAt(g,data.Variation,486,267,90,23,13,Ink,true,2);TextAt(g,"Rolling jitter",425,267,94,23,12,Muted);
            TextAt(g,data.Loss+" packet loss",617,268,216,22,13,Muted,false,2);
            int start=255;
            Box(g,start,305,578,8,4,Grid);
            for(int i=0;i<4;i++)
            {
                int width=(int)Math.Round(578d*data.Bands[i]/Math.Max(1,data.Sent));
                if(width>1)Box(g,start,305,width-1,8,3,Signal(i));
                start+=width;
                int x=255+149*i;
                Dot(g,Signal(i),x+4,339,4);
                string name=i==3?"Lost":Config.UI.Range(i)+" ms";
                TextAt(g,name,x+14,325,85,28,name.Length>9?11:12,Muted);
                TextAt(g,(100d*data.Bands[i]/Math.Max(1,data.Sent)).ToString("0.#")+"%",x+99,325,43,28,12,Ink,true);
            }
            Panel(g,386,174);
            Heading(g,"Latest probes",254,401,200);
            TextAt(g,"ICMP   /   "+Config.GetIPName,460,402,373,22,13,Muted,false,2);
            if(data.Count==0)Caption(g,"Waiting for probes",255,465,300);
            for(int i=0;i<Math.Min(4,data.Count);i++)
            {
                var p=data.Last(i);int y=432+i*29;
                Line(g,Border,255,y,833,y);
                TextAt(g,p.At.ToString("HH:mm:ss.fff"),255,y,145,28,13,Muted);
                Dot(g,Signal(TrayDigits.Band(p.Value)),455,y+14,3.5f);
                TextAt(g,p.Value<0?p.State:"Reply received",470,y,173,28,13,Ink);
                TextAt(g,p.Value<0?"—":p.Value+" ms",696,y,136,28,14,Ink,true,2);
            }
        }

        void SettingsPage(Graphics g)
        {
            if(settingsTab==3){General(g);return;}
            if(settingsTab==1){Thresholds(g);return;}
            if(settingsTab==2){WidgetPage(g);return;}
            Panel(g,175,118);
            Heading(g,"Target host",255,185,180);
            Caption(g,feedback.Length>0?feedback:"IPv4 or IPv6 address",255,208,204);
            Box(g,466,190,278,36,7,Raised,badAddress?Accent:Border);
            Line(g,Border,255,236,833,236);
            Heading(g,"Poll interval",255,251,155);
            Panel(g,305,147);
            Heading(g,"Notifications",255,311,165);
            TextAt(g,"Sound",642,311,116,22,12,Muted,false,1);
            TextAt(g,"Banner",777,311,65,22,12,Muted,false,1);
            for(int i=0;i<3;i++)
            {
                if(i>0)Line(g,Border,255,332+i*38,833,332+i*38);
                TextAt(g,AlertNames[i],255,337+i*38,283,28,14,Ink);
            }
            Panel(g,464,96);
            Heading(g,"Start Pingol automatically with Windows",255,477,478);
            Line(g,Border,255,511,833,511);
            TextAt(g,"Start minimized to system tray",255,521,360,24,14,Ink);
            TextAt(g,"At sign-in",625,522,140,22,12,Muted,false,2);
        }

        void Thresholds(Graphics g)
        {
            Panel(g,175,82);Heading(g,"Preset",255,181,160);
            Panel(g,270,290);
            Caption(g,"Latency range",255,276,150);Caption(g,"From",400,276,80);
            Caption(g,"Through",530,276,120);Caption(g,"Color",715,276,80);
            bool ok=ReadBounds(out int a,out int b);
            for(int i=0;i<3;i++)
            {
                int y=305+54*i;
                if(i>0)Line(g,Border,255,y-15,833,y-15);
                Heading(g,new[]{"Good","Medium","High"}[i],255,y,142);
                TextAt(g,i==0?"0":ok?((i==1?a:b)+1).ToString():"—",400,y,78,24,14,Ink);
                if(i<2)Box(g,530,y-5,94,34,7,Raised,ok?Border:Accent);
                else TextAt(g,"1000",541,y,78,24,14,Ink);
                Caption(g,"ms",637,y,48);Caption(g,Look.Hex(bands[i]),715,y,75);
            }
            Caption(g,"Above 1000 ms, the tray shows 1000+ in the high range color.",255,459,579);
            Line(g,Border,255,493,833,493);
            Caption(g,!ok?"Enter two increasing limits from 0 to 999.":notice!=""?notice:"Every value belongs to one range.",255,517,380);
        }
        void WidgetPage(Graphics g)
        {
            Panel(g,175,82);Heading(g,"Show latency on",255,181,300);
            Panel(g,267,88);
            Heading(g,"Widget width",255,274,232);Heading(g,"Background opacity",255,320,232);
            TextAt(g,Config.WidgetWidth+" px",775,274,58,24,13,Muted,false,2);
            TextAt(g,Config.WidgetOpacity+"%",775,320,58,24,13,Muted,false,2);
            Panel(g,368,192);
            Heading(g,"Always on top",255,387,216);Heading(g,"Lock position",562,387,218);
            Heading(g,"Show graph",255,438,216);Heading(g,"Show target",562,438,218);
            Line(g,Border,255,424,833,424);Line(g,Border,255,475,833,475);
            Heading(g,"Click through widget",255,487,325);
            Caption(g,Config.Display==2?"Use the tray to turn this off.":"Select Both to keep the tray available for controls.",255,514,505);
        }

        void AppearancePage(Graphics g)
        {
            if(draft==null)return;
            Panel(g,175,320);
            Heading(g,"Preview",255,191,119);
            Caption(g,draft.Numbers?"Sample values":"Graph",255,212,159);
            if(draft.Numbers)
            {
                using(var renderer=new TrayDigits(40,draft))
                using(var icon=new Bitmap(40,40))
                using(var gc=Graphics.FromImage(icon))
                {
                    long[] values={Math.Min(45,draft.Low),Math.Min(draft.Medium,Math.Max(150,draft.Low+1)),Math.Max(350,draft.Medium+1),1000,-1};
                    for(int i=0;i<5;i++)
                    {
                        int x=488+i*75;
                        Box(g,x-10,185,60,58,10,Bg);
                        renderer.Draw(gc,values[i],-1);
                        var save=g.Save();L.Unflip(g,x,40);g.DrawImage(icon,x,194,40,40);g.Restore(save);
                    }
                }
            }
            else
            {
                Box(g,488,192,338,44,8,Color.FromArgb(draft.Opacity*255/100,draft.Back));
                for(int i=0;i<32;i++)
                {
                    int n=(int)(250+230*Math.Cos(i*.6)),h=1+Math.Min(n,draft.GraphLimit)*34/draft.GraphLimit;
                    Box(g,498+10*i,231-h,6,h,2,draft.Bands[draft.Band(n)]);
                }
            }
            Line(g,Border,255,252,833,252);
            if(appearanceTab==0)
            {
                Heading(g,"Tray indicator",255,269,270);
                if(!draft.Numbers)Heading(g,"Graph ceiling",255,319,165);
                if(draft.Style==3 && draft.Numbers){Heading(g,"Dot size",255,377,137);Heading(g,"Outline",671,377,112);}
                else if(draft.Style==0 && draft.Numbers){Heading(g,"Offline seconds",255,377,218);Heading(g,"Glass finish",562,377,216);}
                else Heading(g,"Show elapsed seconds when offline",255,377,430);
                Line(g,Border,255,414,833,414);
                if(draft.Style!=2 || !draft.Numbers)
                {
                    Heading(g,draft.Style==3&&draft.Numbers?"Background transparency":draft.Style==0&&draft.Glass?"Glass intensity":"Background opacity",255,432,250);
                    TextAt(g,draft.Opacity+"%",780,432,51,24,14,Muted,false,2);
                }
                else Caption(g,"Transparent numbers use a fine outline for contrast.",255,432,566);
            }
            if(appearanceTab==1)
            {
                for(int i=0;i<4;i++)TextAt(g,new[]{"Good","Medium","High","Offline"}[i],301+i*146,273,96,24,14,Ink);
                Line(g,Border,255,312,833,312);
                Heading(g,"Glass, island & graph",255,329,218);
                Heading(g,"Automatic contrast",590,329,195);
                Line(g,Border,255,367,833,367);
                Heading(g,"Numeral weight",255,387,158);
                Caption(g,"Choose a swatch to set the numeral color. Range colors are in Settings.",255,440,584);
            }
            if(appearanceTab==2)
            {
                Heading(g,"Theme",255,277,150);
                Line(g,Border,255,319,833,319);
                Heading(g,"Brand accent",255,336,263);
                TextAt(g,Look.Hex(draft.Accent),638,336,139,25,14,Muted,false,2);
                Line(g,Border,255,378,833,378);
                Heading(g,"Fluid Motion Effects",255,397,356);
                Caption(g,"Follows Windows animation preferences when enabled.",255,423,512);
            }
            TextAt(g,notice,455,524,185,30,13,Muted,false,1);
        }

        void About(Graphics g)
        {
            Panel(g,132,428);
            Mark(g,259,161,67);
            Wordmark(g,345,154,38);
            TextAt(g,Updates.Status,591,159,235,30,13,Accent,true,2);
            TextAt(g,"Version "+Program.VERSION,493,162,143,33,15,Muted,true);
            Caption(g,"Network monitoring, refined.",346,204,476);
            Line(g,Border,259,252,829,252);
            Caption(g,"Created by",259,274,143);
            TextAt(g,"MatinHariva & mekabiz (Mahdi)",403,272,424,26,16,Ink,true);
            TextAt(g,"HARIVA OS",259,310,305,26,14,Ink,true);
            TextAt(g,"Created on 13 December 2026",546,310,282,26,14,Muted,false,2);
            Caption(g,"Official source repository",259,360,200);
            TextAt(g,Program.Repository,464,358,366,24,14,Accent,true,2);
            Line(g,Border,259,468,829,468);
            Caption(g,"Open-source software — MIT License.",259,482,562);
            TextAt(g,"Based on PingoMeter by EFLFE (2017).",259,516,487,23,10,Muted);
        }
    }
}
