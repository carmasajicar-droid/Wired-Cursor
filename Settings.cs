using System;
using System.Windows.Forms;

internal sealed class Settings
{
    internal readonly Laser Spot=new Laser();
    internal int Height=88,Opacity=100;
    internal int CatPercent=135;
    internal ToolStripMenuItem CatSizes(Action changed) {
        var menu=new ToolStripMenuItem("Размер питомца");
        foreach(int percent in Sizes) {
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
    internal bool Paused,Laser=true,Spirit,Ink,Black=true,Fox;
    internal int Fire;
    internal int SkinId {get{return Fire>0?6+Fire:Fox?5:Ink?1:Spirit?2:0;}}
    internal static readonly string[] Names={"Black Smoke","Ink Cat","Smoke Spirit","","","FOX","","FIRE FOX · Gold","FIRE FOX · Coal","FIRE FOX · Gas","Pixel Fire Fox"};
    internal void SelectSkin(int id) {
        if(id<0 || id>=Names.Length || Names[id]=="")id=0;
        Fire=id>=7?id-6:0;Fox=id==5 || Fire>0;
        Black=id==0;Ink=id==1;Spirit=id==2;Laser=!Fox;
    }
    internal static readonly int[] Sizes={75,100,115,135,150,175,200};
    internal void Preferences(string file,bool save) {
        try {
            if(save) {System.IO.File.WriteAllText(file,SkinId+","+CatPercent);return;}
            if(!System.IO.File.Exists(file) || new System.IO.FileInfo(file).Length>40)return;
            string[] parts=System.IO.File.ReadAllText(file).Split(',');
            int id,size;
            if(parts.Length==2 && int.TryParse(parts[0],out id) && int.TryParse(parts[1],out size)
                && Array.IndexOf(Sizes,size)>=0) {SelectSkin(id);CatPercent=size;}
        } catch(System.IO.IOException) {} catch(UnauthorizedAccessException) {}
    }
    internal ToolStripMenuItem Skins(Action changed) {
        var menu=new ToolStripMenuItem("Скин");
        string[] names=Names;
        foreach(int id in new[]{0,1,2,5,7,8,9,10}) {
            int k=id;
            var option=new ToolStripMenuItem(names[k]){Checked=k==SkinId};
            option.Click+=delegate {
                SelectSkin(k);
                foreach(ToolStripMenuItem item in menu.DropDownItems)item.Checked=item==option;
                changed();
            };
            menu.DropDownItems.Add(option);
        }
        return menu;
    }
    internal bool Solid {get{return Fox || Black || Ink;}}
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

