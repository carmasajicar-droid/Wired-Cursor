using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

internal sealed class Laser {
    static readonly string[][] choices={
        new[]{"4 px","6 px","8 px","10 px"},
        new[]{"Алый","Зелёный","Голубой","Фиолетовый","Янтарный"},
        new[]{"Мягкая","Обычная","Высокая"},
        new[]{"Без ореола","Слабое","Обычное","Усиленное"}
    };
    static readonly string[] labels={"Диаметр","Цвет","Яркость","Свечение"};
    static readonly int[] colors={0xff1123,0x04de60,0x009dff,0xa437ff,0xff7900};
    readonly int[] values={1,0,1,2};
    internal Color Tint {get{return Color.FromArgb(unchecked((int)0xff000000)|colors[values[1]]);}}
    internal float Power {get{return .72f+.28f*values[2];}}
    internal float Glow {get{return values[3]*.5f;}}
    internal int Diameter {get{return 4+2*values[0];}}
    internal string Code {get{return string.Join(",",values);}}
    internal void Set(int diameter,int color,int brightness,int glow) {
        values[0]=diameter;values[1]=color;values[2]=brightness;values[3]=glow;
    }
    internal bool Load(string path) {
        try {
            if(!File.Exists(path) || new FileInfo(path).Length>64)return false;
            var parts=File.ReadAllText(path).Trim().Split(',');
            var parsed=new int[4];
            if(parts.Length!=4)return false;
            for(int i=0;i<4;i++)
                if(!int.TryParse(parts[i],out parsed[i]) || parsed[i]<0 || parsed[i]>=choices[i].Length)return false;
            parsed.CopyTo(values,0);return true;
        } catch(IOException) {return false;} catch(UnauthorizedAccessException) {return false;}
    }
    internal bool Save(string path) {
        try { File.WriteAllText(path,Code);return true; }
        catch(IOException) {return false;} catch(UnauthorizedAccessException) {return false;}
    }
    internal ToolStripMenuItem Menu(string path,Action changed) {
        var menu=new ToolStripMenuItem("Лазерная точка");
        var groups=new ToolStripMenuItem[4];
        Action apply=delegate {
            for(int k=0;k<4;k++) for(int j=0;j<choices[k].Length;j++)
                ((ToolStripMenuItem)groups[k].DropDownItems[j]).Checked=values[k]==j;
        };
        Action update=delegate {
            apply();menu.Text=Save(path)?"Лазерная точка":"Лазерная точка · не сохранено";
            changed();
        };
        for(int i=0;i<4;i++) {
            int k=i;
            groups[k]=new ToolStripMenuItem(labels[k]);
            for(int j=0;j<choices[k].Length;j++) {
                int v=j;
                groups[k].DropDownItems.Add(choices[k][v],null,delegate {values[k]=v;update();});
            }
            menu.DropDownItems.Add(groups[k]);
        }
        apply();
        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add("Сбросить настройки точки",null,delegate {Set(1,0,1,2);update();});
        return menu;
    }
}
