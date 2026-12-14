// SPDX-License-Identifier: MIT
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Drawing;
using System.Net;
using Pingol;

class PingolTests
{
    static void Check(bool good,string why){if(!good)throw new Exception(why);}
    static DateTime At(int second){return new DateTime(2026,12,13,0,0,0,DateTimeKind.Utc).AddSeconds(second);}
    [STAThread] static int Main()
    {
        try{
            Check(Config.Nodes.Count==1 && Config.Primary.Address=="8.8.8.8","defaults");
            Check(Destination.Valid("::1") && Destination.Valid("localhost") && !Destination.Valid("https://x/"),"addresses");
            var h=new History();Config.Window=5;
            foreach(long n in new long[]{0,10,-1,50,54})h.Add(n,"Sample");
            Check(h.Rolling==7 && h.Pairs==2 && h.Min==0 && h.Replies==4,"consecutive variation");
            Config.Nodes.Clear();
            for(int i=1;i<=5;i++)Config.Nodes.Add(new Destination{Name="Test "+i,Address="127.0.0."+i});
            Config.TrayId=Config.Nodes[1].Id;Config.WidgetId=Config.Nodes[4].Id;
            var saved=Config.Serialize();Config.Reset();Config.Nodes.RemoveAt(1);
            Config.Read(saved.Split('\n').Select(x=>x.TrimEnd('\r')).ToArray());
            Check(Config.Nodes.Count==5 && Config.Tray.Name=="Test 2" && Config.Widget.Name=="Test 5","persisted routing");
            using(var all=new CountdownEvent(5))
            using(var engine=new MonitorService(m=>{
                lock(all)if(m.Value>=0 && m.Node.Stats.Sent==0){m.Node.Stats.Add(m.Value,m.State,m.Utc);all.Signal();}
            })){
                engine.Reconcile();Check(all.Wait(12000),"five loopback replies");
            }
            Console.WriteLine("A PASS  five genuine loopback destinations, zero, loss gap, jitter, preferences, routing");
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"TestRecords"+Guid.NewGuid().ToString("N"));
            DateTime now=DateTime.UtcNow.AddMinutes(-1);
            using(var archive=new Archive(path,7)){
                int i=0;
                foreach(long raw in new long[]{0,6,-1,-1,8,-1,-1})archive.Add(Config.Primary,now.AddSeconds(i++),raw,raw<0?"Timed out":"Connected");
                archive.Break(Config.Primary);
                archive.Add(Config.Primary,now.AddSeconds(12),15,"Connected");
            }
            using(var archive=new Archive(path,7)){
                var report=archive.Query(new[]{Config.Primary},now.AddSeconds(-1),DateTime.UtcNow,Path.Combine(path,"measurements.csv")).Result;
                Check(report.Sent==8 && report.Replies==4 && report.Low==0 && report.Diff==6 && report.Links==1,"history");
                Check(report.Events==2 && report.Downtime==3 && report.Longest==2,"no time across split");
                var outReport=archive.Query(new[]{Config.Primary},now.AddSeconds(-1),DateTime.UtcNow,Path.Combine(path,"outages.csv"),true).Result;
                Check(File.ReadAllLines(Path.Combine(path,"outages.csv")).Length==3 && File.ReadAllText(Path.Combine(path,"measurements.csv")).Contains(",,Timed out,"),"export");
                archive.Clear().Wait();Check(Directory.GetFiles(path,"*.pgl").Length==0,"clear");
            }
            Console.WriteLine("B PASS  binary reopen, interrupted session, availability, 2 outages, 3 seconds, UTF8, blank failed RTT, deletion");
            var engine2=new AlarmEngine();var rule=new Rule{Enabled=true,Duration=2,Cooldown=30,Recovery=true};
            var log=new System.Collections.Generic.List<int>();var samples=new History();
            int clock=0;
            foreach(long v in new long[]{10,300,310,320,235,200,-1,-1,50,-1,-1,30}){
                samples.Add(v,"Test");engine2.Step(rule,samples,At(clock++),log.Add);
                if(clock==8)Check(log.Last()==1,"loss before recovery");
            }
            Check(log.SequenceEqual(new int[]{0,5,1,2}),"duration, hysteresis, cooldown");
            Config.FocusEnd=At(4).Ticks;Check(Config.FocusedAt(At(3))&&!Config.FocusedAt(At(4)),"focus expiration");
            Config.UI.Style=3;
            using(var t=new TrayDigits(16))using(var b=new Bitmap(16,16))using(var g=Graphics.FromImage(b)){
                foreach(int value in new[]{0,90,91,230,231,1000,1001,-1}){t.Draw(g,value,-1);Check(b.GetPixel(8,8).ToArgb()==Config.UI.Bands[Config.UI.Band(value)].ToArgb(),"dot");}
            }
            Console.WriteLine("C PASS  duration, loss before restoration, hysteresis, cooldown, focus expiry, color dot");
            Config.Reset();Check(Config.UI.Theme=="Dark" && Config.UI.Accent.ToArgb()==TrayDigits.Hex(0x800020).ToArgb(),"HARIVA defaults");
            Config.Language="fa-IR";Check(L.T("Settings")=="تنظیمات" && L.T("8.8.8.8")=="8.8.8.8","Persian resources");
            Faces.AllowPrivate=false;
            Console.WriteLine("D PASS  default palette, RTL resources, "+Faces.Get(14,600,true).Name+", "+Faces.Get(14,400,false).Name);
            Check(Faces.Get(14,600,true).Name.Contains("Vazirmatn") && Faces.Get(14,400,false).Name.Contains("Inter"),"local fonts");
            Config.Language="en-US";
            var meta="{\"tag_name\":\"v0.10.0\",\"html_url\":\"https://github.com/MatinHariva/Pingol/releases/tag/v0.10.0\"}";
            Check(!Updates.ReadRelease(meta.Replace("github.com","example.org")) && Updates.ReadRelease(meta) && Updates.Status=="Update available","version and URL");
            Check(!Updates.ReadRelease(meta.Replace("0.10.0","0.10.0-beta.1")),"stable only");Console.WriteLine("E PASS  stable release parsing, origin, semantic version");
            // next
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
