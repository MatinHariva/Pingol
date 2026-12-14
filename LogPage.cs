// SPDX-License-Identifier: MIT
using System;
using System.Linq;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed partial class Setting
    {
        int range,historyTab;
        Summary report;
        DateTime startDate=DateTime.Today.AddDays(-1),endDate=DateTime.Today;
        CancellationTokenSource historyCancel;
        DateTime nextRefresh;
        bool historyBusy;
        string logNote="";
        static readonly string[] ranges={"Last 5 minutes","Last hour","Last 24 hours","Last 7 days","Last 30 days","Custom dates"};
        static readonly int[] retention={0,1,7,30,90};
        void LogControls()
        {
            SelectHost(620,79,235,()=>{report=null;RefreshLog(true);});
            Choice(252,148,212,"Range",ranges,range,i=>{range=i;report=null;Navigate(6);});
            Segments(485,145,349,35,new[]{"Latency","Jitter","Outages"},historyTab,i=>{historyTab=i;Navigate(6);});
            if(range==5)
            {
                for(int i=0;i<2;i++)
                {
                    bool start=i==0;
                    var date=new DateTimePicker{Value=start?startDate:endDate,Format=DateTimePickerFormat.Short,
                        Bounds=new Rectangle(Px(X(309+i*270,182)),Px(188),Px(182),Px(27))};
                    date.ValueChanged+=(s,e)=>{if(start)startDate=date.Value.Date;else endDate=date.Value.Date;RefreshLog(true);};
                    Controls.Add(date);
                }
            }
            Choice(252,456,192,"Retention",new[]{"Session only","24 hours","7 days","30 days","90 days"},Math.Max(0,Array.IndexOf(retention,Config.Retention)),i=>{
                if(retention[i]<Config.Retention && MessageBox.Show(this,L.T("Remove saved records outside this period?"),Program.Title,MessageBoxButtons.OKCancel)!=DialogResult.OK){Navigate(6);return;}
                Config.Retention=retention[i];App.Records.Retain(Config.Retention);App.Save();RefreshLog(true);
            });
            ButtonAt(455,453,105,34,"Clear","normal",async ()=>{
                if(MessageBox.Show(this,L.T("Delete all local measurement history?"),Program.Title,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                historyCancel?.Cancel();await App.Records.Clear();if(!IsDisposed){report=null;RefreshLog(true);}
            });
            ButtonAt(572,453,122,34,"Export CSV","normal",()=>Export(false));
            ButtonAt(705,453,128,34,"Export all","primary",()=>Export(true),null,false,null,Card);
            RefreshLog(true);
        }
        void Dates(out DateTime from,out DateTime end)
        {
            end=range==5?endDate.Date.AddDays(1).AddTicks(-1).ToUniversalTime():DateTime.UtcNow;
            from=range==5?startDate.Date.ToUniversalTime():end.AddMinutes(-new[]{5,60,1440,10080,43200}[range]);
        }
        async void RefreshLog(bool force=false)
        {
            if(page!=6 || IsDisposed || !force && (historyBusy||DateTime.UtcNow<nextRefresh))return;
            historyCancel?.Cancel();
            var token=historyCancel=new CancellationTokenSource();historyBusy=true;
            Dates(out DateTime from,out DateTime end);
            try
            {
                if(from>=end){logNote="Choose a valid date range.";report=null;return;}
                var result=await App.Records.Query(new[]{Selected},from,end,null,false,token.Token);
                if(!IsDisposed && !token.IsCancellationRequested){report=result;logNote="";}
            }
            catch(OperationCanceledException){}
            catch(Exception){logNote="History could not be read.";}
            finally
            {
                if(historyCancel==token)
                {
                    historyBusy=false;nextRefresh=DateTime.UtcNow.AddSeconds(range>1?30:4);
                    if(!IsDisposed)Invalidate();
                }
            }
        }
        async void Export(bool all)
        {
            Dates(out DateTime from,out DateTime end);
            if(from>=end)return;
            using(var dlg=new SaveFileDialog{FileName=historyTab==2?"Pingol-outages.csv":"Pingol.csv",DefaultExt="csv",Filter="CSV (*.csv)|*.csv",OverwritePrompt=true})
            {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                try{
                    await App.Records.Query(all?Config.Nodes.ToArray():new[]{Selected},from,end,dlg.FileName,historyTab==2);
                    if(!IsDisposed)MessageBox.Show(this,L.T("Export complete."),Program.Title);
                }catch(Exception){if(!IsDisposed)MessageBox.Show(this,L.T("Could not export this file."),Program.Title);}
            }
        }
        void LogPage(Graphics g)
        {
            Panel(g,132,294);Panel(g,437,123);
            int shift=range==5?34:0;
            if(shift>0){Caption(g,"From",255,188,51);Caption(g,"To",531,188,43);}
            Caption(g,App.Records.Error?"Local storage unavailable.":Config.Retention==0?
                "Session only keeps the latest 36,000 probes per destination in memory.":"History stays on this computer. Shorter retention removes older files.",255,498,575);
            Caption(g,"Export uses this date range and tab. Availability excludes unknown replies.",255,522,578);
            var r=report;
            if(r==null || r.Sent==0)
            {
                Glyph(g,"clock",524,253,34,Muted);
                TextAt(g,logNote!=""?logNote:historyBusy?"Loading history…":"No measurements in this range",259,293,572,31,15,Muted,false,1);return;
            }
            string[] headings=historyTab==2?new[]{"Outages","Longest","Downtime","Availability"}:
                new[]{"Minimum","Average","Maximum","Jitter","Loss","Availability"};
            string[] values=historyTab==2?new[]{r.Events.ToString(),Summary.Duration(r.Longest),Summary.Duration(r.Downtime),r.Availability}:
                new[]{r.Replies==0?"—":r.Low.ToString(),r.Mean,r.Replies==0?"—":r.High.ToString(),r.Jitter,r.Loss,r.Availability};
            int width=584/headings.Length;
            for(int i=0;i<headings.Length;i++)
            {
                int x=254+i*width;
                TextAt(g,headings[i],x,188+shift,width-4,24,12,Muted);
                TextAt(g,values[i],x,211+shift,width-4,26,values[i].Length>8?14:16,Ink,true);
            }
            Line(g,Border,255,245+shift,833,245+shift);
            if(historyTab==2)
            {
                if(r.Events==0)TextAt(g,"No confirmed outages",260,285,560,71,16,Muted,false,1);
                int y=256+shift;
                foreach(var outage in r.Recent.Reverse().Take(range==5?3:4))
                {
                    Dot(g,outage.Recovered?Signal(0):Signal(2),262,y+12,4);
                    TextAt(g,outage.Start.ToLocalTime().ToString("MM-dd HH:mm:ss"),276,y,132,24,13,Ink);
                    TextAt(g,outage.State,407,y,119,24,12,Muted);
                    TextAt(g,outage.Failed+" ×",528,y,55,24,12,Muted);
                    TextAt(g,Summary.Duration(outage.Seconds),574,y,116,24,13,Ink);
                    TextAt(g,outage.Recovered?"Recovered":"End unknown",691,y,138,24,12,Muted,false,2);y+=32;
                }
                TextAt(g,"Two or more consecutive failures confirm an outage for this host.",255,391,580,22,12,Muted);
                return;
            }
            double[] data=historyTab==1?r.Variation:r.Trace;int[] density=historyTab==1?r.Pairs:r.Density;
            double max=1;
            for(int i=0;i<160;i++)if(density[i]>0)max=Math.Max(max,data[i]/density[i]);
            TextAt(g,historyTab==1?"RTT variation · ms":"Latency · ms",255,252+shift,270,24,13,Muted,true);
            TextAt(g,r.Sent.ToString("N0"),615,252+shift,218,24,12,Muted,false,2);
            for(int i=0;i<4;i++)Line(g,Grid,255,289+shift+(93-shift)*i/3f,832,289+shift+(93-shift)*i/3f);
            for(int i=0;i<160;i++)if(density[i]>0)
            {
                float height=(float)(data[i]/density[i]/max)*(90-shift)+2;
                Box(g,255+3.6f*i,382-height,2.7f,height,1,Accent);
            }
            Caption(g,"Mean per time bin",255,390,283);
            TextAt(g,max.ToString("0.#")+" ms",620,390,212,22,12,Muted,false,2);
        }
    }
}
