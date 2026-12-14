// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace Pingol
{
    // One immutable-by-convention palette for all views. Editors work on copies.
    internal sealed class Look
    {
        public int DotSize=12;
        public bool Ring=true,Glass=true;
        public int Low=90, Medium=230, Style, Font, Opacity=100, GraphLimit=1000;
        public string Theme="Dark";
        public bool Fluid=true, Contrast=true, Numbers=true, Counter=true;
        public Color Accent=TrayDigits.Hex(0x800020), Back=TrayDigits.Hex(0x1C1C20);
        public Color[] Bands=(Color[])TrayDigits.Background.Clone();
        public Color[] Text=(Color[])TrayDigits.Inks.Clone();
        public Look Copy()
        {
            var c=(Look)MemberwiseClone();
            c.Bands=(Color[])Bands.Clone();c.Text=(Color[])Text.Clone();
            return c;
        }
        public static bool Valid(int a,int b)=>a>=0 && a<b && b<1000;
        public int Band(long n)=>n<0?3:n<=Low?0:n<=Medium?1:2;
        public string Range(int n)=>new[]{"0–"+Low,(Low+1)+"–"+Medium,(Medium+1)+"+","Offline"}[n];
        public static string Hex(Color c)=>"#"+(c.ToArgb()&0xffffff).ToString("X6");
        public static bool Parse(string text,out Color c)
        {
            int value;
            text=(text??"").Trim();
            if(text.StartsWith("#"))text=text.Substring(1);
            c=Color.Empty;
            if(text.Length!=6||!int.TryParse(text,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out value))return false;
            c=TrayDigits.Hex(value);return true;
        }
    }

    internal static partial class Config
    {
        public static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Pingol","preferences.txt");
        public static Look UI=new Look();
        public static string Theme {get=>UI.Theme;set=>UI.Theme=value;}
        public static bool UseNumbers=>UI.Numbers;
        public static bool OfflineCounter=>UI.Counter;
        public static int MaxPing=>UI.GraphLimit;
        public static Color BgColor=>UI.Back;
        public static Color GoodColor=>UI.Bands[0];
        public static Color NormalColor=>UI.Bands[1];
        public static Color BadColor=>UI.Bands[2];
        public static IPAddress TheIPAddress
        {
            get=>IPAddress.TryParse(Primary.Address,out IPAddress addr)?addr:null;
            set{Primary.Address=value.ToString();if(Primary.Name=="Google DNS" && Primary.Address!="8.8.8.8")Primary.Name=Primary.Address;}
        }
        public static string GetIPName=>Primary.Address;
        public static int Delay=500;
        public static bool AutoCheck;
        public static long LastCheck;
        public static bool RunOnStartup,Minimized=true;
        public static bool AlarmConnectionLost,AlarmTimeOut,AlarmResumed;
        public const string NONE_SFX="(none)";
        public static string SFXConnectionLost=NONE_SFX,SFXTimeOut=NONE_SFX,SFXResumed=NONE_SFX;

        // Display 0 = tray, 1 = widget, 2 = both. Keep a way back to Settings.
        public static int Display, WidgetX=int.MinValue,WidgetY=int.MinValue,WidgetWidth=200,WidgetOpacity=96;
        public static bool Top=true,Locked,PassThrough,Graph=true,Host=true;

        public static void Reset()
        {
            Delay=500;Minimized=true;Window=20;
            UI=new Look();HoverInfo=true;WidgetJitter=false;FocusEnd=0;
            foreach(var node in Nodes){node.Rule=new Rule();node.Engine=new AlarmEngine();}
            AlarmConnectionLost=AlarmTimeOut=AlarmResumed=false;
            SFXConnectionLost=SFXTimeOut=SFXResumed=NONE_SFX;
            Display=0;WidgetX=WidgetY=int.MinValue;WidgetWidth=200;WidgetOpacity=96;
            Top=Graph=Host=true;Locked=PassThrough=false;
        }

        public static void Load()
        {
            try {RunOnStartup=Program.AutoStart;}catch(System.Security.SecurityException){}
            try {if(File.Exists(FileName))Read(File.ReadAllLines(FileName));}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal static void Read(string[] lines)
        {
            var entries=new Dictionary<string,string>();
            foreach(var line in lines)
            {
                int i=line.IndexOf('=');
                if(i>0)entries[line.Substring(0,i)]=line.Substring(i+1);
            }
            string S(string key,string def="")=>entries.TryGetValue(key,out string s)?s:def;
            int N(string key,int low,int high,int def)=>int.TryParse(S(key),out int n)&&n>=low&&n<=high?n:def;
            bool B(string key,bool def=false)=>bool.TryParse(S(key),out bool flag)?flag:def;
            Color C(string key,Color def)=>Look.Parse(S(key),out Color c)?c:def;
            var u=new Look();
            if(IPAddress.TryParse(S("Target"),out IPAddress ip))TheIPAddress=ip;
            Language=S("Language")=="fa-IR"?"fa-IR":"en-US";Retention=N("Retention",0,90,0);MainId=S("Primary");TrayId=S("Tray");WidgetId=S("Widget");
            ParseNodes(S("Nodes","[]"));Window=N("Window",2,120,20);
            Delay=N("Interval",250,60000,500);
            AutoCheck=B("AutoCheck");long.TryParse(S("LastCheck"),out LastCheck);
            Minimized=B("Minimized",true);
            AlarmConnectionLost=B("Lost");AlarmTimeOut=B("Timeout");AlarmResumed=B("Restored");
            SFXConnectionLost=S("LostWave",NONE_SFX);SFXTimeOut=S("TimeoutWave",NONE_SFX);SFXResumed=S("RestoredWave",NONE_SFX);
            int a=N("Low",0,998,-1),b=N("Medium",1,999,-1);
            if(Look.Valid(a,b)){u.Low=a;u.Medium=b;}
            for(int i=0;i<4;i++){u.Bands[i]=C("Band"+i,u.Bands[i]);u.Text[i]=C("Ink"+i,u.Text[i]);}
            u.Style=N("Style",0,3,0);u.DotSize=N("DotSize",6,15,12);u.Ring=B("Ring",true);u.Glass=B("Glass",true);
            HoverInfo=B("HoverInfo",true);WidgetJitter=B("WidgetJitter");
            if(!long.TryParse(S("Focus"),out FocusEnd))FocusEnd=0;u.Font=N("Font",0,2,0);u.Opacity=N("Opacity",0,100,100);
            u.GraphLimit=N("GraphLimit",1,5000,1000);u.Back=C("Background",u.Back);u.Accent=C("Accent",u.Accent);
            u.Fluid=B("Motion",true);u.Contrast=B("Contrast",true);u.Numbers=B("Numbers",true);u.Counter=B("Counter",true);
            if(S("Theme")=="System" || S("Theme")=="Dark" || S("Theme")=="Light")u.Theme=S("Theme");
            UI=u;
            Display=N("Display",0,2,0);
            WidgetX=N("X",-100000,100000,int.MinValue);WidgetY=N("Y",-100000,100000,int.MinValue);
            WidgetWidth=N("Width",170,360,200);WidgetOpacity=N("WidgetOpacity",35,100,96);
            Top=B("Top",true);Locked=B("Lock");PassThrough=Display==2 && B("Through");Graph=B("Graph",true);Host=B("Host",true);
        }

        internal static string Serialize()
        {
            var sb=new StringBuilder();
            void Put(string name,object value)=>sb.AppendLine(name+"="+value);
            Put("Language",Language);Put("Retention",Retention);Put("Nodes",Json().Serialize(Nodes));Put("Primary",Primary.Id);Put("Tray",TrayId);
            Put("Widget",WidgetId);Put("Window",Window);Put("Target",GetIPName);Put("Interval",Delay);Put("Minimized",Minimized);
            Put("AutoCheck",AutoCheck);Put("LastCheck",LastCheck);
            Put("Lost",AlarmConnectionLost);Put("Timeout",AlarmTimeOut);Put("Restored",AlarmResumed);
            Put("LostWave",SFXConnectionLost);Put("TimeoutWave",SFXTimeOut);Put("RestoredWave",SFXResumed);
            Put("Low",UI.Low);Put("Medium",UI.Medium);Put("Style",UI.Style);Put("DotSize",UI.DotSize);Put("Ring",UI.Ring);Put("Glass",UI.Glass);Put("Focus",FocusEnd);
            Put("HoverInfo",HoverInfo);Put("WidgetJitter",WidgetJitter);Put("Font",UI.Font);Put("Opacity",UI.Opacity);
            Put("GraphLimit",UI.GraphLimit);Put("Background",Look.Hex(UI.Back));Put("Accent",Look.Hex(UI.Accent));
            for(int i=0;i<4;i++){Put("Band"+i,Look.Hex(UI.Bands[i]));Put("Ink"+i,Look.Hex(UI.Text[i]));}
            Put("Motion",UI.Fluid);Put("Contrast",UI.Contrast);Put("Numbers",UI.Numbers);Put("Counter",UI.Counter);Put("Theme",Theme);
            Put("Display",Display);Put("X",WidgetX);Put("Y",WidgetY);Put("Width",WidgetWidth);Put("WidgetOpacity",WidgetOpacity);
            Put("Top",Top);Put("Lock",Locked);Put("Through",PassThrough);Put("Graph",Graph);Put("Host",Host);
            return sb.ToString();
        }
        public static void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            string temp=FileName+".tmp";
            File.WriteAllText(temp,Serialize());
            if(File.Exists(FileName))File.Replace(temp,FileName,null);
            else File.Move(temp,FileName);
        }
    }
}
