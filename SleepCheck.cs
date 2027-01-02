using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

internal static class SleepCheck {
    internal static int Run(){
        string dir="Sleep-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new Size(1280,720));
        int[] skins={5,7,8,9,10,0,1,2};
        var modes=new Settings[8];var motions=new Motion[8];var renders=new Renderer[8];
        int[] peak=new int[8],idle=new int[8],visible=new int[8],edges=new int[8];
        for(int j=0;j<8;j++){
            modes[j]=new Settings();modes[j].SelectSkin(skins[j]);
            motions[j]=new Motion();renders[j]=new Renderer();
        }
        try{
            using(var image=new Bitmap(1600,920))
            using(var g=Graphics.FromImage(image))
            using(var font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var log=new StreamWriter(Path.Combine(dir,"report.txt"))){
                log.AutoFlush=true;
                bool ok=Lease(log)&&StableHidden(log);log.WriteLine("guard "+ok);
                string file=Path.Combine(dir,"sample.pet");File.WriteAllText(file,"10,150,115,70,2");
                var a=new Settings();a.Preferences(file,false);
                if(a.SkinId!=10 || a.Height!=115 || a.Opacity!=70 || a.Dock!=Edge.Right)return 111;
                File.WriteAllText(file,"10,150,115,70,2,0");a=new Settings();a.Preferences(file,false);a.Preferences(file,true);
                if(File.ReadAllText(file).Split(',').Length!=5 || a.SkinId!=10 || a.CatPercent!=150)return 112;
                for(int n=0;n<204;n++){
                    var p=new Point(n<12?400+n*12:n<174?544:544+(n-173)*10,360);
                    bool day=n<124;
                    var text=day?Brushes.DarkSlateGray:Brushes.WhiteSmoke;
                    g.Clear(day?Color.FromArgb(248,246,238):Color.FromArgb(38,49,66));
                    for(int j=0;j<8;j++){
                        var m=motions[j];
                        if(m.Cat!=null && !m.Active && m.Cat.Rest==1 && m.Tip==p){
                            idle[j]++;m.Cat.Breathe(1f/30);
                        }else{
                            m.Step(desk,0,.88f,p,false,false,0,1f/30);
                            m.Skin(modes[j],desk,1f/30);
                        }
                        var cable=new Cable(m,desk);var c=m.Cat;
                        if(m.Tip!=p || (m.Fox!=null)!=(j<5) || (cable.BarrelScale==0)!=(j<5))return 113;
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
                        if(renders[j].SleepCount>0){
                            visible[j]++;peak[j]=Math.Max(peak[j],renders[j].SleepCount);
                            if(n>=174 || c.Rest<1 || !cable.Bounds(m,desk.Bounds).Contains(Rectangle.Ceiling(c.Letters)))ok=false;
                            var old=c.Position;
                            foreach(var corner in new[]{new PointF(24,28),new PointF(1256,28),new PointF(25,688),new PointF(1255,688)}){
                                c.Position=corner;
                                var st=g.Save();g.SetClip(Rectangle.Empty);
                                int count=c.DrawSleep(g,m,desk);g.Restore(st);
                                if(count>0 && new Cable(m,desk).Bounds(m,desk.Bounds).Contains(Rectangle.Ceiling(c.Letters)))edges[j]++;
                                else ok=false;
                            }
                            c.Position=old;
                        }
                    }
                    image.Save(Path.Combine(dir,"f"+n.ToString("000")+".png"),ImageFormat.Png);
                }
                for(int j=0;j<8;j++){
                    log.WriteLine("{0} framesWithZ={1} peak={2} idle={3} cornerSamples={4}",Settings.Names[skins[j]],visible[j],peak[j],idle[j],edges[j]);
                    ok &=visible[j]>40 && peak[j]==3 && idle[j]>0;
                }
                log.WriteLine("result "+ok);return ok?0:114;
            }
        }finally{foreach(var r in renders)r.Dispose();}
    }
    static bool StableHidden(StreamWriter log){
        using(var lease=new PointerGuard(true)){
            lease.Frame(true,true);
            if(!lease.WaitIdle()||lease.starts!=1)return false;
            for(int i=0;i<500;i++){
                lease.Frame(true,false);
                if(i%20==0)System.Threading.Thread.Sleep(65);
            }
            if(!lease.WaitIdle()||lease.starts!=1||lease.releases!=0||lease.fallback)return false;
            for(int i=0;i<100;i++){lease.Frame(false,false);lease.Frame(true,true);}
            if(!lease.WaitIdle()||lease.starts!=1||lease.releases!=1||!lease.dryRestored)return false;
            log.WriteLine("500 hidden cursor frames: 1 start, 0 releases; 100 invalid/valid pairs: 1 restore, no launch storm");
            return true;
        }
    }
    static bool Lease(StreamWriter log){
        using(var lease=new PointerGuard(true)){
            lease.injectFailure=true;lease.Arm();
            if(!lease.WaitIdle() || !lease.fallback)return false;
            lease.Arm();if(lease.starts!=0)return false;
            System.Threading.Thread.Sleep(1600);lease.Arm();
            if(!lease.WaitIdle()||lease.fallback)return false;
            for(int i=0;i<9;i++){System.Threading.Thread.Sleep(200);lease.Beat();if(!lease.WaitIdle()||lease.fallback)return false;}
            log.WriteLine("dry startup retry and 1800 ms heartbeat OK");
            var f=new FrameGuard();
            int exits=0;
            Action quit=delegate{exits++;};
            f.Tick(delegate{throw new IOException();},delegate{lease.Release();},quit);
            if(!lease.WaitIdle() || !lease.dryRestored || exits!=0)return false;
            lease.dryRestored=false;
            System.Threading.Thread.Sleep(1600);f.Tick(lease.Arm,delegate{exits++;},quit);
            if(!lease.WaitIdle() || lease.fallback || exits!=0 || !lease.SimulateStall())return false;
            log.WriteLine("dry frame failure, recovery, heartbeat timeout OK");
            for(int i=0;i<2;i++){
                lease.dryRestored=false;System.Threading.Thread.Sleep(1600);lease.Arm();
                if(!lease.WaitIdle()||lease.fallback)return false;
                if(i==0)lease.Release();else lease.Dispose();
                if(!lease.WaitIdle() || !lease.dryRestored)return false;
            }
            log.WriteLine("dry pause + exit OK. starts={0}, releases={1}",lease.starts,lease.releases);
            return lease.starts==4 && lease.releases==4;
        }
    }
}
