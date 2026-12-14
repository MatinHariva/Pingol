// SPDX-License-Identifier: MIT
using System;
using System.Drawing;
using System.Windows.Forms;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed partial class Setting
    {
        void Swatch(int x,int y,string caption,Color current,Action<Color> apply)
        {
            ActionButton b=null;
            b=ButtonAt(x,y,38,32,"","swatch",()=>{
                using(var picker=new ColorEditor(current,caption))
                    if(picker.ShowDialog(this)==DialogResult.OK)
                    {
                        b.BackColor=picker.Result;
                        help.SetToolTip(b,L.T(caption)+"  "+Look.Hex(picker.Result));
                        apply(picker.Result);Invalidate();
                    }
            },null,false,caption,current);
            help.SetToolTip(b,caption+"  "+Look.Hex(current));
        }
        int preset;
        static readonly int[,] limits={{90,230},{35,80},{100,300}};
        void ThresholdControls()
        {
            var u=Config.UI;
            if(bands==null)
            {
                bands=(Color[])u.Bands.Clone();preset=3;
                for(int i=0;i<3;i++)
                    if(limits[i,0]==u.Low && limits[i,1]==u.Medium && DefaultBands())preset=i;
            }
            Segments(252,207,584,34,new[]{"Default Traffic Light","Gaming","General Internet","Custom"},preset,i=>{
                if(i==3)
                {
                    preset=3;
                    first.Focus();first.SelectAll();
                    foreach(Control control in Controls)
                        if(control is ActionButton b && b.Kind=="seg" && b.Top==Px(207))
                        {b.Active=b.Text=="Custom";b.Invalidate();}
                    return;
                }
                preset=i;bands=(Color[])TrayDigits.Background.Clone();notice="";Navigate(2);
            });
            first=Field(541,308,70,"End of first range",(preset==3?u.Low:limits[preset,0]).ToString(),3);
            second=Field(541,362,70,"End of second range",(preset==3?u.Medium:limits[preset,1]).ToString(),3);
            first.TextChanged+=Custom;second.TextChanged+=Custom;
            for(int i=0;i<3;i++)
            {
                int n=i;
                Swatch(793,301+54*i,"Range "+(i+1),bands[i],c=>{bands[n]=c;Custom(null,null);});
            }
            ButtonAt(749,510,85,35,"Apply","primary",()=>{
                if(!ReadBounds(out int a,out int b)){notice="Use two increasing limits from 0 to 999.";Invalidate();return;}
                u.Low=a;u.Medium=b;u.Bands=(Color[])bands.Clone();
                bands=null;notice="Thresholds saved";App.SkinChanged();
            },null,false,null,Card);
            ButtonAt(648,510,90,35,"Cancel","normal",()=>{bands=null;notice="";Navigate(2);});
        }
        bool DefaultBands()
        {
            for(int i=0;i<3;i++)if(bands[i]!=TrayDigits.Background[i])return false;
            return true;
        }
        bool ReadBounds(out int a,out int b)
        {
            a=b=0;
            return first!=null && second!=null && int.TryParse(first.Text,out a) && int.TryParse(second.Text,out b) && Look.Valid(a,b);
        }
        void Custom(object sender,EventArgs e)
        {
            preset=3;notice="";
            foreach(Control c in Controls)
                if(c is ActionButton b && b.Kind=="seg" && b.Top==Px(207)){b.Active=b.Text=="Custom";b.Invalidate();}
            Invalidate();
        }

        void WidgetControls()
        {
            ButtonAt(713,77,144,34,"Reset position","normal",()=>{
                Config.WidgetX=Config.WidgetY=int.MinValue;Config.WidgetWidth=200;App.UpdateDisplay();App.Save();Navigate(2);
            },"reset",false,null,Bg);
            Segments(252,207,584,34,new[]{"Tray only","Widget only","Both"},Config.Display,i=>{
                Config.Display=i;if(i!=2)Config.PassThrough=false;
                App.UpdateDisplay();App.Save();Navigate(2);
            });
            Slider(507,270,269,170,360,Config.WidgetWidth,"Width",n=>{Config.WidgetWidth=n;App.UpdateDisplay();Invalidate();},n=>App.Save());
            Slider(507,316,269,35,100,Config.WidgetOpacity,"Opacity",n=>{Config.WidgetOpacity=n;App.UpdateDisplay();Invalidate();},n=>App.Save());
            Toggle(399,"Always on top",Config.Top,v=>{Config.Top=v;App.UpdateDisplay();},true,480);
            Toggle(399,"Lock position",Config.Locked,v=>{Config.Locked=v;App.UpdateDisplay();});
            Toggle(450,"Show small graph",Config.Graph,v=>{Config.Graph=v;App.UpdateDisplay();},true,480);
            Toggle(450,"Show target host",Config.Host,v=>{Config.Host=v;App.UpdateDisplay();});
            if(Config.Display==2)Toggle(511,"Click through widget",Config.PassThrough,v=>{Config.PassThrough=v;App.UpdateDisplay();});
        }

        void AppearanceControls()
        {
            if(draft==null)draft=Config.UI.Copy();
            Segments(231,126,628,36,new[]{"Tray indicator","Colors & type","Interface"},appearanceTab,Tab,true);
            if(appearanceTab==0)
            {
                Segments(548,264,286,34,new[]{"Numbers","Graph"},draft.Numbers?0:1,i=>{draft.Numbers=i==0;Navigate(3);});
                if(draft.Numbers)
                {
                    Segments(252,315,584,36,new[]{draft.Glass?"Glass":"Classic Color","Dynamic Island","Transparent Numbers","Color Dot"},draft.Style,i=>{draft.Style=i;Navigate(3);});
                }
                else
                {
                    int[] scales={100,250,500,1000,5000};
                    Segments(433,315,401,36,Array.ConvertAll(scales,n=>n+" ms"),Array.IndexOf(scales,draft.GraphLimit),i=>{draft.GraphLimit=scales[i];Navigate(3);});
                }
                if(draft.Style==3 && draft.Numbers)
                {
                    Slider(405,371,225,6,15,draft.DotSize,"Dot size",v=>{draft.DotSize=v;Invalidate();});
                    Toggle(389,"Outline",draft.Ring,v=>draft.Ring=v,false);
                }
                else if(draft.Style==0 && draft.Numbers)
                {
                    Toggle(389,"Offline seconds",draft.Counter,v=>draft.Counter=v,false,480);
                    Toggle(389,"Glass finish",draft.Glass,v=>{draft.Glass=v;Navigate(3);},false);
                }
                else Toggle(389,"Show offline seconds",draft.Counter,v=>draft.Counter=v,false);
                if(draft.Style!=2 || !draft.Numbers)
                    Slider(494,428,278,0,100,draft.Opacity,"Background opacity",v=>{draft.Opacity=v;Invalidate();});
            }
            if(appearanceTab==1)
            {
                for(int i=0;i<4;i++)
                {
                    int item=i;
                    string label=new[]{"Good","Medium","High","Offline"}[i];
                    Swatch(255+i*146,269,label+" numerals",draft.Style==0 && draft.Glass?TrayDigits.GlassInk(draft,i):draft.Style!=0 && draft.Text[i]==TrayDigits.Inks[i]?draft.Bands[i]:draft.Text[i],
                        c=>{draft.Text[item]=c;draft.Contrast=false;Navigate(3);});
                }
                Swatch(478,325,"Background",draft.Back,c=>draft.Back=c);
                Toggle(341,"Automatic contrast",draft.Contrast,v=>draft.Contrast=v,false);
                Segments(421,382,413,35,new[]{"Adaptive","Bold","Regular"},draft.Font,i=>{draft.Font=i;Navigate(3);});
            }
            if(appearanceTab==2)
            {
                string[] themes={"System","Light","Dark"};
                Segments(479,271,355,36,themes,Array.IndexOf(themes,draft.Theme),i=>{draft.Theme=themes[i];Navigate(3);});
                Swatch(793,333,"Brand accent",draft.Accent,c=>draft.Accent=c);
                Toggle(418,"Fluid Motion Effects",draft.Fluid,v=>draft.Fluid=v,false);
            }
            ButtonAt(231,520,218,38,"Reset to HARIVA Defaults","normal",()=>{
                draft=new Look();
                notice="Review and apply";Navigate(3);
            },"reset",false,null,Bg);
            ButtonAt(650,520,92,38,"Cancel","normal",()=>{draft=null;notice="";Navigate(3);},null,false,null,Bg);
            ButtonAt(751,520,106,38,"Apply","primary",()=>{
                Config.UI=draft.Copy();notice="Appearance saved";App.SkinChanged();
            },"check");
        }
    }

    internal sealed class ColorEditor : Form
    {
        public Color Result;
        readonly Motion fade=new Motion();
        public ColorEditor(Color color,string caption)
        {
            Result=color;
            Text=L.T(caption);RightToLeft=L.Fa?RightToLeft.Yes:RightToLeft.No;RightToLeftLayout=L.Fa;BackColor=Card;ForeColor=Ink;Font=new Font("Segoe UI",10);
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(342,142);
            var chip=new Panel{Bounds=new Rectangle(18,19,58,34),BackColor=color};
            var input=new TextBox{Text=Look.Hex(color),RightToLeft=RightToLeft.No,MaxLength=7,Bounds=new Rectangle(87,23,106,30),BackColor=Raised,ForeColor=Ink,AccessibleName="Hex color"};
            var picker=new Button{Text=L.T("Pick color…"),Bounds=new Rectangle(206,18,116,36),FlatStyle=FlatStyle.Flat};
            var cancel=new Button{Text=L.T("Cancel"),Bounds=new Rectangle(107,84,100,37),DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat};
            var ok=new Button{Text=L.T("Use color"),Bounds=new Rectangle(218,84,104,37),BackColor=Brand,ForeColor=PrimaryText,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};
            picker.FlatAppearance.BorderColor=cancel.FlatAppearance.BorderColor=ok.FlatAppearance.BorderColor=Border;
            Controls.AddRange(new Control[]{chip,input,picker,cancel,ok});AcceptButton=ok;CancelButton=cancel;
            input.TextChanged+=(s,e)=>{ok.Enabled=Look.Parse(input.Text,out Color c);if(ok.Enabled)chip.BackColor=Result=c;};
            picker.Click+=(s,e)=>{using(var dialog=new ColorDialog{FullOpen=true,Color=Result})if(dialog.ShowDialog(this)==DialogResult.OK)input.Text=Look.Hex(dialog.Color);};
            if(Motion.Enabled)Opacity=.4;
            Shown+=(s,e)=>fade.Start(140,t=>Opacity=.4+.6*t);
        }
        protected override void Dispose(bool disposing){if(disposing){fade.Dispose();Font.Dispose();}base.Dispose(disposing);}
    }
}
