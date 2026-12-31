using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

internal static partial class Showcase {
    internal static int Beta(){
        string dir="Beta-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1280,720));
        int[] skins={5,7,8,9,10,0,1,2};
        var modes=new Settings[8];var motions=new Motion[8];var renders=new Renderer[8];
        float[] peak=new float[8],lastSpan=new float[8];
        for(int j=0;j<8;j++){
            modes[j]=new Settings();modes[j].SelectSkin(skins[j]);
            motions[j]=new Motion();renders[j]=new Renderer();
        }
        try{
            using(var image=new Bitmap(1600,920))
            using(var g=Graphics.FromImage(image))
            using(var font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var log=new StreamWriter(Path.Combine(dir,"report.txt"))){
                float maxDelta=0;int gather=0,flight=0;
                int[] maxA={0,0},samples={0,0},visible={0,0};
                for(int n=0;n<360;n++){
                    int frame=n+90;
                    Point p=Circuit(frame);
                    if(n>=260 && n<300)p=new Point(640+((n/6)%2==0?105:-105),360+(int)(44*Math.Sin(n*.6)));
                    bool day=n<146 || n>=302;
                    var text=day?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
                    g.Clear(day?Color.FromArgb(248,246,238):Color.FromArgb(38,49,66));
                    for(int j=0;j<8;j++){
                        var m=motions[j];
                        for(int k=0;k<2;k++){
                            m.Busy=false;
                            m.Step(desk,0,.88f,p,n==78,n==96,n==33?120:n==56?-120:0,1f/60,n==24);
                            m.Skin(modes[j],desk,1f/60);
                        }
                        var cable=new Cable(m,desk);var c=m.Cat;
                        if(m.Tip!=p || (m.Fox!=null)!=(j<5) || (cable.BarrelScale==0)!=(j<5))return 91;
                        peak[j]=Math.Max(peak[j],c.tuck);
                        if(j<5){
                            if(n>0)maxDelta=Math.Max(maxDelta,Math.Abs(c.Span-lastSpan[j]));
                            lastSpan[j]=c.Span;
                            if(j==0){
                                if(c.brush.gather>.65f)gather++;
                                if(c.brush.extend>.65f)flight++;
                                log.WriteLine("{0} {1:F2} {2:F2} {3:F2} {4:F2}",n,c.brush.gather,c.brush.extend,c.Span,c.tuck);
                            }
                        }
                        int x=(j%4)*400,y=(j/4)*460;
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
                        if(j==7){
                            int i=day?0:1;
                            int a=renders[j].Center;
                            samples[i]++;maxA[i]=Math.Max(maxA[i],a);if(a>5)visible[i]++;
                        }
                    }
                    using(var pen=new Pen(Color.FromArgb(63,126,133,147))){
                        for(int i=1;i<=3;i++)g.DrawLine(pen,i*400,0,i*400,920);
                        foreach(int h in new[]{290,460,750})g.DrawLine(pen,0,h,1600,h);
                    }
                    image.Save(Path.Combine(dir,"f"+n.ToString("000")+".png"),ImageFormat.Png);
                }
                log.WriteLine("gather={0} extend={1} maxSpanDelta={2:F2}",gather,flight,maxDelta);
                for(int i=0;i<2;i++)log.WriteLine("Smoke {0} centerAlphaMax={1} visible={2}/{3}",i==0?"day":"night",maxA[i],visible[i],samples[i]);
                for(int j=0;j<8;j++){
                    var c=motions[j].Cat;
                    log.WriteLine("{0} tuck={1:F2} final={2:F2} up/down={3}/{4} pounce={5}",Settings.Names[skins[j]],peak[j],c.tuck,c.brush.up,c.brush.down,c.Pounces);
                }
                var dual=new Desktop(new[]{new Rectangle(0,0,2560,1440),new Rectangle(-1920,357,1920,1080)},new[]{1f,1f});
                for(int j=0;j<8;j++)for(int n=0;n<160;n++){
                    var m=motions[j];Point p=new Point(5*Math.Abs(n-80)-200,600);
                    int screen=dual.Index(p);float dt=screen==0?1f/144:1f/60;
                    m.Step(dual,screen,.88f,p,false,false,0,dt);
                    m.Skin(modes[j],dual,dt);
                    var box=new Cable(m,dual).Bounds(m,dual.Bounds);
                    if(!box.Contains(p)||!box.Contains(Point.Round(m.Cat.Position))||m.Tip!=p)return 92;
                }
                log.WriteLine("dual 1280 steps OK");
                return gather>0 && flight>0 && maxDelta<4 && maxA[0]<255 && maxA[1]<255 && visible[0]*visible[1]>0?0:93;
            }
        }finally{foreach(var r in renders)r.Dispose();}
    }
}
