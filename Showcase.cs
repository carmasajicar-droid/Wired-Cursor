using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

internal static partial class Showcase {
    static Point PathAt(int i){
        int[] f={0,19,32,49,66,79,99,119};
        int[] x={-70,72,-70,-92,72,48,48,48};
        int[] y={0,0,-12,-55,18,14,14,14};
        int j=1;while(f[j]<i)j++;
        double q=.5-.5*Math.Cos(Math.PI*(i-f[j-1])/(f[j]-f[j-1]));
        return new Point(640+(int)(x[j-1]*(1-q)+x[j]*q),360+(int)(y[j-1]*(1-q)+y[j]*q));
    }
    static Point Circuit(int i){
        if(i<120){Point p=PathAt(i);p.Y=360+(p.Y-360)/2;return p;}
        int[] f={120,177,223,246,268,292,302,330,340,360,374,449};
        int[] x={48,-15,-200,192,-175,5,5,5,5,5,72,72};
        int[] y={7,7,7,7,7,39,-53,-53,43,43,7,7};
        int j=1;while(i>f[j])j++;
        float q=(i-f[j-1])/(float)(f[j]-f[j-1]);
        return new Point(640+(int)Math.Round(x[j-1]+q*(x[j]-x[j-1])),360+(int)Math.Round(y[j-1]+q*(y[j]-y[j-1])));
    }
    internal static int Gaits(){
        string dir="Gaits-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1280,720));
        int[] skins={5,7,8,9,10};
        var modes=new Settings[5];var motions=new Motion[5];var renders=new Renderer[5];
        for(int j=0;j<5;j++){
            modes[j]=new Settings();modes[j].SelectSkin(skins[j]);
            motions[j]=new Motion();renders[j]=new Renderer();
        }
        try{
            using(var image=new Bitmap(1280,800))
            using(var g=Graphics.FromImage(image))
            using(var font=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var log=new StreamWriter(Path.Combine(dir,"report.txt"))){
                int steps=0,pairs=0,bounds=0,stop=0;
                for(int n=0;n<450;n++){
                    var p=Circuit(n);
                    bool day=n<200;
                    Brush text=day?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
                    g.Clear(day?Color.FromArgb(248,246,238):Color.FromArgb(29,34,51));
                    for(int j=0;j<5;j++){
                        var m=motions[j];
                        for(int k=0;k<2;k++){
                            m.Busy=n>=95 && n<116;
                            m.Step(desk,0,.88f,p,n==15,n==29,n==70?120:n==81?-120:0,1f/60,n==55);
                            m.Skin(modes[j],desk,1f/60);
                        }
                        var cable=new Cable(m,desk);var c=m.Cat;var rig=c.brush;
                        if(m.Tip!=p || m.Fox==null || cable.BarrelScale!=0 || !c.Vulpine)return 81;
                        if(j==0){
                            if(n>=120 && n<177 && rig.pace>18 && rig.pace<65)steps++;
                            if(n>=177 && n<223 && c.FoxTrot>.8f && ((rig.support[0]&&rig.support[3])||(rig.support[1]&&rig.support[2])))pairs++;
                            if(n>=223 && n<292 && rig.air>.1f)bounds++;
                            if(n>395 && rig.pace<2)stop++;
                            log.WriteLine("{0} {1} {2:F1} {3:F1} {4:F1} {5:F2} {6:F2}",n,c.PoseName,c.Position.X,c.Position.Y,rig.pace,c.lift,c.FoxTurn);
                        }
                        int x=j==0?0:640,y=j==0?0:(j-1)*200;
                        if(j==0){
                            g.DrawString("FOX   /   4×",font,text,20,16);
                            var save=g.Save();g.SetClip(new Rectangle(0,45,640,345));
                            g.TranslateTransform(320,249);g.ScaleTransform(4,4);
                            g.TranslateTransform(-c.Position.X,-c.Position.Y);
                            renders[j].Draw(g,m,cable,desk);g.Restore(save);
                            y=400;
                        }
                        g.DrawString(Settings.Names[skins[j]]+"   /   1:1",font,text,x+20,y+10);
                        var state=g.Save();
                        g.SetClip(new Rectangle(x,y+30,640,170));g.TranslateTransform(x-320,y-242);
                        renders[j].Draw(g,m,cable,desk);g.Restore(state);
                        if(j==0)g.DrawString(n<120?"0.3.29     /     FOX":n<177?"Шаг":n<223?"Рысь":n<292?"Галоп и разворот":n<330?"Прыжок вверх":n<360?"Прыжок вниз":"Остановка",font,text,20,645);
                    }
                    using(var pen=new Pen(Color.FromArgb(65,128,134,148))){
                        g.DrawLine(pen,640,0,640,800);
                        for(int j=1;j<=3;j++)g.DrawLine(pen,j==1?640:0,j*200,1280,j*200);
                    }
                    image.Save(Path.Combine(dir,"f"+n.ToString("000")+".png"),ImageFormat.Png);
                }
                log.WriteLine("walk={0} paired={1} suspension={2} stopped={3}",steps,pairs,bounds,stop);
                foreach(var m in motions){
                    var f=m.Cat.brush;
                    log.WriteLine("up={0} down={1} turns={2} landings={3} contacts={4} pounces={5}",f.up,f.down,f.turns,f.landings,f.tracks,m.Cat.Pounces);
                    if(f.up<1 || f.down<1 || f.landings<2 || f.turns<1 || f.tracks==0)return 82;
                }
                return steps*pairs*bounds*stop>0?0:83;
            }
        }finally{foreach(var r in renders)r.Dispose();}
    }
    internal static int Flames(){
        string dir="Flames-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1280,720));
        int[] ids={7,10,8,9};
        var renders=new Renderer[4];var motions=new Motion[4];var modes=new Settings[4];
        for(int j=0;j<4;j++){
            renders[j]=new Renderer();motions[j]=new Motion();modes[j]=new Settings();
            modes[j].SelectSkin(ids[j]);
            if(!modes[j].Fox || modes[j].Laser || modes[j].SkinId!=ids[j])return 61;
        }
        try{
            using(var image=new Bitmap(1280,800))
            using(var g=Graphics.FromImage(image))
            using(var label=new Font("Segoe UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var small=new Font("Segoe UI",14,GraphicsUnit.Pixel)){
                for(int n=0;n<240;n++){
                    int i=n%120;
                    var tip=PathAt(i);tip.Y=360+(tip.Y-360)/2;
                    bool day=n<120;
                    var ink=day?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
                    g.Clear(day?Color.FromArgb(248,246,238):Color.FromArgb(29,34,51));
                    for(int j=0;j<4;j++){
                        var m=motions[j];
                        for(int k=0;k<2;k++){
                            m.Busy=i>=95 && i<116;
                            m.Step(desk,0,.88f,tip,i==15,i==29,i==70?120:i==81?-120:0,1f/60,i==55);
                            m.Skin(modes[j],desk,1f/60);
                        }
                        var cable=new Cable(m,desk);
                        if(m.Tip!=tip || m.Fox==null || cable.BarrelScale!=0 || m.Fire!=ids[j]-6)return 62;
                        int x=(j%2)*640,y=(j/2)*400;
                        g.DrawString(Settings.Names[ids[j]],label,ink,x+24,y+12);
                        g.DrawString("2×",small,ink,x+580,y+14);
                        g.DrawString("1:1",small,ink,x+24,y+322);
                        for(int scale=2;scale>0;scale--){
                            var s=g.Save();
                            int top=scale==2?38:266;
                            g.SetClip(new Rectangle(x,y+top,640,scale==2?228:134));
                            g.TranslateTransform(x+320,y+(scale==2?178:345));
                            g.ScaleTransform(scale,scale);g.TranslateTransform(-640,-360);
                            renders[j].Draw(g,m,cable,desk);
                            g.Restore(s);
                        }
                    }
                    using(var pen=new Pen(Color.FromArgb(44,125,133,155))){
                        g.DrawLine(pen,640,0,640,800);g.DrawLine(pen,0,400,1280,400);
                        g.DrawLine(pen,0,266,1280,266);g.DrawLine(pen,0,666,1280,666);
                    }
                    image.Save(Path.Combine(dir,"f"+n.ToString("000")+".png"),ImageFormat.Png);
                }
            }
        }finally{foreach(var r in renders)r.Dispose();}
        return 0;
    }
    internal static int Run(){
        string dir="Show-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        var settings=new Settings();
        var desk=new Desktop(new Size(1280,720));
        var m=new Motion();
        int[] skins={0,5,7,8,9,1,2,0};
        using(var render=new Renderer())
        using(var img=new Bitmap(1280,720))
        using(var g=Graphics.FromImage(img))
        using(var font=new Font("Segoe UI",15,FontStyle.Bold))
        using(var log=new StreamWriter(Path.Combine(dir,"report.txt"))){
            foreach(int id in new[]{3,4,6,45}){settings.SelectSkin(id);if(settings.SkinId!=0)return 41;}
            int n=0;
            foreach(int id in skins){
                settings.SelectSkin(id);
                float max=0;int prints=0,flags=0;
                for(int i=0;i<120;i++){
                    var p=PathAt(i);
                    for(int j=0;j<2;j++){
                        m.Busy=i>=95 && i<116;
                        m.Step(desk,0,.88f,p,i==15,i==29,i==70?120:i==81?-120:0,1f/60,i==55);
                        m.Skin(settings,desk,1f/60);
                    }
                    var c=m.Cat;
                    if(c.leftPaw>.1f)flags|=1;if(c.rightPaw>.1f)flags|=2;
                    if(c.startle>.1f)flags|=4;if(c.scrollPose>.1f)flags|=8;if(c.scrollPose<-.1f)flags|=16;
                    var cable=new Cable(m,desk);
                    if(m.Tip!=p || (m.Fox!=null)!=settings.Fox || (cable.BarrelScale==0)!=settings.Fox || !cable.Bounds(m,desk.Bounds).Contains(p))return 42;
                    if(m.Fox!=null)prints=Math.Max(prints,m.Fox.Count);
                    var dark=Color.FromArgb(34,42,59);var white=Color.FromArgb(249,246,236);
                    bool light=i<60;
                    g.Clear(light?white:dark);
                    var state=g.Save();
                    g.SetClip(new Rectangle(0,0,1280,488));
                    g.TranslateTransform(640,277);g.ScaleTransform(4,4);g.TranslateTransform(-640,-360);
                    render.Draw(g,m,cable,desk);g.Restore(state);
                    using(var b=new SolidBrush(light?dark:white))g.FillRectangle(b,0,488,1280,232);
                    state=g.Save();
                    g.SetClip(new Rectangle(0,488,1280,232));g.TranslateTransform(0,247);
                    render.Draw(g,m,cable,desk);g.Restore(state);
                    g.DrawString(Settings.Names[id]+"    /    4×",font,light?Brushes.Black:Brushes.White,24,20);
                    g.DrawString("1:1",font,light?Brushes.White:Brushes.Black,24,505);
                    img.Save(Path.Combine(dir,"f"+(n++).ToString("000")+".png"),ImageFormat.Png);
                    max=Math.Max(max,c.Span);
                }
                log.WriteLine("{0} spanMax={1} flags={2} printsPeak={3}",Settings.Names[id],max,flags,prints);
                if(max>27 || flags!=31)return 43;
            }
            var dual=new Desktop(new[]{new Rectangle(0,0,1920,1080),new Rectangle(-1280,-100,1280,1024)},new[]{1.5f,1f});
            foreach(int id in skins){
                settings.SelectSkin(id);
                for(int i=0;i<100;i++){
                    Point p=new Point(6*Math.Abs(i-50)-150,360);
                    int screen=dual.Index(p);
                    m.Step(dual,screen,dual.ScaleAt(screen,88),p,false,false,0,1f/120);
                    m.Skin(settings,dual,1f/120);
                    var box=new Cable(m,dual).Bounds(m,dual.Bounds);
                    if(!box.Contains(p)||!box.Contains(Point.Round(m.Cat.Position))||m.Tip!=p)return 44;
                }
            }
            log.WriteLine("800 synthetic dual monitor steps OK");
        }
        return 0;
    }
}


