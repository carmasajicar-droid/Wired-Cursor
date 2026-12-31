using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

internal static partial class Showcase {
    internal static int Effects(){
        string dir="Effects-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1280,720));
        int[] skins={7,8,9,10,1,2};
        var modes=new Settings[6];var motions=new Motion[6];var renders=new Renderer[6];
        float[] peak=new float[6],lastSpan=new float[6];
        for(int j=0;j<6;j++){
            modes[j]=new Settings();modes[j].SelectSkin(skins[j]);
            motions[j]=new Motion();renders[j]=new Renderer();
        }
        try{
            using(var image=new Bitmap(1200,920))
            using(var g=Graphics.FromImage(image))
            using(var font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var log=new StreamWriter(Path.Combine(dir,"report.txt"))){
                float maxDelta=0;int gather=0,flight=0;
                int[] maxA={0,0},samples={0,0},visible={0,0};
                for(int n=0;n<240;n++){
                    int frame=n+180;
                    Point p=Circuit(frame);
                    if(n>=130)p=new Point(650,365);
                    bool day=n<87 || n>=196;
                    var text=day?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
                    g.Clear(day?Color.FromArgb(248,246,238):Color.FromArgb(38,49,66));
                    for(int j=0;j<6;j++){
                        var m=motions[j];
                        for(int k=0;k<2;k++){
                            m.Busy=false;
                            m.Step(desk,0,.88f,p,n==78,n==96,n==33?120:n==56?-120:0,1f/60,n==24);
                            m.Skin(modes[j],desk,1f/60);
                        }
                        var cable=new Cable(m,desk);var c=m.Cat;
                        if(m.Tip!=p || (m.Fox!=null)!=(j<4) || (cable.BarrelScale==0)!=(j<4))return 91;
                        peak[j]=Math.Max(peak[j],c.tuck);
                        if(j<4){
                            if(n>0)maxDelta=Math.Max(maxDelta,Math.Abs(c.Span-lastSpan[j]));
                            lastSpan[j]=c.Span;
                            if(j==0){
                                if(c.brush.gather>.65f)gather++;
                                if(c.brush.extend>.65f)flight++;
                                log.WriteLine("{0} {1:F2} {2:F2} {3:F2} {4:F2}",n,c.brush.gather,c.brush.extend,c.Span,c.tuck);
                            }
                        }
                        int x=(j%3)*400,y=(j/3)*460;
                        g.DrawString(Settings.Names[skins[j]],font,text,x+16,y+12);
                        g.DrawString("3×",font,text,x+349,y+12);
                        g.DrawString("1:1",font,text,x+16,y+302);
                        var state=g.Save();
                        g.SetClip(new Rectangle(x,y+38,400,246));
                        g.TranslateTransform(x+200,y+177);g.ScaleTransform(3,3);
                        g.TranslateTransform(-c.Position.X,-c.Position.Y);
                        renders[j].Draw(g,m,cable,desk);g.Restore(state);
                        state=g.Save();g.SetClip(new Rectangle(x,y+297,400,161));
                        g.TranslateTransform(x+200-c.Position.X,y+383-c.Position.Y);
                        renders[j].Draw(g,m,cable,desk);g.Restore(state);
                        if(j==5){
                            int i=day?0:1;
                            int a=renders[j].Center;
                            samples[i]++;maxA[i]=Math.Max(maxA[i],a);if(a>5)visible[i]++;
                        }
                    }
                    using(var pen=new Pen(Color.FromArgb(63,126,133,147))){
                        for(int i=1;i<=2;i++)g.DrawLine(pen,i*400,0,i*400,920);
                        foreach(int h in new[]{290,460,750})g.DrawLine(pen,0,h,1200,h);
                    }
                    image.Save(Path.Combine(dir,"f"+n.ToString("000")+".png"),ImageFormat.Png);
                }
                log.WriteLine("240 frames, 6 materials, hotspot + mode OK. Ink rest {0:F2}",motions[4].Cat.Rest);
                for(int i=0;i<2;i++)log.WriteLine("Smoke {0} max={1} visible={2}/{3}",i,maxA[i],visible[i],samples[i]);
                return maxA[0]<255 && maxA[1]<255 && visible[0]*visible[1]>0 && motions[4].Cat.Rest>.8f?0:96;
            }
        }finally{foreach(var r in renders)r.Dispose();}
    }
}
