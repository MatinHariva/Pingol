// SPDX-License-Identifier: MIT
using System;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed partial class Setting
    {
        int selected;
        const int PerPage=4;
        Destination Selected=>Config.Nodes[Math.Max(0,Math.Min(Config.Nodes.Count-1,selected))];
        void Choice(int x,int y,int width,string name,string[] values,int chosen,Action<int> change)
        {
            var options=new ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=false,BackColor=Raised,ForeColor=Ink,
                Renderer=new ChoiceRenderer(Zoom),Padding=new Padding(Px(4))};
            ActionButton button=null;
            button=ButtonAt(x,y,width,32,values[chosen],"choice",()=>options.Show(button,0,button.Height),null,false,L.T(name)+" · "+L.T(values[chosen]),y<120?Bg:Card);
            button.Disposed+=(s,e)=>options.Dispose();
            for(int i=0;i<values.Length;i++)
            {
                int item=i;
                var entry=new ToolStripMenuItem(L.T(values[i])){AutoSize=false,Size=new Size(Px(width-8),Px(30)),Tag=i==chosen};
                entry.Click+=(s,e)=>{
                    button.Text=values[item];button.AccessibleName=L.T(name)+" · "+L.T(values[item]);
                    foreach(ToolStripItem v in options.Items)v.Tag=v==entry;
                    change(item);
                };
                options.Items.Add(entry);
            }
        }
        sealed class ChoiceRenderer:ToolStripRenderer
        {
            readonly float zoom;
            public ChoiceRenderer(float z){zoom=z;}
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)=>e.Graphics.Clear(Raised);
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using(var p=new Pen(Border))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){}
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                var g=e.Graphics;var item=e.Item;var save=g.Save();Setup(g,zoom);
                float w=item.Width/zoom;L.Mirror(g,w);
                if(item.Selected || (bool)item.Tag)Box(g,1,1,w-2,28,6,item.Selected?Hover:Tint);
                TextAt(g,item.Text,10,0,w-17,30,13,Ink,true);g.Restore(save);
            }
        }
        void SelectHost(int x,int y,int width,Action selectedNew)
        {
            selected=Math.Min(selected,Config.Nodes.Count-1);
            Choice(x,y,width,"Destination",Config.Nodes.Select(n=>n.Name).ToArray(),selected,i=>{selected=i;selectedNew();});
        }
        void ConnectionControls()
        {
            selected=Math.Min(selected,Config.Nodes.Count-1);
            var n=Selected;
            ButtonAt(709,77,148,35,"Add destination","primary",()=>EditHost(null));
            for(int i=0;i<PerPage && i+selected/PerPage*PerPage<Config.Nodes.Count;i++)
            {
                int row=selected/PerPage*PerPage+i;
                ButtonAt(739,177+i*50,94,32,row==selected?"Selected":"Select","seg",()=>{selected=row;Navigate(5);},null,row==selected);
            }
            if(Config.Nodes.Count>PerPage)
            {
                ButtonAt(523,77,82,35,"Previous","normal",()=>{selected=Math.Max(0,selected-PerPage);Navigate(5);},null,false,null,Bg);
                ButtonAt(610,77,82,35,"Next","normal",()=>{selected=Math.Min(Config.Nodes.Count-1,selected+PerPage);Navigate(5);},null,false,null,Bg);
            }
            void Commit(){App.SettingsChanged();Navigate(5);}
            ButtonAt(252,389,126,33,"Primary","seg",()=>{if(n.Enabled){Config.MainId=n.Id;Commit();}},null,n==Config.Primary).Enabled=n.Enabled;
            ButtonAt(387,389,117,33,"Tray","seg",()=>{if(n.Enabled){Config.TrayId=n==Config.Tray?"":n.Id;Commit();}},null,n==Config.Tray).Enabled=n.Enabled;
            ButtonAt(513,389,124,33,"Widget","seg",()=>{if(n.Enabled){Config.WidgetId=n==Config.Widget?"":n.Id;Commit();}},null,n==Config.Widget).Enabled=n.Enabled;
            ButtonAt(650,389,182,33,n.Enabled?"Pause monitoring":"Resume monitoring","normal",()=>{
                if(n.Enabled && n==Config.Primary)
                {
                    if(!Config.Nodes.Any(x=>x!=n && x.Enabled)){MessageBox.Show(this,L.T("Keep one destination active."),Program.Title);return;}
                    Config.MainId=Config.Nodes.First(x=>x!=n&&x.Enabled).Id;
                }
                n.Enabled=!n.Enabled;App.Records.Break(n);n.Engine=new AlarmEngine();n.Stats=new History();Commit();
            });
            void MoveBy(int delta)
            {
                int to=selected+delta;
                if(to<0||to>=Config.Nodes.Count)return;
                Config.MainId=Config.Primary.Id;Config.Nodes.RemoveAt(selected);Config.Nodes.Insert(to,n);selected=to;Commit();
            }
            ButtonAt(253,505,92,34,"Edit","normal",()=>EditHost(n));
            ButtonAt(352,505,106,34,"Move up","normal",()=>MoveBy(-1)).Enabled=selected>0;
            ButtonAt(465,505,112,34,"Move down","normal",()=>MoveBy(1)).Enabled=selected<Config.Nodes.Count-1;
            ButtonAt(584,505,128,34,"View history","normal",()=>Navigate(6));
            ButtonAt(719,505,114,34,"Remove","normal",()=>{
                if(n==Config.Primary){MessageBox.Show(this,L.T("Choose another primary first."),Program.Title);return;}
                if(MessageBox.Show(this,L.T("Remove this destination?"),Program.Title,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                App.Records.Break(n);Config.Nodes.Remove(n);selected=0;Commit();
            });
        }
        void EditHost(Destination host)
        {
            if(host==null && Config.Nodes.Count>=24){MessageBox.Show(this,L.T("Limit of 24 destinations."));return;}
            using(var dlg=new HostEditor(host))
            {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                var n=host??new Destination();
                if(host==null){Config.Nodes.Add(n);selected=Config.Nodes.Count-1;}
                if(n.Address!=dlg.Address.Text.Trim())
                {
                    var primary=n==Config.Primary;string old=n.Id;
                    App.Records.Break(n);n.Id=Guid.NewGuid().ToString("N");n.Stats=new History();n.Engine=new AlarmEngine();
                    if(primary)Config.MainId=n.Id;
                    if(Config.TrayId==old)Config.TrayId=n.Id;
                    if(Config.WidgetId==old)Config.WidgetId=n.Id;
                }
                n.Name=dlg.LabelBox.Text.Trim();n.Address=dlg.Address.Text.Trim();
                App.SettingsChanged();Navigate(5);
            }
        }
        void Connections(Graphics g)
        {
            Panel(g,132,236);Panel(g,379,181);
            string[] headings={"Destination","Latency","Jitter","Loss"};
            int[] columns={255,458,554,650};
            for(int i=0;i<4;i++)Caption(g,headings[i],columns[i],141,i==0?180:84);
            for(int i=0;i<PerPage && i+selected/PerPage*PerPage<Config.Nodes.Count;i++)
            {
                var node=Config.Nodes[i+selected/PerPage*PerPage];var data=node.Stats;var last=data.Last();
                int y=168+50*i;
                Line(g,Border,255,y,833,y);Dot(g,node.Enabled?Signal(TrayDigits.Band(last.Value)):Muted,259,y+23,4);
                TextAt(g,node.Name,273,y+2,170,23,14,Ink,true);
                TextAt(g,node.Address,273,y+23,170,20,12,Muted);
                string[] info={node.Enabled?(last.Value<0?last.State:last.Value+" ms"):"Paused",data.Variation,data.Loss};
                for(int j=0;j<3;j++)TextAt(g,info[j],columns[j+1],y+9,j==2?76:94,29,13,Ink,j==0);
            }
            var h=Selected.Stats;
            string[] keys={"Minimum","Average","Maximum","Received","Sent"};
            string[] values={h.Low,h.Mean,h.High,h.Replies.ToString(),h.Sent.ToString()};
            for(int i=0;i<5;i++)
            {
                int x=255+119*i;
                Caption(g,keys[i],x,433,112);
                TextAt(g,values[i]+(i<3&&h.Replies>0?" ms":""),x,454,111,30,16,Ink,true);
            }
        }

        void FocusControls(int y)
        {
            string[] options={"Off","30 min","1 hour","2 hours","Until turned off"};
            int i=Config.FocusEnd==long.MaxValue||Config.FocusEnd==DateTime.MaxValue.Ticks?4:Config.Focused?
                Config.FocusEnd>DateTime.UtcNow.AddMinutes(60).Ticks?3:Config.FocusEnd>DateTime.UtcNow.AddMinutes(30).Ticks?2:1:0;
            Choice(583,y,248,"Focus mode",options,i,k=>App.SetFocus(new[]{0,30,60,120,-1}[k]));
        }
        void GeneralControls()
        {
            Segments(523,191,311,34,new[]{"English","فارسی"},L.Fa?1:0,i=>{Config.Language=i==0?"en-US":"fa-IR";App.Save();App.RefreshTheme();});
            FocusControls(254);
            int[] windows={5,10,20,40,60,120};
            Segments(460,313,374,34,Array.ConvertAll(windows,w=>w.ToString()),Array.IndexOf(windows,Config.Window),i=>{Config.Window=windows[i];App.Save();Navigate(2);});
            Toggle(393,"Smart tooltip",Config.HoverInfo,v=>Config.HoverInfo=v);
            Toggle(453,"Widget jitter",Config.WidgetJitter,v=>{Config.WidgetJitter=v;App.UpdateDisplay();});
            Toggle(515,"Weekly release check",Config.AutoCheck,v=>Config.AutoCheck=v);
        }
        void General(Graphics g)
        {
            Panel(g,175,385);
            string[] names={"Language","Focus mode","Jitter window","Smart tooltip","Widget jitter","Weekly release check"};
            string[] hints={"","Quiet alerts in Pingol","Number of recent probes","Show details above the tray on hover.","Include rolling jitter on the widget.","Contacts GitHub for public release information."};
            for(int i=0;i<6;i++)
            {
                int y=181+61*i;
                Heading(g,names[i],255,y+(i==0?14:4),300);
                Caption(g,hints[i],255,y+26,i==2?202:460);
                if(i<5)Line(g,Border,255,y+58,831,y+58);
            }
        }
    }

    internal sealed class HostEditor : Form
    {
        public TextBox LabelBox,Address;
        public HostEditor(Destination n)
        {
            Text=L.T(n==null?"Add destination":"Edit destination");StartPosition=FormStartPosition.CenterParent;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            BackColor=Card;ForeColor=Ink;ClientSize=new Size(424,274);
            RightToLeft=L.Fa?RightToLeft.Yes:RightToLeft.No;RightToLeftLayout=L.Fa;
            Font=new Font("Segoe UI",10);
            var templates=new ComboBox{Bounds=new Rectangle(22,20,380,30),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Raised,ForeColor=Ink,FlatStyle=FlatStyle.Flat};
            templates.Items.AddRange(new[]{L.T("Custom"),"Google DNS","Cloudflare DNS","Quad9 DNS",L.T("Local gateway")});templates.SelectedIndex=0;
            Controls.Add(templates);
            TextBox FieldAt(string label,int y,string text,int len)
            {
                Controls.Add(new Label{Text=L.T(label),Bounds=new Rectangle(23,y,374,22),ForeColor=Muted});
                var b=new TextBox{Text=text,MaxLength=len,Bounds=new Rectangle(22,y+24,380,32),BackColor=Raised,ForeColor=Ink,AccessibleName=L.T(label)};
                Controls.Add(b);return b;
            }
            LabelBox=FieldAt("Display name",62,n?.Name,36);Address=FieldAt("IP address or hostname",131,n?.Address,253);Address.RightToLeft=RightToLeft.No;
            templates.SelectedIndexChanged+=(s,e)=>{
                int i=templates.SelectedIndex;
                LabelBox.Text=i==0?"":templates.Text;
                Address.Text=i==4?Destination.Gateway():new[]{"","8.8.8.8","1.1.1.1","9.9.9.9"}[i];
            };
            var ok=new Button{Bounds=new Rectangle(282,212,120,38),Text=L.T("Save"),FlatStyle=FlatStyle.Flat,BackColor=Brand,ForeColor=PrimaryText};
            var cancel=new Button{Bounds=new Rectangle(152,212,120,38),Text=L.T("Cancel"),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
            ok.FlatAppearance.BorderColor=cancel.FlatAppearance.BorderColor=Border;
            ok.Click+=(s,e)=>{
                if(!Destination.Valid(Address.Text.Trim()) || string.IsNullOrWhiteSpace(LabelBox.Text) || LabelBox.Text.Any(char.IsControl) ||
                    Config.Nodes.Any(x=>x!=n && string.Equals(x.Address,Address.Text.Trim(),StringComparison.OrdinalIgnoreCase)))
                {MessageBox.Show(this,L.T("Enter a name and a unique, valid address."),Program.Title);return;}
                DialogResult=DialogResult.OK;
            };
            Controls.Add(ok);Controls.Add(cancel);AcceptButton=ok;CancelButton=cancel;
        }
    }
}
