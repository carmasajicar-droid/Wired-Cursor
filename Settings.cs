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

    internal bool DotOnly,Paused,Laser=true,Spirit,Ink,Black=true,White,Fox;
    internal int Fire;
    internal int SkinId {get{return White?11:Fire>0?6+Fire:Fox?5:Ink?1:Spirit?2:0;}}
    internal static readonly string[] Names={"Black Smoke","Ink Cat","Smoke Spirit","","","FOX","","FIRE FOX · Gold","FIRE FOX · Coal","FIRE FOX · Gas","Pixel Fire Fox","White Smoke"};
    internal void SelectSkin(int id) {
        if(id<0 || id>=Names.Length || Names[id]=="")id=0;
        White=id==11;Fire=id>=7 && !White?id-6:0;Fox=id==5 || Fire>0;
        Black=id==0;Ink=id==1;Spirit=id==2;Laser=!Fox;
    }
    internal static readonly int[] Sizes={75,100,115,135,150,175,200};
    internal void Preferences(string file,bool save) {
        try {
            if(save) {System.IO.File.WriteAllText(file,SkinId+","+CatPercent+","+Height+","+Opacity+","+(int)Dock+",,"+(DotOnly?1:0));return;}
            if(!System.IO.File.Exists(file) || new System.IO.FileInfo(file).Length>40)return;
            string[] parts=System.IO.File.ReadAllText(file).Split(',');
            int id,size;
            if((parts.Length==2 || parts.Length==5 || parts.Length==6 || parts.Length==7) && int.TryParse(parts[0],out id) && int.TryParse(parts[1],out size)
                && Array.IndexOf(Sizes,size)>=0) {
                SelectSkin(id);CatPercent=size;
                DotOnly=parts.Length==7 && parts[6].Trim()=="1";
                if(parts.Length>=5){
                    // Legacy sixth field is ignored: cursor replacement is automatic.
                    int v;
                    if(int.TryParse(parts[2],out v) && Array.IndexOf(new[]{70,88,100,115},v)>=0)Height=v;
                    if(int.TryParse(parts[3],out v) && Array.IndexOf(new[]{50,70,85,100},v)>=0)Opacity=v;
                    if(int.TryParse(parts[4],out v) && Enum.IsDefined(typeof(Edge),v))Dock=(Edge)v;
                }
            }
        } catch(System.IO.IOException) {} catch(UnauthorizedAccessException) {}
    }
    internal ToolStripMenuItem Skins(Action changed) {
        var menu=new ToolStripMenuItem("Скин");
        string[] names=Names;
        foreach(int id in new[]{0,11,1,2,5,7,8,9,10}) {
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
    internal bool Solid {get{return Fox || Black || White || Ink;}}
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



