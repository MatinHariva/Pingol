// SPDX-License-Identifier: MIT
// Derived from PingoMeter, Copyright (c) 2017 EFLFE, and the modified v3 edition.
using System;
using System.Drawing;
using System.Windows.Forms;
using static Pingol.Hariva;

namespace Pingol
{
    internal sealed class TrayMenu : ContextMenuStrip
    {
        readonly NotificationIcon app;
        readonly ToolStripMenuItem mini,focus;
        internal TrayMenu(NotificationIcon owner)
        {
            app=owner;
            ShowImageMargin=false; ShowCheckMargin=false;DropShadowEnabled=true;
            Padding=new Padding(5);
            Renderer=new MenuRenderer();
            Add("Pingol","pulse",()=>app.ShowPage(0));
            Add("Network Statistics","stats",()=>app.ShowPage(1));
            Items.Add(new ToolStripSeparator());
            Add("Connections","target",()=>app.ShowPage(5));
            Add("History","clock",()=>app.ShowPage(6));
            Add("Alerts","speaker",()=>app.ShowPage(7));
            focus=Add("Focus mode","clock",()=>app.SetFocus(Config.Focused?0:30));
            Add("Settings","settings",()=>app.ShowPage(2));
            Add("Appearance","theme",()=>app.ShowPage(3));
            mini=Add("Show widget","mini",app.ToggleMini);
            Add("About","info",()=>app.ShowPage(4));
            Items.Add(new ToolStripSeparator());
            Add("Exit Pingol","exit",app.Exit);
            AutoSize=false;
            Size=new Size(230,409);
            Opening+=(s,e)=>{focus.Text=Config.Focused?"End focus":"Focus · 30 min";mini.Text=app.HasMini?"Hide widget":"Show widget";};
            Restyle();
        }
        ToolStripMenuItem Add(string title,string icon,Action click)
        {
            var item=new ToolStripMenuItem(title,null,(s,e)=>click());
            item.AutoSize=false;
            item.Size=new Size(220,35);item.Tag=icon;
            Items.Add(item);return item;
        }
        public void Restyle(){BackColor=Card;ForeColor=Ink;Invalidate();}
        sealed class MenuRenderer : ToolStripRenderer
        {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Card);}
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using(var pen=new Pen(Border))e.Graphics.DrawRectangle(pen,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
            }
            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                Line(e.Graphics,Border,10,3,e.Item.Width-10,3);
            }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                var g=e.Graphics;var item=e.Item;Setup(g,1);L.Mirror(g,item.Width);
                if(item.Selected)Box(g,1,1,item.Width-2,item.Height-2,7,Tint);
                Glyph(g,(string)item.Tag,12,9,17,item.Selected?Accent:Muted);
                TextAt(g,item.Text,41,0,item.Width-46,item.Height,14,Ink,item.Text=="Pingol");
            }
        }
    }
}
