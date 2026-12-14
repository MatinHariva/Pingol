// SPDX-License-Identifier: MIT
// Build independently as PingolTests.exe next to a copy of the tested Pingol.exe.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Collections.Generic;
using Pingol;

class GlassTests
{
    static void Check(bool ok,string why) { if(!ok) throw new Exception(why); }
    static int Pixels(Bitmap b,Color ink)
    {
        int n=0;
        for(int x=0;x<b.Width;x++)for(int y=0;y<b.Height;y++)
            if(b.GetPixel(x,y).ToArgb()==ink.ToArgb())n++;
        return n;
    }
    [STAThread] static int Main(string[] args)
    {
        try {
            var u=Config.UI;
            Check(u.Glass && u.Numbers && u.Style==0,"default");
            Check(new[]{0,90,91,230,231,999,1000,1001,-1}.Select(i=>u.Band(i)).SequenceEqual(new[]{0,0,1,1,2,2,2,2,3}),"bands");
            Check(TrayDigits.Label(1001)=="1000+"&& TrayDigits.Label(-2)=="OFF","overflow");
            var distinct=new HashSet<string>();
            using(var t=new TrayDigits(16))
            using(var b=new Bitmap(16,16,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b))
            {
                for(int v=0;v<=1000;v++) {
                    Check(TrayDigits.Label(v)==v.ToString(),"label");
                    t.Draw(g,v,-1);
                    var pix=new byte[16*16*4];
                    var bits=b.LockBits(new Rectangle(0,0,16,16),ImageLockMode.ReadOnly,b.PixelFormat);
                    try {System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,pix,0,pix.Length);}
                    finally {b.UnlockBits(bits);}
                    Check(distinct.Add(Convert.ToBase64String(pix)),"duplicate at "+v);
                }
            }
            int[] inks={0x43FF51,0xFFAB32,0xFF535A,0xCDD1D7};
            var references=new List<int>();
            for(int i=0;i<4;i++){
                var opt=u.Copy();
                int value=48;
                if(i==1)opt.Low=40;
                if(i==2){opt.Low=30;opt.Medium=40;}
                if(i==3)value=-1;
                using(var t=new TrayDigits(32,opt))
                using(var b=new Bitmap(32,32,PixelFormat.Format32bppPArgb))
                using(var g=Graphics.FromImage(b)){
                    var surface=(Bitmap)typeof(TrayDigits).GetField("glass",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(t);
                    var bg=Enumerable.Range(0,1024).Select(k=>surface.GetPixel(k%32,k/32).ToArgb()).ToList();
                    if(i==0)references=bg;else Check(bg.SequenceEqual(references),"status tint");
                    Check(surface.GetPixel(0,0).A<20 && surface.GetPixel(16,16).A>0 && surface.GetPixel(16,16).A<255,"translucency");
                    t.Draw(g,value,-1);
                    Check(Pixels(b,TrayDigits.Hex(inks[i]))>2,"colored numerals");
                }
            }
            u.Text[0]=TrayDigits.Hex(0x55ED77);u.Low=50;u.Medium=500;
            Check(TrayDigits.GlassInk(u,0)==u.Text[0]&&u.Band(50)==0&&u.Band(51)==1&&u.Band(500)==1&&u.Band(501)==2,"custom colors");
            u.Glass=false;
            var saved=Config.Serialize();Config.Reset();
            Config.Read(saved.Split('\n').Select(x=>x.TrimEnd('\r')).ToArray());
            Check(!Config.UI.Glass && Config.UI.Low==50&&Config.UI.Medium==500&&Config.UI.Text[0].ToArgb()==u.Text[0].ToArgb(),"saved appearance");
            Config.Reset();Check(Config.UI.Glass&&Config.UI.Low==90&&Config.UI.Medium==230,"reset");
            Console.WriteLine("PASS  1001 distinct numeric frames, exact labels, glass pixels identical across bands, alpha, ink, custom colors, saved appearance and reset");
            if(args.Contains("--integration")){
                bool created;
                using(var mutex=new Mutex(false,@"Local\Pingol-01-Instance",out created))
                using(var child=Process.Start(new ProcessStartInfo(typeof(TrayDigits).Assembly.Location,"--startup"){UseShellExecute=false})){
                    Check(child.WaitForExit(6000)&&child.ExitCode==0,"second instance");
                    Console.WriteLine("PASS  secondary start exited with code 0, "+(created?"test mutex holder":"pre-existing live mutex"));
                }
                var local=new Destination{Address="127.0.0.1"};
                var invalid=new Destination{Address="no-such-pingol-host.invalid"};
                Config.Nodes.Clear();Config.Nodes.Add(local);Config.Nodes.Add(invalid);
                int good=0,bad=0;
                using(var ready=new ManualResetEventSlim())
                using(var service=new MonitorService(m=>{
                    if(m.Node==local && m.Value>=0)Interlocked.Increment(ref good);
                    if(m.Node==invalid && m.Value<0)Interlocked.Increment(ref bad);
                    if(good>=3 && bad>=1)ready.Set();
                },5)){
                    service.Reconcile();Check(ready.Wait(18000),"host independence");
                }
                Console.WriteLine("PASS  independent hosts, "+good+" loopback replies while reserved .invalid hostname failed "+bad+" time(s)");
            }
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
