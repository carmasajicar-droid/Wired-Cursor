using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

// Explicit offline entry point. No windows, desktop capture or input APIs.
static class Studio {
    static readonly int[] time={0,20,56,70,78,112,128,150,185,275,296,319,333,360,382,420};
    static readonly int[] x={-121,-121,136,136,124,124,115,115,-90,-90,-39,33,117,117,-98,-98};
    static readonly int[] y={949,949,949,949,850,850,959,959,952,952,952,949,855,855,922,922};
    static Point Tip(int i) {
        int j=1;while(time[j]<i) j++;
        double q=.5-.5*Math.Cos(Math.PI*(i-time[j-1])/(time[j]-time[j-1]));
        return new Point((int)Math.Round(x[j-1]*(1-q)+x[j]*q),(int)Math.Round(y[j-1]*(1-q)+y[j]*q));
    }
    static void Label(Graphics g,string value,int px,int lx,int ly,Color color) {
        using(var f=new Font("Segoe UI",px,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color)) g.DrawString(value,f,b,lx,ly);
    }
    // Build an actual index of the preceding frames, one image per update.
    // The operation owns the wait signal and clears it after writing the PNG.
    sealed class IndexJob : IDisposable {
        readonly Bitmap image=new Bitmap(1600,810);
        readonly Graphics canvas;
        readonly string dir;
        internal int count;
        internal bool Done;
        internal IndexJob(string dir) {this.dir=dir;canvas=Graphics.FromImage(image);}
        internal void Advance() {
            if(Done)return;
            using(var src=Image.FromFile(Path.Combine(dir,"f"+(count*2).ToString("000")+".png")))
                canvas.DrawImage(src,new Rectangle(count%10*160,count/10*90,160,90));
            if(++count==90) {
                canvas.Flush();
                image.Save(Path.Combine(dir,"index.png"),ImageFormat.Png);
                Done=true;
            }
        }
        public void Dispose() {canvas.Dispose();image.Dispose();}
    }
    internal static int Export() {
        string folder="BlackSmoke-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        if(Directory.Exists(folder)) return 4;
        Directory.CreateDirectory(folder);
        var desk=new Desktop(new[]{new Rectangle(0,0,1920,1080),new Rectangle(-1920,-120,1920,1200)},new[]{1f,1.25f});
        var settings=new Settings();
        var m=new Motion();
        int screens=0,hidden=0,back=0,front=0,sleep=0,wake=0;
        var paper=Color.FromArgb(245,242,234);var slate=Color.FromArgb(60,73,93);
        using(var job=new IndexJob(folder))
        using(var render=new Renderer())
        using(var frame=new Bitmap(1920,1080,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(frame))
        using(var page=new Bitmap(1320,640))
        using(var h=Graphics.FromImage(page))
        using(var log=new StreamWriter(Path.Combine(folder,"study.txt"))) {
            int[] pick={17,62,208,253,352,475};
            for(int i=0;i<510;i++) {
                if(i==55 || i==305)settings.Spot.Set(2,2,2,3);
                if(i==145 || i==232)settings.Spot.Set(3,1,1,1);
                if(i==357)settings.Spot.Set(0,4,0,0);
                if(i==388)settings.Spot.Set(1,0,1,2);
                if(i==55 || i==388) {
                    var path=Path.Combine(folder,"sample.laser");
                    var copy=new Laser();
                    if(!settings.Spot.Save(path) || !copy.Load(path) || copy.Code!=settings.Spot.Code)return 11;
                    log.WriteLine("Saved and reloaded "+copy.Code);
                }
                if(i==214) settings.CatPercent=100;
                if(i==235) settings.CatPercent=150;
                if(i==258) settings.CatPercent=135;
                Point tip=Tip(Math.Min(i,420));
                if(i>=186) job.Advance();
                m.Busy=job.count>0 && !job.Done;
                int flags=i>=192 && i<270?i%2:1;
                int index=desk.ActiveScreen(tip,flags,false);
                if(index<0) return 5;
                screens|=1<<index;if(flags==0) hidden++;
                bool leftDown=i==17 || i==18 || i==148 || i==149 || i==470 || i==471;
                bool rightDown=i==62 || i==63 || i==350 || i==351 || i==488 || i==489;
                bool click=leftDown || rightDown;
                if(m.Busy || i==0 || tip!=m.Tip || m.Active || click) {
                    for(int j=0;j<2;j++) {
                        m.Step(desk,index,desk.ScaleAt(index,settings.Height),tip,leftDown,rightDown,0,1f/60);
                        m.Skin(settings,desk,1f/60);
                    }
                } else if(i%3==0) m.Cat.Breathe(.1f);
                var c=m.Cat;
                if(click) {
                    log.WriteLine("Button {0}, frame {1}, lift={2}, rest={3}",leftDown?"L":"R",i,c.lift,c.Rest);
                    if(c.lift!=0 || c.startle!=0)return 12;
                }
                var cable=new Cable(m,desk,settings.Dock);
                if(m.Tip!=tip || c==null || desk.Index(Point.Round(c.Position))<0 ||
                    cable.Anchor.X!=1382 || cable.Anchor.Y!=1080) return 6;
                if(c.lift>.7f)back++;if(c.toward>.5f)front++;
                if(c.Rest==1)sleep++;if(c.Stretch>.7f)wake++;
                bool dark=i>=231;
                if((i==232 || i==255 || i==273) && Math.Abs(m.CatFactor-settings.CatPercent*.01f)>.01f)return 10;
                if(c.waiting && !m.Busy) return 8;
                if(i==207 && (!c.waiting || c.seat<.9f))return 9;
                Color bg=dark?slate:paper,fg=dark?paper:slate;
                g.Clear(bg);
                var state=g.Save();
                g.SetClip(new Rectangle(0,0,1920,790));
                g.TranslateTransform(960,408);g.ScaleTransform(4,4);g.TranslateTransform(0,-900);
                render.Draw(g,m,cable,desk);
                g.Restore(state);
                Label(g,"BLACK SMOKE     /     4×     /     "+settings.CatPercent+" %",22,46,36,fg);
                if((i>=17 && i<31) || (i>=148 && i<161) || (i>=470 && i<484))Label(g,"ЛКМ",24,46,74,fg);
                if((i>=62 && i<76) || (i>=350 && i<364) || (i>=488 && i<502))Label(g,"ПКМ",24,46,74,fg);
                Label(g,"Ø "+settings.Spot.Diameter+" px",20,1770,36,fg);
                if(m.Busy) Label(g,"Сборка листа миниатюр     "+job.count+" / 90",21,46,74,fg);
                state=g.Save();
                using(var brush=new SolidBrush(fg))g.FillRectangle(brush,0,790,1920,290);
                g.SetClip(new Rectangle(0,790,1920,290));g.TranslateTransform(312,0);
                render.Draw(g,m,cable,desk);
                g.Restore(state);
                Label(g,"1:1",19,46,809,bg);
                g.Flush();
                Color pixel=frame.GetPixel(960+4*tip.X,408+4*(tip.Y-900));
                if(Math.Max(pixel.R,Math.Max(pixel.G,pixel.B))<155)return 13;
                frame.Save(Path.Combine(folder,"f"+i.ToString("000")+".png"),ImageFormat.Png);
                log.WriteLine("{0} x={1:F1} y={2:F1} back={3:F2} front={4:F2} lift={5:F2} rest={6:F2} stretch={7:F2} index={8} wait={9} seat={10:F2}",i,c.Position.X,c.Position.Y,c.back,c.toward,c.lift,c.Rest,c.Stretch,job.count,c.waiting,c.seat);
                int n=Array.IndexOf(pick,i);
                if(n<0)continue;
                int left=n%3*440,top=n/3*320;
                var save=h.Save();
                var rect=new Rectangle(left,top,440,320);
                h.SetClip(rect);
                using(var b=new SolidBrush(n<3?paper:slate))h.FillRectangle(b,rect);
                h.TranslateTransform(left+220,top+(n==4?230:198));
                h.ScaleTransform(4,4);
                h.TranslateTransform(-c.Position.X,-c.Position.Y);
                render.Draw(h,m,cable,desk);h.Restore(save);
            }
            page.Save(Path.Combine(folder,"poses.png"),ImageFormat.Png);
            log.WriteLine("Displays mask={0}, flags0={1}, rear leap={2}, frontal={3}, sleep={4}, stretch={5}",screens,hidden,back,front,sleep,wake);
        }
        return screens==3 && hidden>0 && back>0 && front>0 && sleep>0 && !m.Busy?0:7;
    }
    internal static int Gestures() {
        string dir="Gestures-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new[]{new Rectangle(0,0,1920,1080),new Rectangle(-1920,-120,1920,1200)},new[]{1f,1.25f});
        var settings=new Settings();
        var m=new Motion();
        string[] names={"ЛКМ    /    левая лапа","ПКМ    /    правая лапа","СКМ    /    испуг","Колесо вверх","Колесо вниз"};
        var cream=Color.FromArgb(245,242,235);var night=Color.FromArgb(49,62,81);
        using(var render=new Renderer())
        using(var frame=new Bitmap(1920,1080))
        using(var g=Graphics.FromImage(frame))
        using(var page=new Bitmap(1600,540))
        using(var h=Graphics.FromImage(page))
        using(var log=new StreamWriter(Path.Combine(dir,"study.txt"))) {
            int checkedPoses=0;
            for(int i=0;i<420;i++) {
                int t=i%210,mode=(t-42)/33,phase=(t-42)%33;
                bool dark=i>=210;
                double u=Math.Min(1,t/25.0);
                int x=(int)Math.Round(-95*Math.Cos(u*Math.PI))*(dark?-1:1);
                var tip=new Point(x,900);
                int screen=desk.Index(tip);
                bool down=t>=42 && mode<5 && phase<3;
                for(int j=0;j<2;j++) {
                    int scroll=down && phase==0 && j==0?(mode==3?120:mode==4?-120:0):0;
                    m.Step(desk,screen,desk.ScaleAt(screen,88),tip,down && mode==0,down && mode==1,scroll,1f/60,down && mode==2);
                    m.Skin(settings,desk,1f/60);
                }
                var c=m.Cat;
                var cable=new Cable(m,desk);
                if(m.Tip!=tip || c.lift>0 || mode!=2 && c.startle>0)return 15;
                Color bg=dark?night:cream,fg=dark?cream:night;
                g.Clear(bg);
                var save=g.Save();
                g.SetClip(new Rectangle(0,0,1920,800));
                g.TranslateTransform(960,468);g.ScaleTransform(6,6);g.TranslateTransform(0,-900);
                render.Draw(g,m,cable,desk);
                g.Restore(save);
                Label(g,t>=42 && mode<5?names[mode]:"Black Smoke",30,52,40,fg);
                Label(g,"6×",22,1810,44,fg);
                save=g.Save();
                using(var brush=new SolidBrush(fg))g.FillRectangle(brush,0,800,1920,280);
                g.SetClip(new Rectangle(0,800,1920,280));g.TranslateTransform(310,0);
                render.Draw(g,m,cable,desk);
                g.Restore(save);
                Label(g,"1:1",20,52,818,bg);
                frame.Save(Path.Combine(dir,"f"+i.ToString("000")+".png"),ImageFormat.Png);
                if(t<42 || mode>=5)continue;
                if(phase==30 && (c.leftPaw+c.rightPaw+c.startle+Math.Abs(c.scrollPose))>.02f)return 16;
                if(phase!=5)continue;
                float[] poses={c.leftPaw,c.rightPaw,c.startle,c.scrollPose,-c.scrollPose};
                log.WriteLine("frame {0} L={1:F2} R={2:F2} jump={3:F2} scroll={4:F2}",i,c.leftPaw,c.rightPaw,c.startle,c.scrollPose);
                if(poses[mode]<.78f || mode==0 && c.rightPaw!=0 || mode==1 && c.leftPaw!=0)return 17;
                checkedPoses++;
                int left=320*mode,top=dark?270:0;
                var rect=new Rectangle(left,top,320,270);
                save=h.Save();h.SetClip(rect);
                using(var brush=new SolidBrush(bg))h.FillRectangle(brush,rect);
                h.TranslateTransform(left+160,top+(mode==2?215:173));float zoom=mode==2?2.75f:3.6f;h.ScaleTransform(zoom,zoom);
                h.TranslateTransform(-c.Position.X,-c.Position.Y);render.Draw(h,m,cable,desk);
                h.Restore(save);
                Label(h,names[mode],15,left+12,top+8,fg);
            }
            page.Save(Path.Combine(dir,"poses.png"),ImageFormat.Png);
            return checkedPoses==10?0:18;
        }
    }
    static bool Fits(Desktop desk,Motion m,Cable cable) {
        float pad=cable.BarrelScale*9;
        var bounds=cable.Bounds(m,desk.Bounds);
        foreach(var p in new[]{cable.Rear,cable.Nozzle})
            foreach(var r in new[]{desk.Work[0],bounds})
                if(p.X-pad<r.Left || p.Y-pad<r.Top || p.X+pad>r.Right || p.Y+pad>r.Bottom)return false;
        float dx=cable.Nozzle.X-cable.Rear.X,dy=cable.Nozzle.Y-cable.Rear.Y;
        float vx=m.Tip.X-cable.Nozzle.X,vy=m.Tip.Y-cable.Nozzle.Y;
        return dx*vx+dy*vy>0 && Math.Abs(dx*vy-dy*vx)<1;
    }
    // Inspect the final 1:1 composite, excluding the kitten and nozzle.
    static int[] Observe(Bitmap frame,Color bg,Motion m,Cable cable) {
        float dx=cable.Nozzle.X-m.Tip.X,dy=cable.Nozzle.Y-m.Tip.Y;
        int n=(int)Math.Sqrt(dx*dx+dy*dy),clear=0,lit=0,clouds=0,voids=0;
        int gap=0,bright=0;
        for(int i=140;i<n-24;i+=3) {
            int x=300+m.Tip.X+(int)Math.Round(dx*i/n);
            int y=m.Tip.Y+(int)Math.Round(dy*i/n);
            int delta=0;
            for(int j=-4;j<=4;j++) {
                Color p=frame.GetPixel(x,y+j);
                delta=Math.Max(delta,Math.Max(Math.Abs(p.R-bg.R),Math.Abs(p.G-bg.G)));
            }
            if(delta==0) {clear++;if(++gap==8)voids++;}else gap=0;
            // Keep the 0.3.17 contrast criterion (12 at peak alpha 96)
            // after the 75% reduction in beam power. Gap detection stays exact.
            const int minDelta=12*24/96;
            if(delta>=minDelta) {lit++;if(++bright==6)clouds++;}else bright=0;
        }
        return new[]{clear,lit,voids,clouds};
    }
    internal static int Optics() {
        string dir="Optics-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        Directory.CreateDirectory(dir);
        var screens=new[]{new Rectangle(0,0,1920,1080),new Rectangle(-1920,-120,1920,1200)};
        var settings=new Settings();
        using(var log=new StreamWriter(Path.Combine(dir,"study.txt")))
        using(var render=new Renderer())
        using(var frame=new Bitmap(1920,1080))
        using(var g=Graphics.FromImage(frame)) {
            int samples=0;
            foreach(float dpi in new[]{1f,1.25f,1.5f,2f})
            foreach(Edge panel in Enum.GetValues(typeof(Edge))) {
                int bar=(int)(48*dpi);
                var work=Rectangle.FromLTRB(panel==Edge.Left?bar:0,panel==Edge.Top?bar:0,
                    panel==Edge.Right?1920-bar:1920,panel==Edge.Bottom?1080-bar:1080);
                var d=new Desktop(screens,new[]{dpi,1.25f},new[]{work,screens[1]});
                var probe=new Motion{Cat=new Cat(),MountScale=d.ScaleAt(0,88),Scale=1.1f};
                foreach(Edge edge in Enum.GetValues(typeof(Edge))) {
                    var anchor=new Cable(probe,d,edge).Anchor;
                    for(int i=-190;i<=190;i+=17)for(int j=-190;j<=190;j+=19) {
                        var pt=new Point((int)anchor.X+i,(int)anchor.Y+j);
                        if(d.Index(pt)<0)continue;
                        probe.Tip=pt;
                        if(!Fits(d,probe,new Cable(probe,d,edge))) {
                            log.WriteLine("FAIL {0} {1} {2} {3}",dpi,panel,edge,pt);return 20;
                        }
                        samples++;
                    }
                }
            }
            log.WriteLine("PASS {0} barrel bounds and axis checks",samples);
            var desk=new Desktop(screens,new[]{1f,1.25f},new[]{new Rectangle(0,0,1920,1032),screens[1]});
            var m=new Motion();
            int[] mixed={0,0};
            for(int i=0;i<270;i++) {
                double phase=i*Math.PI/67.5;
                Point tip=new Point((int)(135*Math.Sin(phase)),(int)(895+45*Math.Cos(phase)));
                int screen=desk.Index(tip);
                for(int j=0;j<2;j++) {
                    m.Step(desk,screen,desk.ScaleAt(screen,88),tip,false,false,0,1f/60);
                    m.Skin(settings,desk,1f/60);
                }
                var cable=new Cable(m,desk);
                if(!Fits(desk,m,cable) || m.Tip!=tip)return 21;
                Color bg=i<135?Color.White:Color.FromArgb(49,62,81);
                Color fg=i<135?Color.FromArgb(49,62,81):Color.White;
                g.Clear(bg);
                var state=g.Save();
                g.SetClip(new Rectangle(0,0,1920,774));g.TranslateTransform(960,418);
                g.ScaleTransform(4,4);g.TranslateTransform(0,-895);
                render.Draw(g,m,cable,desk);g.Restore(state);
                Label(g,"BLACK SMOKE    /    4×",23,42,38,fg);
                state=g.Save();
                g.SetClip(new Rectangle(0,774,1920,306));g.TranslateTransform(300,0);
                render.Draw(g,m,cable,desk);g.Restore(state);
                using(var brush=new SolidBrush(Color.FromArgb(35,fg)))g.FillRectangle(brush,0,774,1920,1);
                using(var brush=new SolidBrush(Color.FromArgb(26,fg)))g.FillRectangle(brush,0,1032,1920,48);
                Label(g,"1:1",18,36,793,fg);
                g.Flush();
                var result=Observe(frame,bg,m,cable);
                if(result[2]>=1 && result[3]>=2)mixed[i/135]++;
                if(i%15==0) log.WriteLine("Frame {0} clear={1} lit={2} gaps={3} pockets={4}",i,result[0],result[1],result[2],result[3]);
                Label(g,"Панель задач   ·   48 px",15,36,1046,fg);
                frame.Save(Path.Combine(dir,"f"+i.ToString("000")+".png"),ImageFormat.Png);
            }
            log.WriteLine("Concurrent gaps + multiple lit pockets, white={0}/135 dark={1}/135",mixed[0],mixed[1]);
            if(mixed[0]<90 || mixed[1]<90)return 22;
            log.WriteLine("270 frames. Both screens. 100% and 125%. White and dark.");
        }
        return 0;
    }
    static Point Trail(int i) {
        int[] f={0,65,86,111,125,133,164,173,205,216,224,232,240,248,256,264,315,346,363,383,405,429,462,485,509,554,570};
        int[] x={-121,4,183,-130,-130,-119,-119,-105,-105,-105,55,-110,55,-110,55,96,96,40,-112,116,132,-80,-66,100,132,132,132};
        int[] y={39,39,39,39,39,-68,-68,65,65,65,65,65,65,65,65,65,65,22,44,12,-36,-20,42,19,-34,-34,-34};
        int j=1;while(f[j]<i)j++;
        double q=.5-.5*Math.Cos(Math.PI*(i-f[j-1])/(f[j]-f[j-1]));
        return new Point(960+(int)Math.Round(x[j-1]*(1-q)+x[j]*q),900+(int)Math.Round(y[j-1]*(1-q)+y[j]*q));
    }
    internal static int Pets(bool angles,bool foxDemo,bool portrait) {
        string dir=portrait?"Vixen-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"):(angles?"Angles-":foxDemo?"Fox-":"Pets-")+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1920,1080));
        var settings=new Settings();
        var m=new Motion();
        var cream=Color.FromArgb(248,246,238);var night=Color.FromArgb(49,62,81);
        int walk=0,run=0,up=0,down=0,hunt=0,attack=0,pounces=0,prints=0;
        using(var render=new Renderer())
        using(var frame=new Bitmap(1920,1080))
        using(var g=Graphics.FromImage(frame))
        using(var log=new StreamWriter(Path.Combine(dir,"study.txt"))) {
            int leftViews=0,rightViews=0,gestures=0;
            if(foxDemo || portrait)settings.SelectSkin(5);
            int bows=0,sleep=0;
            for(int i=0;i<(portrait?285:angles?180:foxDemo?690:570);i++) {
                if(i==346 || i==(foxDemo?675:555)) {
                    settings.SelectSkin(i==346?5:0);
                    string file=Path.Combine(dir,"sample.pet");
                    settings.Preferences(file,true);
                    var copy=new Settings();copy.Preferences(file,false);
                    if(copy.SkinId!=settings.SkinId)return 25;
                }
                Point tip=Trail(Math.Min(i,570));
                if(portrait)tip=new Point(1090-(int)Math.Min(260,i*4.5)+Math.Max(0,Math.Min(230,(i-192)*14)),930);
                if(foxDemo && i>=632)tip.X-=Math.Min(182,(i-632)*7);
                if(angles) {
                    if(i==90)m=new Motion();
                    int sign=i<90?-1:1;
                    double t=Math.Min(1,Math.Max(0,(i%90-12)/19.0));
                    tip=new Point(960+sign*(int)(98*t-49),842+(int)(130*t));
                }
                for(int j=0;j<2;j++) {
                    m.Busy=(foxDemo && i>=490 && i<540) || (portrait && i>=242 && i<276);
                    m.Step(desk,0,.88f,tip,i==391 || i==392,i==463 || i==464,
                        portrait && i==71?-120:foxDemo && i==345?120:foxDemo && i==371?-120:0,1f/60,foxDemo && i==312);
                    m.Skin(settings,desk,1f/60);
                }
                var cable=new Cable(m,desk);
                string title;
                if(settings.Fox) {
                    if(m.Cat==null || m.Fox==null || m.Tip!=tip || m.Fox.Count>26 || settings.Laser)return 26;
                    if(m.Fox.Count>0)prints++;
                    var pet=m.Cat;
                    if(pet.scrollPose<-.7f)bows++;
                    if(pet.Rest>.95f)sleep++;
                    if(pet.leftPaw>.25f)gestures|=1;
                    if(pet.rightPaw>.25f)gestures|=2;
                    if(pet.startle>.25f)gestures|=4;
                    if(pet.scrollPose>.1f)gestures|=8;
                    if(pet.scrollPose<-.1f)gestures|=16;
                    if(pet.seat>.7f)gestures|=32;
                    if(pet.Rest>.95f && m.Fox.Count==0)gestures|=64;
                } else if(m.Fox!=null || m.Cat==null)return 28;
                {
                    var c=m.Cat;
                    if(angles && c.toward>.38f && Math.Abs(c.frontSide)>.3f) {
                        if(c.frontSide<0)leftViews++;else rightViews++;
                    }
                    if(i<65 && (settings.Fox?c.brush.tracks>0:c.Holds>0)) walk++;
                    if(c.gallop>.65f)run++;
                    if(c.lift>.6f) {if(c.attack)attack++;else if(c.descending)down++;else up++;}
                    if(c.hunt>.7f)hunt++;
                    pounces=Math.Max(pounces,c.Pounces);
                    title=c.attack?"Бросок":c.hunt>.2f?"Засада":c.lift>.01f?(c.descending?"Прыжок вниз":"Прыжок вверх"):
                        c.gallop>.4f?"Галоп":i<65?"Шаг":"Black Smoke";
                    if(settings.Fox)title="FOX  /  "+(m.Busy?"Ожидание":c.Rest>.4f?"Сон":title=="Black Smoke"?"Погоня":title);
                    log.WriteLine("{0} {1} x={2:F1} y={3:F1} gallop={4:F2} lift={5:F2} hunt={6:F2} holds={7} slip={8:F3}",i,title,c.Position.X,c.Position.Y,c.gallop,c.lift,c.hunt,c.Holds,c.Slip);
                }
                bool dark=i>=154 && i<346 || i>=440;
                if(portrait){dark=i>=108;title="FOX";} 
                if(angles){dark=i<90;title=dark?"По диагонали влево":"По диагонали вправо";night=Color.FromArgb(25,26,41);}
                Color bg=dark?night:cream,fg=dark?cream:night;
                g.Clear(bg);
                var state=g.Save();
                g.SetClip(new Rectangle(0,0,1920,820));
                g.TranslateTransform(960,445);g.ScaleTransform(4,4);g.TranslateTransform(-960,-900);
                render.Draw(g,m,cable,desk);g.Restore(state);
                Label(g,title,28,42,32,fg);Label(g,"4×",22,1820,40,fg);
                state=g.Save();
                using(var b=new SolidBrush(fg))g.FillRectangle(b,0,820,1920,260);
                g.SetClip(new Rectangle(0,820,1920,260));render.Draw(g,m,cable,desk);g.Restore(state);
                Label(g,"1:1",18,42,844,bg);
                frame.Save(Path.Combine(dir,"f"+i.ToString("000")+".png"),ImageFormat.Png);
            }
            if(portrait){log.WriteLine("bow={0} asleep={1} gallop={2}",bows,sleep,run);return bows>0 && sleep>0 && run>0?0:32;}
            if(angles) {
                log.WriteLine("left={0} right={1}",leftViews,rightViews);
                return leftViews>0 && rightViews>0?0:30;
            }
            log.WriteLine("walk={0} gallop={1} up={2} down={3} hunt={4} attack={5} pounces={6} prints={7} gestures={8}",walk,run,up,down,hunt,attack,pounces,prints,gestures);
            if(foxDemo && gestures!=127)return 31;
        }
        return walk>0 && run>0 && up>0 && down>0 && hunt>0 && attack>0 && pounces==1 && prints>0?0:29;
    }
}




