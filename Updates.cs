// SPDX-License-Identifier: MIT
using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Net;
using System.Diagnostics;
using System.Text.RegularExpressions;
using static Pingol.Hariva;

namespace Pingol
{
    internal static class Updates
    {
        internal const string Api="https://api.github.com/repos/MatinHariva/Pingol/releases/latest";
        internal const string Installed="0.1.0";
        internal sealed class Release
        {
            public string tag_name {get;set;}
            public string html_url {get;set;}
            public string body {get;set;}
            public bool draft {get;set;}
            public bool prerelease {get;set;}
        }
        public static string Status="",Latest="",Notes="",Link="";
        static Task pending;
        static DateTime retry;
        internal static bool ReadRelease(string json)
        {
            var r=Config.Json().Deserialize<Release>(json);
            if(r==null || r.draft || r.prerelease || !Regex.IsMatch(r.tag_name??"",@"^v?(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(\+[0-9A-Za-z.-]+)?$"))return false;
            string expected=Program.Repository+"/releases/tag/"+r.tag_name;
            if(!string.Equals(expected,r.html_url,StringComparison.Ordinal))return false;
            if(!Version.TryParse(r.tag_name.TrimStart('v').Split('+')[0],out Version version))return false;
            Link=expected;Latest=r.tag_name;Notes=r.body??"";
            Status=version>new Version(Installed)?"Update available":"Up to date";
            return true;
        }
        internal static async Task Check()
        {
            if(pending!=null && !pending.IsCompleted){await pending;return;}
            if(DateTime.UtcNow<retry)return;
            retry=DateTime.UtcNow.AddSeconds(60);
            pending=Request();await pending;
        }
        static async Task Request()
        {
            Latest=Notes=Link="";Status="Checking…";
            try
            {
                var request=(HttpWebRequest)WebRequest.Create(Api);
                request.UserAgent="Pingol/0.1.0";request.AllowAutoRedirect=false;
                request.Accept="application/vnd.github+json";
                using(var limit=new System.Threading.CancellationTokenSource(10000))
                using(limit.Token.Register(request.Abort))
                using(var resp=(HttpWebResponse)await request.GetResponseAsync())
                using(var reader=new StreamReader(resp.GetResponseStream(),Encoding.UTF8))
                {
                    if(resp.StatusCode!=HttpStatusCode.OK)throw new IOException();
                    var sb=new StringBuilder();var chunk=new char[4096];
                    int count;
                    while((count=await reader.ReadAsync(chunk,0,chunk.Length))>0)
                    {
                        sb.Append(chunk,0,count);if(sb.Length>65536)throw new IOException();
                    }
                    if(!ReadRelease(sb.ToString()))Status="Unrecognized release";
                }
            }
            catch(WebException ex)
            {
                using(var resp=ex.Response as HttpWebResponse)
                {
                    int code=resp==null?0:(int)resp.StatusCode;
                    Status=code==404?"No public release available":code==403||code==429?"Rate limited. Try later.":"Unable to reach GitHub";
                    if(code==403 || code==429)retry=DateTime.UtcNow.AddHours(1);
                }
            }
            catch(Exception){Status="Unable to reach GitHub";}
        }
        internal static async void Show(Form parent)
        {
            var work=Check();parent.Invalidate();await work;
            if(parent.IsDisposed)return;parent.Invalidate();
            using(var form=new Form{Text=L.T("Check for Updates"),ClientSize=new Size(504,344),BackColor=Card,ForeColor=Ink,
                StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,
                RightToLeft=L.Fa?RightToLeft.Yes:RightToLeft.No,RightToLeftLayout=L.Fa,Font=new Font("Segoe UI",10)})
            {
                form.Controls.Add(new Label{Text=L.T(Status),Bounds=new Rectangle(20,18,462,30),ForeColor=Accent});
                form.Controls.Add(new Label{Text=L.T("Installed")+"   "+Installed+"      "+L.T("Latest")+"   "+(Latest==""?"—":Latest),Bounds=new Rectangle(20,56,463,30)});
                form.Controls.Add(new TextBox{ReadOnly=true,Multiline=true,BackColor=Raised,ForeColor=Ink,Text=Notes==""?L.T("No release notes available."):Notes,
                    Bounds=new Rectangle(20,92,460,164),ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,RightToLeft=RightToLeft.No});
                var button=new Button{Bounds=new Rectangle(279,276,201,42),Text=L.T("Open official release"),Enabled=Link!="",FlatStyle=FlatStyle.Flat,BackColor=Brand,ForeColor=PrimaryText};
                button.Click+=(s,e)=>{if(Link!="")Process.Start(Link);};
                form.Controls.Add(button);form.ShowDialog(parent);
            }
        }
    }
}
