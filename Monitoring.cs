// SPDX-License-Identifier: MIT
using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace Pingol
{
    internal sealed class Destination
    {
        public string Id=Guid.NewGuid().ToString("N"), Name="Google DNS", Address="8.8.8.8";
        public bool Enabled=true;
        public Rule Rule=new Rule();
        [ScriptIgnore] public AlarmEngine Engine=new AlarmEngine();
        [ScriptIgnore] public readonly SemaphoreSlim Slot=new SemaphoreSlim(1,1);
        [ScriptIgnore] public History Stats=new History();
        public override string ToString()=>Name;
        public static bool Valid(string host)
        {
            if(string.IsNullOrWhiteSpace(host)||host.Length>253 || host.Contains("/") || host.Contains("\\") || host.Contains("*"))return false;
            IPAddress ip;
            if(IPAddress.TryParse(host,out ip))
                return !ip.Equals(IPAddress.Any) && !ip.Equals(IPAddress.IPv6Any) && !ip.Equals(IPAddress.Broadcast) && !ip.IsIPv6Multicast &&
                    !(ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork && ip.GetAddressBytes()[0]>=224);
            return Uri.CheckHostName(host)==UriHostNameType.Dns && !host.All(c=>char.IsDigit(c)||c=='.');
        }
        public static string Gateway()
        {
            foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())
                if(nic.OperationalStatus==OperationalStatus.Up && nic.NetworkInterfaceType!=NetworkInterfaceType.Loopback)
                    foreach(var g in nic.GetIPProperties().GatewayAddresses)
                        if(Valid(g.Address.ToString()))return g.Address.ToString();
            return "";
        }
    }

    internal static partial class Config
    {
        public static List<Destination> Nodes=new List<Destination>{new Destination()};
        public static string MainId="",TrayId="",WidgetId="";
        public static int Window=20;
        public static Destination Primary=>Nodes.FirstOrDefault(n=>n.Id==MainId)??Nodes[0];
        public static Destination Tray=>Nodes.FirstOrDefault(n=>n.Id==TrayId && n.Enabled)??Primary;
        public static Destination Widget=>Nodes.FirstOrDefault(n=>n.Id==WidgetId && n.Enabled)??Primary;
        public static JavaScriptSerializer Json()=>new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=10};
        static void ParseNodes(string input)
        {
            try
            {
                var nodes=Json().Deserialize<List<Destination>>(input);
                if(nodes==null || nodes.Count<1 || nodes.Count>24 || !nodes.Any(n=>n.Enabled) ||
                    nodes.Any(n=>n==null || n.Rule==null || !n.Rule.Valid() || !Guid.TryParseExact(n.Id,"N",out Guid id) || !Destination.Valid(n.Address) ||
                    string.IsNullOrWhiteSpace(n.Name)||n.Name.Length>36||n.Name.Any(char.IsControl)) ||
                    nodes.Select(n=>n.Id).Distinct().Count()!=nodes.Count)return;
                Nodes=nodes;
                if(!Nodes.Any(n=>n.Id==MainId && n.Enabled))MainId=Nodes.First(n=>n.Enabled).Id;
            }catch(Exception){ /* Retain the single saved address on invalid input. */ }
        }
    }

    internal sealed class Measurement
    {
        internal Destination Node;
        internal long Value,Started,Completed;
        internal DateTime Utc;
        internal IPStatus Status;
        internal string State;
        internal CancellationToken Session;
    }

    // One session coordinator. At most one echo per node and four concurrent sends.
    // The host loop is asynchronous and carries no window, tray or history dependencies.
    internal sealed class MonitorService : IDisposable
    {
        readonly SemaphoreSlim capacity=new SemaphoreSlim(4);
        readonly Dictionary<Destination,Job> active=new Dictionary<Destination,Job>();
        readonly Action<Measurement> post;
        readonly int limit;
        readonly List<Task> finishing=new List<Task>();
        internal MonitorService(Action<Measurement> deliver,int sampleLimit=0){post=deliver;limit=sampleLimit;}
        sealed class Job
        {
            public int Delay;
            public string Address;
            public readonly CancellationTokenSource Stop=new CancellationTokenSource();
            public Task Run;
        }
        public void Reconcile()
        {
            finishing.RemoveAll(t=>t.IsCompleted);
            foreach(var n in active.Keys.ToArray())
            {
                var j=active[n];
                if(n.Enabled && Config.Nodes.Contains(n) && j.Address==n.Address && j.Delay==Config.Delay)continue;
                active.Remove(n);finishing.Add(j.Run);
                j.Stop.Cancel();
                j.Run.ContinueWith(t=>j.Stop.Dispose(),TaskScheduler.Default);
            }
            foreach(var n in Config.Nodes.Where(n=>n.Enabled && !active.ContainsKey(n)))
            {
                var j=new Job{Delay=Config.Delay,Address=n.Address};
                active.Add(n,j);
                j.Run=Task.Run(()=>Loop(n,j));
            }
        }
        async Task Loop(Destination node,Job job)
        {
            var token=job.Stop.Token;
            int sent=0;
            byte[] buffer=new byte[4];
            long next=Stopwatch.GetTimestamp();
            using(var ping=new Ping())
            {
                try
                {
                    while(!token.IsCancellationRequested)
                    {
                        await node.Slot.WaitAsync(token).ConfigureAwait(false);
                        try {await capacity.WaitAsync(token).ConfigureAwait(false);}catch{node.Slot.Release();throw;}
                        var m=new Measurement{Node=node,Value=-1,Status=IPStatus.Unknown,Started=Stopwatch.GetTimestamp()};
                        try
                        {
                            // Use the original synchronous ICMP primitive inside the bounded
                            // background job. Never dispose a Ping with a native send outstanding.
                            token.ThrowIfCancellationRequested();
                            IPAddress ip;
                            PingReply r;
                            if(IPAddress.TryParse(job.Address,out ip))
                                r=ping.Send(ip,5000,buffer);
                            else
                                r=ping.Send(job.Address,5000,buffer);
                            m.Status=r.Status;
                            if(r.Status==IPStatus.Success)m.Value=r.RoundtripTime;
                        }
                        catch(PingException){} catch(System.Net.Sockets.SocketException){} catch(InvalidOperationException){}
                        finally {m.Completed=Stopwatch.GetTimestamp();m.Utc=DateTime.UtcNow;capacity.Release();node.Slot.Release();}
                        if(token.IsCancellationRequested)return;
                        m.State=m.Value>=0?"Connected":m.Status==IPStatus.TimedOut?"Timed out":m.Status==IPStatus.Unknown?"Unknown":"Unreachable";
                        if(m.Value<0)try{if(!NetworkInterface.GetIsNetworkAvailable())m.State="No network";}catch(NetworkInformationException){}
                        m.Session=token;
                        post(m);
                        if(limit>0 && ++sent>=limit)return;
                        next+=job.Delay*Stopwatch.Frequency/1000;
                        long now=Stopwatch.GetTimestamp();
                        if(next<now) next=now;
                        int wait=(int)Math.Ceiling((next-now)*1000d/Stopwatch.Frequency);
                        if(wait>0)await Task.Delay(wait,token).ConfigureAwait(false);
                    }
                }
                catch(OperationCanceledException){}
                catch(ObjectDisposedException){}
            }
        }
        public void Dispose()
        {
            foreach(var j in active.Values){j.Stop.Cancel();finishing.Add(j.Run);}
            // Called after the message loop has ended. Already issued requests
            // may consume the remainder of their 5 s ICMP timeout.
            try{Task.WaitAll(finishing.ToArray(),6500);}catch(AggregateException){}
            foreach(var j in active.Values)
                if(j.Run.IsCompleted)j.Stop.Dispose();
                else j.Run.ContinueWith(t=>j.Stop.Dispose(),TaskScheduler.Default);
            active.Clear();
            if(finishing.All(t=>t.IsCompleted))capacity.Dispose();finishing.Clear();
        }
    }
}
