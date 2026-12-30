using System;
using System.Windows.Forms;

internal sealed class Settings
{
    internal readonly Laser Spot=new Laser();
    internal int Height=88,Opacity=100;
    internal int CatPercent=135;
    internal ToolStripMenuItem CatSizes(Action changed) {
        var menu=new ToolStripMenuItem("Размер котёнка");
        foreach(int percent in new[]{75,100,115,135,150,175,200}) {
            int v=percent;
            var option=new ToolStripMenuItem(v+" %"+(v==135?" · по умолчанию":""));
            option.Checked=v==CatPercent;
            option.Click+=delegate {
                CatPercent=v;
                foreach(ToolStripMenuItem item in menu.DropDownItems) item.Checked=item==option;
                changed();
            };
            menu.DropDownItems.Add(option);
        }
        return menu;
    }
    internal Edge Dock=Edge.Bottom;
    internal ToolStripMenuItem EdgeOptions(Action changed) {
        var menu=new ToolStripMenuItem("Край крепления");
        string[] names={"Снизу · 72 %","Слева","Справа","Сверху"};
        foreach(Edge e in Enum.GetValues(typeof(Edge))) {
            Edge edge=e;
            var option=new ToolStripMenuItem(names[(int)edge]);
            option.Checked=edge==Dock;
            option.Click+=delegate {
                foreach(ToolStripMenuItem item in menu.DropDownItems) item.Checked=item==option;
                Dock=edge;
                changed();
            };
            menu.DropDownItems.Add(option);
        }
        return menu;
    }
    internal bool Paused,Laser=true,Smoke,Spirit,Ink,Black=true;
    internal ToolStripMenuItem Skins(Action changed) {
        var menu=new ToolStripMenuItem("Скин");
        var mouse=new ToolStripMenuItem("Biscuit");
        var cat=new ToolStripMenuItem("Laser Cat");
        var smoke=new ToolStripMenuItem("Smoke Cat");
        var spirit=new ToolStripMenuItem("Smoke Spirit");
        var ink=new ToolStripMenuItem("Ink Cat");
        var black=new ToolStripMenuItem("Black Smoke"){Checked=true};
        menu.DropDownItems.Add(black);
        menu.DropDownItems.Add(ink);
        menu.DropDownItems.Add(spirit);
        menu.DropDownItems.Add(smoke);menu.DropDownItems.Add(mouse);menu.DropDownItems.Add(cat);
        menu.DropDownItemClicked+=delegate(object sender,ToolStripItemClickedEventArgs e) {
            Black=e.ClickedItem==black;black.Checked=Black;
            Ink=e.ClickedItem==ink;ink.Checked=Ink;
            Spirit=e.ClickedItem==spirit;spirit.Checked=Spirit;Smoke=e.ClickedItem==smoke;Laser=Black || Ink || Spirit || Smoke || e.ClickedItem==cat;
            cat.Checked=e.ClickedItem==cat;smoke.Checked=Smoke;mouse.Checked=!Laser;changed();
        };
        return menu;
    }
    internal bool Solid {get{return Black || Ink || Smoke;}}
    internal byte Alpha {get{return Solid?(byte)255:(byte)Math.Round(Opacity*2.55);}}
    internal ToolStripMenuItem Options(string name,int[] values,bool size,Action changed) {
        var menu=new ToolStripMenuItem(name);
        foreach(int value in values) {
            int v=value;
            var option=new ToolStripMenuItem(v+(size?" px":"%"));
            option.Checked=v==(size?Height:Opacity);
            option.Click+=delegate {
                foreach(ToolStripMenuItem item in menu.DropDownItems) item.Checked=item==option;
                if(size) Height=v; else Opacity=v;
                changed();
            };
            menu.DropDownItems.Add(option);
        }
        return menu;
    }
}








