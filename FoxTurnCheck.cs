using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

internal static partial class Showcase {
    internal static int FoxTurnCheck(){
        string dir="Turn-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff");
        Directory.CreateDirectory(dir);
        var desk=new Desktop(new[]{new Rectangle(0,0,2560,1440),new Rectangle(-1920,180,1920,1080)},new[]{1.5f,1f});
        int[] skins={5,7,8,9,10};
        bool ok=true;
        using(var log=new StreamWriter(Path.Combine(dir,"report.txt")))
        using(var mask=new Bitmap(256,416,PixelFormat.Format32bppPArgb))
        using(var mg=Graphics.FromImage(mask))
        using(var img=new Bitmap(1200,320))
        using(var g=Graphics.FromImage(img))
        using(var font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel)){
            mg.SmoothingMode=SmoothingMode.AntiAlias;
            int[] pixels=new int[256*416];
            var renders=new Renderer[5];var motions=new Motion[5];var modes=new Settings[5];
            int[] spikes=new int[5],extent=new int[5],runs=new int[5];
            for(int j=0;j<5;j++){
                renders[j]=new Renderer();motions[j]=new Motion();modes[j]=new Settings();modes[j].SelectSkin(skins[j]);
            }
            try{
                for(int n=0;n<600;n++){
                    int x=n<330?900+(int)(6*Math.Sin(n*.124)):n<410?900-(n-330)*19:n<510?-620+(int)(11*Math.Sin(n*.25)):-620+(n-510)*18;
                    int y=n<330 || (n>=410 && n<510)?720+(int)(440*Math.Sin(n*(n<330?.113:.21))):720;
                    var point=new Point(x,y);int screen=desk.Index(point);
                    float dt=screen==0?1f/144:1f/60;
                    g.Clear(Color.FromArgb(36,47,63));
                    for(int j=0;j<5;j++){
                        var m=motions[j];var settings=modes[j];
                        m.Step(desk,screen,desk.ScaleAt(screen,88),point,false,false,0,dt);
                        m.Skin(settings,desk,dt);
                        var c=m.Cat;var cable=new Cable(m,desk);
                        if(m.Tip!=point || m.Fox==null || cable.BarrelScale!=0 || !cable.Bounds(m,desk.Bounds).Contains(point))return 101;
                        if(c.brush.gather>.4f || c.brush.extend>.4f)runs[j]++;
                        var state=g.Save();
                        g.SetClip(new Rectangle(j*240,28,240,290));
                        g.TranslateTransform(j*240+120-c.Position.X,167-c.Position.Y);
                        renders[j].Draw(g,m,cable,desk);g.Restore(state);
                        g.DrawString(Settings.Names[skins[j]],font,Brushes.White,j*240+12,8);
                        // Raw pre-material pose, same scale as the fire emitter but
                        // oversize surface so even out-of-atlas spikes are measurable.
                        mg.Clear(Color.Transparent);c.Pose(mg,128,208,2/Cat.SmokeScale,false);
                        mg.Flush();
                        var bits=mask.LockBits(new Rectangle(0,0,256,416),ImageLockMode.ReadOnly,mask.PixelFormat);
                        Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);mask.UnlockBits(bits);
                        int top=0,bot=pixels.Length-1;
                        while(top<=bot && ((uint)pixels[top]>>24)<90)top++;
                        while(bot>=top && ((uint)pixels[bot]>>24)<90)bot--;
                        int height=bot/256-top/256+1;
                        if(height>150 || bot<top){
                            if(spikes[j]++==0)mask.Save(Path.Combine(dir,"spike"+j+"-"+n+".png"));
                        }
                        extent[j]=Math.Max(extent[j],height);
                    }
                    if(n%3==0)img.Save(Path.Combine(dir,"f"+(n/3).ToString("000")+".png"),ImageFormat.Png);
                }
                for(int j=0;j<5;j++){
                    var b=motions[j].Cat.brush;
                    log.WriteLine("{0}: frames=600 spikes={1} maxHeight2x={2} up/down={3}/{4} gallop={5} turns={6}",Settings.Names[skins[j]],spikes[j],extent[j],b.up,b.down,runs[j],b.turns);
                    ok &= spikes[j]==0 && b.up*b.down*runs[j]>0;
                }
            }finally{foreach(var r in renders)r.Dispose();}
        }
        return ok?0:102;
    }
}
