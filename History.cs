// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Diagnostics;

namespace Pingol
{
    // Mutated on the UI thread only. History is bounded even during a long session.
    internal sealed class History
    {
        public struct Sample
        {
            public long Time, Value;
            public DateTime At;
            public string State;
        }
        public readonly Stopwatch Clock = Stopwatch.StartNew();
        private readonly Sample[] ring = new Sample[1201];
        public long Sent, Replies, Min, Max, Sum, JitterSum, Pairs;
        public long[] Bands = new long[4];
        public int Count => (int)Math.Min(Sent,ring.Length);
        public Sample Last(int back=0) => Sent<=back ? new Sample { Value=-1, State="Waiting" } :
            ring[(int)((Sent-1-back)%ring.Length)];
        public string Loss => Sent==0 ? "—" : (100d*(Sent-Replies)/Sent).ToString("0.#")+"%";
        public string Mean => Replies==0 ? "—" : ((double)Sum/Replies).ToString("0.#");
        public string Low => Replies==0 ? "—" : Min.ToString();
        public string High => Replies==0 ? "—" : Max.ToString();
        public double Rolling
        {
            get
            {
                double sum=0;int pairs=0;
                for(int i=1;i<Math.Min(Count,Config.Window);i++)
                {
                    long a=Last(i).Value,b=Last(i-1).Value;
                    if(a<0 || b<0)continue;
                    sum+=Math.Abs(a-b);pairs++;
                }
                return pairs==0?double.NaN:sum/pairs;
            }
        }
        public string Variation=>double.IsNaN(Rolling)?"—":Rolling.ToString("0.#")+" ms";
        public long OfflineSince = -1;
        public long Seconds => OfflineSince<0 ? 0 : (Clock.ElapsedMilliseconds-OfflineSince)/1000;

        readonly long[] counts=new long[1002];
        public void Reclassify()
        {
            Array.Clear(Bands,0,4);
            for(int i=0;i<counts.Length;i++) Bands[TrayDigits.Band(i)] += counts[i];
            Bands[3]=Sent-Replies;
        }
        public void Add(long ms, string state, DateTime? utc=null)
        {
            var last = Last();
            long time = Clock.ElapsedMilliseconds;
            if(ms>=0)
            {
                if(last.Value>=0){ JitterSum+=Math.Abs(last.Value-ms); Pairs++; }
                if(Replies==0 || ms<Min) Min=ms;
                Max=Math.Max(Max,ms);
                counts[Math.Min(1001,ms)]++; Replies++; Sum+=ms; OfflineSince=-1;
            }
            else if(OfflineSince<0) OfflineSince=time;
            Bands[TrayDigits.Band(ms)]++;
            ring[(int)(Sent%ring.Length)]=new Sample { Time=time, Value=ms, At=(utc??DateTime.UtcNow).ToLocalTime(), State=state };
            Sent++;
        }
    }
}
