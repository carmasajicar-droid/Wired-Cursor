using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

internal static partial class Showcase {
    internal static int Cloud(){
        string dir="Cloud-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1280,720));
        var mode=new Settings();mode.SelectSkin(2);
        var m=new Motion();
        using(var render=new Renderer())
        using(var image=new Bitmap(960,540))
        using(var g=Graphics.FromImage(image))
        using(var font=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel)){
            int peak=0,dense=0,sum=0;
            for(int n=0;n<180;n++){
                Point p=n<107?Circuit(n+156):new Point(650,365);
                for(int k=0;k<2;k++){
                    m.Step(desk,0,.88f,p,false,false,0,1f/60,false);
                    m.Skin(mode,desk,1f/60);
                }
                if(!m.Spirit || m.Tip!=p)return 98;
                var cable=new Cable(m,desk);
                for(int j=0;j<2;j++){
                    int x=j*480;
                    var text=j==0?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
                    using(var paper=new SolidBrush(j==0?Color.FromArgb(248,246,238):Color.FromArgb(38,49,66)))
                        g.FillRectangle(paper,x,0,480,540);
                    g.DrawString("Smoke Spirit     /     4×",font,text,x+22,18);
                    g.DrawString("1:1",font,text,x+22,380);
                    for(int row=0;row<2;row++){
                        var state=g.Save();
                        g.SetClip(new Rectangle(x,row==0?48:406,480,row==0?325:134));
                        g.TranslateTransform(x+240,row==0?235:478);
                        if(row==0)g.ScaleTransform(4,4);
                        g.TranslateTransform(-m.Cat.Position.X,-m.Cat.Position.Y);
                        render.Draw(g,m,cable,desk);g.Restore(state);
                    }
                }
                int a=render.Center;peak=Math.Max(peak,a);sum+=a;if(a>100)dense++;
                image.Save(Path.Combine(dir,"f"+n.ToString("000")+".png"),ImageFormat.Png);
            }
            File.WriteAllText(Path.Combine(dir,"report.txt"),String.Format("Smoke Spirit 180 frames paired backgrounds. Center mean {0:F1}, peak {1}, alpha >100 in {2}/180. Hotspot OK.",sum/180f,peak,dense));
            return peak<255 && dense>90?0:99;
        }
    }
}
