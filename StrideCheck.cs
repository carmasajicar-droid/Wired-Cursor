using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

internal sealed partial class Cat {
    internal float PhaseCheck {get{return Vulpine?brush.cycle:strideCycle;}}
    internal bool SupportCheck(int i){return Vulpine?brush.support[i]:stance[i];}
    internal PointF FootCheck(int i,float k){
        PointF p=Vulpine?brush.feet[i]:Paw(i);
        float root=Vulpine?((i%2==1?11:-11)+(i>=2?1.25f:-1.25f)):((i%2==1?Fore:Rear)+(i>=2?3:-3));
        return new PointF(Position.X+(root+p.X)*(turn<0?-k:k),Position.Y+(12+p.Y)*k);
    }
}
internal static class StrideCheck {
#if BASE35
    static int Main(){return Run();}
    const string version="0.3.35";
#else
    const string version="0.3.39";
#endif
    static readonly int[] ends={0,180,360,540,720,840,960,990,1150,1180,1310,1340,1470,1830};
    static readonly int[] xs={320,407,570,861,1300,1840,1490,490,490,490,490,490,490,490};
    static readonly int[] ys={540,540,542,540,543,541,540,540,540,330,330,570,570,570};
    static readonly string[] labels={"58 px/s","109 px/s","194 px/s","293 px/s","540 px/s","Разворот","Рывок","Торможение","Вверх","Приземление","Вниз","Приземление","Покой"};
    internal static int Run(){
        string dir="Stride-"+version+"-"+DateTime.Now.ToString("HHmmssfff");Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1920,1080));bool ok=true;
        using(var log=File.CreateText(Path.Combine(dir,"report.txt")))
        using(var frame=new Bitmap(640,640))
        using(var g=Graphics.FromImage(frame))
        using(var font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
        for(int j=0;j<2;j++)using(var r=new Renderer()){
            var settings=new Settings();settings.SelectSkin(j==0?0:5);
            var m=new Motion();int n=0,up=0,down=0;
            float prev=0;var planted=new bool[4];var last=new PointF[4];
            for(int seg=0;seg<labels.Length;seg++){
                int len=ends[seg+1]-ends[seg],samples=0,holds=0;
                double cycles=0,travel=0,slip=0,lag=0,gallop=0,burst=0;
                for(int i=1;i<=len;i++,n++){
                    float a=(float)i/len;
                    if(seg>=5)a=a*a*(3-2*a);
                    Point p=new Point(xs[seg]+(int)Math.Round(a*(xs[seg+1]-xs[seg])),ys[seg]+(int)Math.Round(a*(ys[seg+1]-ys[seg])));
                    m.Step(desk,0,.88f,p,false,false,0,1f/120);
                    var old=m.Cat==null?PointF.Empty:m.Cat.Position;
                    m.Skin(settings,desk,1f/120);var c=m.Cat;
                    if(m.Tip!=p || float.IsNaN(c.Position.X))return 121;
                    if(c.lift>.4f){if(c.descending)down++;else up++;}
                    float k=m.Scale*m.CatFactor*Cat.SmokeScale;
                    if(i>len/3){
                        samples++;cycles+=(c.PhaseCheck-prev+1)%1;
                        travel+=Math.Abs(c.Position.X-old.X);lag+=Math.Abs(p.X-c.Position.X);gallop+=c.gallop;
#if !BASE35
                        burst=Math.Max(burst,c.Sprint);
#endif
                    }
                    prev=c.PhaseCheck;
                    for(int f=0;f<4;f++){
                        PointF foot=c.FootCheck(f,k);
                        if(i>len/3 && planted[f] && c.SupportCheck(f)){holds++;slip+=Math.Abs(foot.X-last[f].X);}
                        planted[f]=c.SupportCheck(f);last[f]=foot;
                    }
                    if(n%4==0){
                        int y=j*320;var bg=j==0?Color.FromArgb(245,242,231):Color.FromArgb(40,52,71);
                        var text=j==0?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
                        using(var b=new SolidBrush(bg))g.FillRectangle(b,0,y,640,320);
                        g.DrawString(version+"    /    "+Settings.Names[settings.SkinId]+"    ·    "+labels[seg],font,text,15,y+10);
                        var cable=new Cable(m,desk);
                        for(int row=0;row<2;row++){
                            var state=g.Save();
                            g.SetClip(new Rectangle(0,y+(row==0?36:212),640,row==0?174:108));
                            g.TranslateTransform(290,y+(row==0?155:273));if(row==0)g.ScaleTransform(3,3);
                            g.TranslateTransform(-c.Position.X,-c.Position.Y);
                            using(var pen=new Pen(Color.FromArgb(80,124,138,150),1))
                            for(int q=0;q<1920;q+=20)g.DrawLine(pen,q,c.Position.Y+17,q,c.Position.Y+21);
                            r.Draw(g,m,cable,desk);g.Restore(state);
                            g.DrawString(row==0?"3×":"1:1",font,text,15,y+(row==0?44:222));
                        }
                        if(j==0)frame.Save(Path.Combine(dir,"cat"+(n/4).ToString("000")+".png"));
                        else{
                            using(var cat=new Bitmap(Path.Combine(dir,"cat"+(n/4).ToString("000")+".png")))g.DrawImageUnscaledAndClipped(cat,new Rectangle(0,0,640,320));
                            frame.Save(Path.Combine(dir,"f"+(n/4).ToString("000")+".png"));
                        }
                    }
                }
                log.WriteLine("{0} {1} Hz={2:F2} stridePx={3:F1} gap={4:F1} holds={5} slipX={6:F3} gallop={7:F2} burst={8:F2}",j,seg,cycles*120/samples,travel/Math.Max(.01,cycles),lag/samples,holds,slip/Math.Max(1,holds),gallop/samples,burst);
                if(seg<4 && (holds==0 || burst>.05))ok=false;
            }
            log.WriteLine("up/down={0}/{1} rest={2:F2}",up,down,m.Cat.Rest);ok &=up>0 && down>0 && m.Cat.Rest>.95f;
        }
        return ok?0:122;
    }
}
