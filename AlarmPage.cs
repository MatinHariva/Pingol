// SPDX-License-Identifier: MIT
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed partial class Setting
    {
        int alarmTab;
        Rule editRule;
        string editId;
        TextBox[] alarmFields;
        static readonly string[] alarmLabels={"Latency above · ms","Duration · s","Consecutive failures","Cooldown · s","Jitter above · ms","Loss above · %"};
        void AlarmControls()
        {
            SelectHost(620,79,235,()=>{editRule=null;Navigate(7);});
            if(editRule==null || editId!=Selected.Id)
            {
                editId=Selected.Id;
                editRule=Config.Json().Deserialize<Rule>(Config.Json().Serialize(Selected.Rule));
            }
            var r=editRule;
            Segments(231,126,628,36,new[]{"Events","Thresholds","Notification log"},alarmTab,i=>{alarmTab=i;notice="";Navigate(7);},true);
            FocusControls(519);
            if(alarmTab==2)return;
            Toggle(205,"Smart alerts",r.Enabled,v=>r.Enabled=v,false);
            if(alarmTab==0)
            {
                bool[] values={r.High,r.Loss,r.Return,r.Packet,r.Jitter,r.Recovery};
                for(int i=0;i<6;i++)
                {
                    int item=i;
                    Toggle(258+45*(i/2),AlarmEngine.Names[i],values[i],v=>{
                        switch(item){case 0:r.High=v;break;case 1:r.Loss=v;break;case 2:r.Return=v;break;case 3:r.Packet=v;break;case 4:r.Jitter=v;break;case 5:r.Recovery=v;break;}
                    },false,i%2==0?480:788);
                }
                Toggle(399,"Windows banners",r.Banner,v=>r.Banner=v,false,480);
                Toggle(399,"Sound",r.Audio,v=>r.Audio=v,false);
                var sound=ButtonAt(252,444,180,34,string.IsNullOrEmpty(r.Wave)?"Choose WAV":System.IO.Path.GetFileName(r.Wave),"normal",()=>{
                    using(var picker=new OpenFileDialog{Title=L.T("Choose a WAV sound"),Filter="PCM WAV|*.wav"})
                    {
                        if(picker.ShowDialog(this)!=DialogResult.OK)return;
                        if(!Config.ValidWave(picker.FileName)){MessageBox.Show(this,L.T("Choose a local PCM WAV under 8 MB."),Program.Title);return;}
                        r.Wave=picker.FileName;Navigate(7);
                    }
                },"speaker");
                sound.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right){r.Wave="";Navigate(7);}};
                help.SetToolTip(sound,L.T("Right-click for the default sound."));
            }
            else
            {
                int[] values={r.Latency,r.Duration,r.Failures,r.Cooldown,r.Variation,r.Percent};
                alarmFields=new TextBox[6];
                for(int i=0;i<6;i++)
                {
                    alarmFields[i]=Field(454+298*(i%2),251+53*(i/2),64,alarmLabels[i],values[i].ToString(),5);
                    alarmFields[i].TextChanged+=(s,e)=>ReadAlarm();
                }
            }
            ButtonAt(642,444,89,34,"Cancel","normal",()=>{editRule=null;notice="";Navigate(7);});
            ButtonAt(740,444,94,34,"Apply","primary",()=>{
                if(!r.Valid()){notice="Check limits.";Invalidate();return;}
                Selected.Rule=r;Selected.Engine=new AlarmEngine();editRule=null;notice="Saved";App.Save();Navigate(7);
            },null,false,null,Card);
        }
        void ReadAlarm()
        {
            int[] n=alarmFields.Select(b=>int.TryParse(b.Text,out int k)?k:-1).ToArray();
            var r=editRule;r.Latency=n[0];r.Duration=n[1];r.Failures=n[2];r.Cooldown=n[3];r.Variation=n[4];r.Percent=n[5];
            notice=r.Valid()?"":"Check limits.";Invalidate();
        }
        void AlarmPage(Graphics g)
        {
            Panel(g,175,319);Panel(g,505,55);
            Heading(g,"Focus mode",255,521,286);
            if(alarmTab==2)
            {
                Heading(g,"Recent alerts",255,191,361);
                int y=231;
                if(App.Alerts.Count==0)Caption(g,"No alerts in this session.",255,273,514);
                foreach(var line in App.Alerts.Reverse().Take(8))
                {TextAt(g,line,256,y,563,26,13,Ink);y+=31;}
                return;
            }
            Heading(g,"Smart alerts",255,193,201);
            TextAt(g,"Overrides basic alerts for this host",431,193,339,24,12,Muted,false,2);
            Line(g,Border,255,231,831,231);
            if(alarmTab==0)
            {
                for(int i=0;i<6;i++)TextAt(g,AlarmEngine.Names[i],255+301*(i%2),245+45*(i/2),212,26,14,Ink);
                Line(g,Border,255,373,831,373);
                TextAt(g,"Windows banners",255,386,212,26,14,Ink);TextAt(g,"Sound",556,386,212,26,14,Ink);
            }
            else
            {
                for(int i=0;i<6;i++)
                {
                    int x=255+298*(i%2),y=242+53*(i/2);
                    TextAt(g,alarmLabels[i],x,y+4,186,25,13,Ink);
                    Box(g,x+188,y,85,34,7,Raised,Border);
                }
                Caption(g,"Duration applies to latency, loss and jitter. Failures count missed replies.",255,401,580);
            }
            TextAt(g,notice,444,445,185,31,13,Muted,false,1);
        }
    }
}
