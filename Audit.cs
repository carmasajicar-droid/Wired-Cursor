using System.Runtime.InteropServices;
using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
internal static partial class Audit {
#if BASE
    static int Main(){using(var log=File.CreateText("before.txt")){Edges(log,true);Bench(log);}return 0;}
#endif
    static bool Edges(StreamWriter log,bool before){
        int failures=0,count=0;
        var d=new Desktop(new[]{new Rectangle(0,0,1920,1080),new Rectangle(-2560,-240,2560,1440)},new[]{1f,1.5f});
        using(var page=new Bitmap(1000,240))
        using(var g=Graphics.FromImage(page))
        using(var r=new Renderer()){
            g.Clear(Color.FromArgb(42,53,70));
            int j=0;
            foreach(int id in new[]{5,7,8,9,10}){
                var s=new Settings();s.SelectSkin(id);
                float worst=0;int fails=0;
                foreach(Point p in new[]{new Point(960,1079),new Point(960,1078),new Point(960,1077),new Point(0,1079),new Point(1919,1079),new Point(1919,0),new Point(-2559,-240),new Point(-1250,1199),new Point(-1,1199),new Point(-1,555),new Point(0,555)}){
                    var m=new Motion();int screen=d.Index(p);int hz=screen==0?144:60;
                    float max=0;
                    for(int i=0;i<6*hz;i++){
                        var pt=i<hz?new Point(960,520):p;int index=d.Index(pt);
                        m.Step(d,index,d.ScaleAt(index,88),pt,false,false,0,1f/hz);
                        var old=m.Cat==null?PointF.Empty:m.Cat.Position;
                        m.Skin(s,d,1f/hz);
                        if(i>0){
                            float dx=m.Cat.Position.X-old.X,dy=m.Cat.Position.Y-old.Y;
                            float dist=(float)Math.Sqrt(dx*dx+dy*dy);
                            if(dist>1200*1.5f*.88f*1.35f*Cat.SmokeScale/hz+.1f)max=Math.Max(max,dist);
                            if(i>=5*hz)max=Math.Max(max,dist);
                            if(j==0 && p.X==-2559 && i%hz==0)log.WriteLine("far corner t={0} pos={1} step={2:F2}",i/hz,m.Cat.Position,dist);
                        }
                        if(p.X==960 && p.Y==1079 && (i==4*hz || i==6*hz-1)){
                            int y=i==4*hz?0:120;var state=g.Save();
                            g.SetClip(new Rectangle(j*200,y,200,119));g.TranslateTransform(j*200+100-p.X,y+118-p.Y);
                            r.Draw(g,m,new Cable(m,d),d);g.Restore(state);
                        }
                    }
                    worst=Math.Max(worst,max);
                    if(max>1 || m.Cat.Rest<.95f || m.Tip!=p){fails++;if(j==0)log.WriteLine("fail {0} dy={1:F2} rest={2:F2}",p,max,m.Cat.Rest);}
                    count++;
                }
                log.WriteLine("skin {0} fails={1} worst settled step / discontinuity={2:F2}",id,fails,worst);failures+=fails;j++;
            }
            page.Save(before?"before.png":"after.png");
        }
        log.WriteLine("edge failures {0}/{1}",failures,count);return failures==0;
    }
    static void Bench(StreamWriter log){
        foreach(int width in new[]{1920,3840})foreach(int id in new[]{0,1,2}){
            var d=new Desktop(new Size(width,width*9/16));var m=new Motion();var s=new Settings();s.SelectSkin(id);
            using(var bmp=new Bitmap(width,width*9/16,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(bmp))
            using(var r=new Renderer())
            using(var proc=Process.GetCurrentProcess()){
                #if !BASE
                var damage=new Damage();
                #endif
                var watch=new Stopwatch();double[] times=new double[120];double clear=0;long sum=0;Rectangle peak=Rectangle.Empty;
                TimeSpan cpu=TimeSpan.Zero;
                for(int i=-12;i<120;i++){
                    if(i==0)cpu=proc.TotalProcessorTime;
                    watch.Restart();
                    Point pt=new Point(50+(int)(35*Math.Sin(.06*i)),48+(int)(30*Math.Cos(.06*i)));
                    m.Step(d,0,.88f,pt,false,false,0,1f/120);m.Skin(s,d,1f/120);
                    var c=new Cable(m,d);var box=c.Bounds(m,d.Bounds);
                    var stamp=watch.ElapsedTicks;
                    #if BASE
                    g.CompositingMode=CompositingMode.SourceCopy;
                    g.FillRectangle(Brushes.Transparent,0,0,box.Width,box.Height);
                    g.CompositingMode=CompositingMode.SourceOver;
                    #else
                    damage.Begin(g,box,m,c);
                    #endif
                    if(i>=0)clear+=(watch.ElapsedTicks-stamp)*1000.0/Stopwatch.Frequency;
                    g.TranslateTransform(-box.X,-box.Y);r.Draw(g,m,c,d);g.ResetTransform();g.ResetClip();g.Flush(FlushIntention.Sync);
                    if(i<0)continue;
                    times[i]=watch.Elapsed.TotalMilliseconds;sum+=box.Width*box.Height*4;
                    if(box.Width*box.Height>peak.Width*peak.Height)peak=box;
                }
                double used=(proc.TotalProcessorTime-cpu).TotalMilliseconds;
                Array.Sort(times);
                log.WriteLine("{0} {1} peak={2}x{3} meanBytes={4} p50/95/99={5:F2}/{6:F2}/{7:F2} cpuMs={8:F2} clearMs={9:F2}",width,id,peak.Width,peak.Height,sum/120,times[59],times[113],times[118],used/120,clear/120);
            }
        }
    }
}
#if !BASE
internal static partial class Audit {
    internal static int CheckEdges(){
        string path=Path.Combine(Environment.CurrentDirectory,"Edge-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
        Directory.CreateDirectory(path);Environment.CurrentDirectory=path;
        using(var log=File.CreateText("report.txt"))return Edges(log,false)?0:108;
    }
    internal static int Run(){
        string path=Path.Combine(Environment.CurrentDirectory,"Audit-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
        Directory.CreateDirectory(path);Environment.CurrentDirectory=path;
        using(var log=File.CreateText("report.txt")){
            log.AutoFlush=true;
            bool ok=Edges(log,false);
            var full=new Native.Rect{Left=-1920,Top=-200,Right=0,Bottom=880};
            var ordinary=new Native.Rect{Left=-1928,Top=-208,Right=8,Bottom=848};
            var maximized=new Native.Rect{Left=-1928,Top=-208,Right=8,Bottom=888};
            bool screens=!Native.Covers(ordinary,full,true,0xc00000) && !Native.Covers(maximized,full,true,0xc00000)
                && !Native.Covers(full,full,true,0xc00000) && Native.Covers(full,full,true,0) && Native.Covers(full,full,false,unchecked((int)0x80000000));
            log.WriteLine("synthetic fullscreen styles "+screens);ok &=screens;
            var a=new Settings();File.WriteAllText("old.pet","5,175");a.Preferences("old.pet",false);
            bool prefs=a.Fox && a.CatPercent==175 && a.Height==88;
            a.Height=115;a.Opacity=70;a.Dock=Edge.Left;a.Preferences("new.pet",true);
            var b=new Settings();b.Preferences("new.pet",false);b.SelectSkin(2);
            prefs &=b.CatPercent==175 && b.Height==115 && b.Opacity==70 && b.Dock==Edge.Left && Math.Abs(b.Alpha-178.5)<=.5;
            log.WriteLine("legacy and restart "+prefs);ok &=prefs;
            int crashes=0,exits=0,slot=0;var guard=new FrameGuard();
            Action fail=delegate {throw new InvalidOperationException();};
            Action<Exception> recover=delegate {crashes++;};
            Action quit=delegate {exits++;};
            guard.Tick(fail,recover,quit);guard.Tick(delegate{},recover,quit);
            for(int i=0;i<9;i++)guard.Tick(fail,recover,quit);
            bool retries=exits==0 && guard.Rate==1;
            guard.Tick(fail,recover,quit);
            retries &= exits==1 && crashes==11 && Pulse.Reserve(ref slot);
            for(int i=0;i<1000;i++)retries &= !Pulse.Reserve(ref slot);
            log.WriteLine("bounded failures and one pending slot "+retries);ok &=retries;
            Bench(log);
            bool same=Compare();log.WriteLine("incremental/full pixel match "+same);
            return ok && same?0:108;
        }
    }
    internal static int CheckDamage(){
        using(var log=File.CreateText("damage-0333.txt")){
            Bench(log);
            bool same=Compare();log.WriteLine("mixed clear pixel match "+same);return same?0:108;
        }
    }
    static bool Compare(){
        var damage=new Damage();var desktop=new Desktop(new Size(2560,1440));var s=new Settings();var m=new Motion();
        using(var a=new Bitmap(2560,1440,PixelFormat.Format32bppPArgb))
        using(var b=new Bitmap(2560,1440,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(a))using(var h=Graphics.FromImage(b))
        using(var renderer=new Renderer()){
            int[] p=new int[2560*1440],q=new int[p.Length];
            for(int i=0;i<30;i++){
                s.SelectSkin((i/5)%3);s.Dock=(Edge)(i%4);
                Point pos=new Point(i*823%2560,i*347%1440);
                m.Step(desktop,0,.88f,pos,false,false,0,.016f);m.Skin(s,desktop,.016f);
                var c=new Cable(m,desktop,s.Dock);var box=c.Bounds(m,desktop.Bounds);
                damage.Begin(g,box,m,c);
                h.Clear(Color.Transparent);h.SetClip(new Rectangle(Point.Empty,box.Size));
                foreach(var canvas in new[]{g,h}){
                    canvas.TranslateTransform(-box.X,-box.Y);renderer.Draw(canvas,m,c,desktop);
                    canvas.ResetTransform();canvas.ResetClip();canvas.Flush(FlushIntention.Sync);
                }
                foreach(var bmp in new[]{a,b}){
                    var data=bmp.LockBits(new Rectangle(0,0,2560,1440),ImageLockMode.ReadOnly,bmp.PixelFormat);
                    Marshal.Copy(data.Scan0,bmp==a?p:q,0,p.Length);bmp.UnlockBits(data);
                }
                for(int j=0;j<p.Length;j++)if(p[j]!=q[j])return false;
            }
        }
        return true;
    }
}
#endif



