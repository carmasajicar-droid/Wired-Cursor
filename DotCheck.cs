using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

internal static class DotCheck {
    const int W=640,H=300;
    static void Check(bool good,string message){
        if(!good)throw new InvalidOperationException(message);
    }
    static void Prefs(string file){
        foreach(var old in new[]{"2,150","2,150,115,70,3","2,150,115,70,3,0","2,150,115,70,3,1"}){
            File.WriteAllText(file,old);
            var s=new Settings();s.Preferences(file,false);
            Check(!s.DotOnly && s.Spirit && s.CatPercent==150,"legacy");
        }
        var a=new Settings();a.Preferences(file,false);a.DotOnly=true;
        foreach(int id in new[]{5,7,8,9,10,1,0,2}){
            a.SelectSkin(id);a.Preferences(file,true);
            a=new Settings();a.Preferences(file,false);
            Check(a.DotOnly && a.SkinId==id && a.Height==115 && a.Dock==Edge.Top && a.Opacity==70 && a.Laser==(id<3),"restore");
        }
        a.DotOnly=false;a.Preferences(file,true);
        a=new Settings();a.Preferences(file,false);Check(!a.DotOnly,"off");
    }
    static void Pixels(Bitmap img,int[] data){
        var bits=img.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,img.PixelFormat);
        try{Marshal.Copy(bits.Scan0,data,0,data.Length);}finally{img.UnlockBits(bits);}
    }
    internal static int Run(){
        string dir="Dot-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff");Directory.CreateDirectory(dir);
        using(var log=File.CreateText(Path.Combine(dir,"report.txt")))
        try{
            log.AutoFlush=true;
            Prefs(Path.Combine(dir,"sample.pet"));log.WriteLine("legacy 2/5/6, roundtrip 7 and skin switching PASS");
            using(var lease=new PointerGuard(true)){
                lease.Frame(true,true);Check(lease.WaitIdle() && lease.starts==1 && !lease.fallback,"dry startup");
                for(int i=0;i<10;i++){Thread.Sleep(190);lease.Frame(true,false);}
                Check(lease.WaitIdle() && lease.releases==0 && !lease.fallback,"dry heartbeat");
                lease.Frame(false,false);Check(lease.WaitIdle() && lease.dryRestored,"dry release");
                log.WriteLine("dry guard PASS");
            }
            int[] ids={0,1,2,5,7,8,9,10};
            var s=new Settings[8];var m=new Motion[8];var r=new Renderer[8];
            int[] slept=new int[8],click=new int[8],pairs=new int[8];
            var left=new int[W*H];var right=new int[W*H];var check=new int[W*H];
            var damage=new Damage();
            for(int j=0;j<8;j++){s[j]=new Settings();s[j].SelectSkin(ids[j]);m[j]=new Motion();r[j]=new Renderer();}
            using(var frame=new Bitmap(2*W,3*H))
            using(var page=Graphics.FromImage(frame))
            using(var font=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var tile=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(tile))
            try{
                var bounds=new Rectangle(0,0,W,H);
                var day=new Desktop(new[]{bounds},new[]{1f});
                var night=new Desktop(new[]{bounds},new[]{1.5f});
                for(int n=0;n<180;n++){
                    bool dark=n>=76;var desk=dark?night:day;
                    page.Clear(dark?Color.FromArgb(34,46,65):Color.FromArgb(249,246,238));
                    int x=n<45?116+3*n:n<150?251:251-4*(n-150);
                    Point p=new Point(x,129+(n<45?(int)(22*Math.Sin(n*.13)):0));
                    for(int j=0;j<8;j++){
                        var a=m[j];var opt=s[j];var render=r[j];
                        opt.DotOnly=true;
                        if(n==75)opt.Spot.Set(3,2,2,3);
                        if(n==155)opt.Spot.Set(0,1,0,0);
                        a.Step(desk,0,desk.ScaleAt(0,88),p,n==18,n==38,0,1f/30,n==49);
                        a.Skin(opt,desk,1f/30);
                        bool cat=j<3;
                        Check(a.DotOnly==cat && opt.Laser==cat && a.Tip==p,"mode");
                        if(a.Cat.leftPaw>.1f)click[j]|=1;
                        if(a.Cat.rightPaw>.1f)click[j]|=2;
                        if(a.Cat.startle>.1f)click[j]|=4;
                        if(!cat && n%5!=0)continue;
                        var cable=new Cable(a,desk);
                        Check(cable.Bounds(a,desk.Bounds).Contains(p),"bounds");
                        // Freeze one exact pose, including any procedural effects.
                        for(int pass=0;pass<3;pass++){
                            a.DotOnly=pass!=0 && cat;
                            var ray=pass==2?new Cable(a,desk,Edge.Left):cable;
                            damage.Begin(g,bounds,a,ray);
                            render.Draw(g,a,ray,desk);g.ResetClip();g.Flush();
                            Pixels(tile,pass==0?left:pass==1?right:check);
                            if(cat && pass<2){
                                page.DrawImageUnscaled(tile,pass*W,j*H);
                                page.DrawString(Settings.Names[j]+(pass==0?"    /    С указкой":"    /    Только точка"),font,
                                    dark?Brushes.WhiteSmoke:Brushes.DarkSlateGray,pass*W+18,j*H+14);
                            }
                        }
                        if(render.SleepCount>0)slept[j]++;
                        int diff=0,stale=0;
                        for(int i=0;i<right.Length;i++){
                            if(left[i]!=right[i])diff++;
                            if(right[i]!=check[i])throw new Exception("dock "+j+" "+n);
                            if(cat && i%W>=415 && ((uint)right[i]>>24)>0)stale++;
                        }
                        int center=p.Y*W+p.X;
                        Check(((uint)right[center]>>24)>100,"hotspot "+j+" "+n);
                        Check(cat?diff>100 && stale==0:diff==0,"pixels "+j+" "+n+" diff="+diff+" stale="+stale);
                        pairs[j]++;
                    }
                    page.DrawLine(Pens.SlateGray,W,0,W,H*3);
                    page.DrawLine(Pens.SlateGray,0,H,W*2,H);page.DrawLine(Pens.SlateGray,0,H*2,W*2,H*2);
                    frame.Save(Path.Combine(dir,"f"+n.ToString("000")+".png"),ImageFormat.Png);
                }
                for(int j=0;j<8;j++){
                    log.WriteLine("{0} pairs={1} sleep={2} gestures={3}",Settings.Names[ids[j]],pairs[j],slept[j],click[j]);
                    Check(slept[j]>0 && click[j]==7,"sleep/gestures "+j);
                }
            }finally{foreach(var renderer in r)renderer.Dispose();}
            log.WriteLine("PASS");return 0;
        }catch(Exception e){log.WriteLine(e);return 126;}
    }
}
