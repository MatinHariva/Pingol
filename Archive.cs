// SPDX-License-Identifier: MIT
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;

namespace Pingol
{
    internal static partial class Config
    {
        public static int Retention;
    }

    internal struct Record
    {
        public long Ticks;
        public int Value;
        public byte Code;
        public bool Break;
        static readonly string[] states={"Connected","Timed out","Unreachable","No network","Unknown"};
        public string State=>states[Math.Min((int)Code,4)];
        public Record(DateTime utc,long ms,string state,bool split)
        {
            Ticks=utc.Ticks;Value=(int)ms;
            int k=Array.IndexOf(states,state);Code=(byte)(ms>=0?0:k<1?4:k);Break=split;
        }
    }
    internal sealed class Outage
    {
        public DateTime Start,Last;
        public bool Recovered;
        public string State;
        public int Failed;
        public double Seconds=>(Last-Start).TotalSeconds;
    }
    internal sealed class Summary
    {
        public readonly double[] Trace=new double[160],Variation=new double[160];
        public readonly int[] Density=new int[160],Pairs=new int[160];
        public readonly Queue<Outage> Recent=new Queue<Outage>();
        public long Sent,Replies,Sum,Diff,Links,Unknown,Events;
        public int Low=int.MaxValue,High;
        public double Downtime,Longest;
        public string Availability=>Sent==Unknown?"—":(100d*Replies/(Sent-Unknown)).ToString("0.##")+"%";
        public string Loss=>Sent==0?"—":(100d*(Sent-Replies)/Sent).ToString("0.##")+"%";
        public string Mean=>Replies==0?"—":((double)Sum/Replies).ToString("0.#");
        public string Jitter=>Links==0?"—":((double)Diff/Links).ToString("0.#");
        public static string Duration(double s)=>TimeSpan.FromSeconds(Math.Max(0,s)).ToString(@"d\.hh\:mm\:ss");
        static string Csv(string s)
        {
            string v=s.Replace("\r"," ").Replace("\n"," ");
            if(v.TrimStart().Length>0 && "=+-@".IndexOf(v.TrimStart()[0])>=0)v="'"+v;
            return "\""+v.Replace("\"","\"\"")+"\"";
        }
        public void Analyze(IEnumerable<Record> records,Destination target,DateTime from,DateTime end,TextWriter output,bool events,CancellationToken cancel)
        {
            int last=-1;long previous=0,sent=0,lost=0;
            Outage current=null;
            string names=Csv(target.Name)+","+Csv(target.Address);
            void Finish(bool recovered)
            {
                if(current!=null && current.Failed>=2)
                {
                    current.Recovered=recovered;
                    Events++;Downtime+=current.Seconds;Longest=Math.Max(Longest,current.Seconds);
                    if(Recent.Count>=80)Recent.Dequeue();
                    Recent.Enqueue(current);
                    if(events && output!=null)output.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "{0:O},{1},{2},{3:0.000},{4},{5},{6}",current.Start,names,recovered?current.Last.ToString("O"):"",
                        current.Seconds,current.State,current.Failed,recovered?"Recovered":"Unconfirmed end"));
                }
                current=null;
            }
            foreach(var r in records)
            {
                cancel.ThrowIfCancellationRequested();
                if(r.Ticks<from.Ticks || r.Ticks>end.Ticks)continue;
                if(r.Break || r.Ticks<previous){Finish(false);last=-1;}
                previous=r.Ticks;
                DateTime utc=new DateTime(r.Ticks,DateTimeKind.Utc);
                int bin=(int)Math.Min(159,160d*(r.Ticks-from.Ticks)/Math.Max(1L,end.Ticks-from.Ticks));
                int ms=r.Value;Sent++;sent++;
                int delta=last>=0 && ms>=0?Math.Abs(ms-last):-1;
                if(ms>=0)
                {
                    if(current!=null)current.Last=utc;
                    Finish(true);
                    Low=Math.Min(Low,ms);High=Math.Max(High,ms);Sum+=ms;Replies++;
                    Trace[bin]+=ms;Density[bin]++;
                    if(delta>=0){Diff+=delta;Links++;Variation[bin]+=delta;Pairs[bin]++;}
                }
                else
                {
                    lost++;
                    if(r.Code==4){Unknown++;Finish(false);}
                    else
                    {
                        if(current==null)current=new Outage{Start=utc,State=r.State};
                        current.Failed++;current.Last=utc;
                    }
                }
                if(!events && output!=null)output.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "{0:O},{1},{2},{3},{4},{5:0.###}",utc,names,ms<0?"":ms.ToString(CultureInfo.InvariantCulture),
                    r.State,delta<0?"":delta.ToString(CultureInfo.InvariantCulture),100d*lost/sent));
                last=ms;
            }
            Finish(false);
        }
    }

    // One daily stream per destination. Only opted-in records reach disk.
    // 13 bytes per sample. The high bit starts a new uninterrupted observation.
    internal sealed class Archive : IDisposable
    {
        sealed class Buffer
        {
            public Queue<Record> Memory=new Queue<Record>();
            public List<Record> Batch=new List<Record>();
            public long Last;
        }
        readonly Dictionary<string,Buffer> buffers=new Dictionary<string,Buffer>();
        readonly string root;
        readonly object gate=new object(),disk=new object();
        readonly Timer timer;
        volatile int days;
        int flushing;
        DateTime cleaned;
        public volatile bool Error;
        public Archive(string directory,int retention)
        {
            root=directory;days=retention;
            if(root!=null)
            {
                timer=new Timer(t=>Flush(),null,4000,4000);
                if(days>0)Task.Run((Action)Flush);
            }
        }
        public void Add(Destination node,DateTime at,long ms,string state)
        {
            lock(gate)
            {
                if(!buffers.TryGetValue(node.Id,out Buffer b))buffers[node.Id]=b=new Buffer();
                bool split=b.Last==0 || at.Ticks-b.Last>TimeSpan.FromMilliseconds(Math.Max(12000,Config.Delay*3)).Ticks;
                b.Last=at.Ticks;
                var r=new Record(at,ms,state,split);
                b.Memory.Enqueue(r);
                if(b.Memory.Count>36000)b.Memory.Dequeue();
                if(days>0 && root!=null)
                {
                    if(b.Batch.Count<4096)b.Batch.Add(r);
                    else {Error=true;b.Last=0;}
                }
            }
        }
        public void Break(Destination node){lock(gate)if(buffers.TryGetValue(node.Id,out Buffer b))b.Last=0;}
        public void Retain(int value)
        {
            lock(gate)
            {
                if(days!=value)foreach(var b in buffers.Values){b.Last=0;if(value==0)b.Batch.Clear();}
                days=value;
            }
            Task.Run(()=>{lock(disk){cleaned=DateTime.MinValue;Prune();}});
        }
        void Prune(bool clear=false)
        {
            if(root==null || !Directory.Exists(root))return;
            try
            {
                foreach(string file in Directory.EnumerateFiles(root,"*.pgl"))
                {
                    string name=Path.GetFileNameWithoutExtension(file);
                    if(name.Length!=41 || !Guid.TryParseExact(name.Substring(0,32),"N",out Guid ignore))continue;
                    if(DateTime.TryParseExact(name.Substring(33),"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out DateTime day) &&
                        (clear || days==0 || day<DateTime.UtcNow.Date.AddDays(-days)))File.Delete(file);
                }
                cleaned=DateTime.UtcNow.Date;
            }catch(Exception){Error=true;}
        }
        public Task Clear()
        {
            return Task.Run(()=>{
                lock(disk)
                {
                    lock(gate)buffers.Clear();Error=false;Prune(true);
                }
            });
        }
        void Flush()
        {
            if(Interlocked.Exchange(ref flushing,1)!=0)return;
            try{lock(disk)Write();}finally{Interlocked.Exchange(ref flushing,0);}
        }
        void Write()
        {
            if(root==null || days<=0)return;
            try
            {
                if(cleaned!=DateTime.UtcNow.Date)Prune();
                KeyValuePair<string,Buffer>[] jobs;
                lock(gate)jobs=buffers.ToArray();
                foreach(var job in jobs)
                {
                    Record[] batch;
                    lock(gate){if(job.Value.Batch.Count==0)continue;batch=job.Value.Batch.ToArray();job.Value.Batch.Clear();}
                    Directory.CreateDirectory(root);
                    foreach(var g in batch.GroupBy(r=>new DateTime(r.Ticks).ToString("yyyyMMdd",CultureInfo.InvariantCulture)))
                    using(var f=new FileStream(Path.Combine(root,job.Key+"-"+g.Key+".pgl"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.Read))
                    using(var writer=new BinaryWriter(f))
                    {
                        f.SetLength(f.Length-f.Length%13);f.Seek(0,SeekOrigin.End);
                        foreach(var r in g){writer.Write(r.Ticks);writer.Write(r.Value);writer.Write((byte)(r.Code|(r.Break?128:0)));}
                    }
                }
            }catch(Exception){Error=true;}
        }
        IEnumerable<Record> Read(string id,DateTime from,DateTime end,CancellationToken cancel)
        {
            if(days==0 || root==null)
            {
                Record[] list;
                lock(gate)list=buffers.TryGetValue(id,out Buffer buffer)?buffer.Memory.ToArray():new Record[0];
                foreach(var r in list)yield return r;
                yield break;
            }
            if(!Directory.Exists(root))yield break;
            foreach(string path in Directory.GetFiles(root,id+"-*.pgl").OrderBy(x=>x))
            {
                string day=Path.GetFileNameWithoutExtension(path).Substring(33);
                if(!DateTime.TryParseExact(day,"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out DateTime date) || date>end || date.AddDays(1)<from)continue;
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan))
                using(var reader=new BinaryReader(stream))
                {
                    long records=stream.Length/13;
                    for(long i=0;i<records;i++)
                    {
                        long ticks=reader.ReadInt64();int ms=reader.ReadInt32();byte code=reader.ReadByte();
                        if((i&4095)==0)cancel.ThrowIfCancellationRequested();
                        if(ticks<from.Ticks || ticks>end.Ticks || ms < -1 || ms>60000)continue;
                        yield return new Record{Ticks=ticks,Value=ms,Code=(byte)(code&127),Break=code>127};
                    }
                }
            }
        }
        public Task<Summary> Query(Destination[] sources,DateTime from,DateTime end,string file=null,bool outages=false,CancellationToken cancel=default(CancellationToken))
        {
            return Task.Run(()=>{
                var result=new Summary();
                lock(disk){cancel.ThrowIfCancellationRequested();Write();}
                if(days>0 && from<DateTime.UtcNow.AddDays(-days))from=DateTime.UtcNow.AddDays(-days);
                using(var writer=file==null?null:new StreamWriter(file,false,new UTF8Encoding(true)))
                {
                    if(writer!=null)writer.WriteLine(outages?
                        "start_utc,destination,address,recovery_utc,observed_seconds,status,failed_requests,outcome":
                        "timestamp_utc,destination,address,rtt_ms,status,absolute_rtt_change_ms,cumulative_loss_percent");
                    foreach(var node in sources)result.Analyze(Read(node.Id,from,end,cancel),node,from,end,writer,outages,cancel);
                }
                return result;
            },cancel);
        }
        public void Dispose(){timer?.Dispose();lock(disk)Write();}
    }
}
