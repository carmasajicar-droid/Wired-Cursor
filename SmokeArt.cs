using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

// The rig supplies coverage, never the fog density. All interior pixels
// remain opaque. A reusable local tile bounds the work at every display DPI.
internal sealed partial class SmokeArt : IDisposable
{
    const int W=256,H=224,X=128,Y=148;
    readonly Bitmap tile=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
    readonly int[] source=new int[W*H],output=new int[W*H];
    readonly float[] field=new float[128*128];
    readonly Graphics mask;
    internal SmokeArt(bool spirit=false) {
        if(spirit) vapor=new Vapor();
        mask=Graphics.FromImage(tile);
        mask.SmoothingMode=SmoothingMode.AntiAlias;
        var rng=new Random(354);
        for(int i=0;i<field.Length;i++) field[i]=(float)rng.NextDouble()*2-1;
    }
    float Noise(float x,float y) {
        int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y);
        float a=x-ix,b=y-iy;
        a=a*a*(3-2*a);b=b*b*(3-2*b);
        int l=ix&127,r=(ix+1)&127,t=(iy&127)*128,d=((iy+1)&127)*128;
        return (field[t+l]*(1-a)+field[t+r]*a)*(1-b)+(field[d+l]*(1-a)+field[d+r]*a)*b;
    }
    int Alpha(int i) {return (int)((uint)source[i]>>24);}
    internal void Draw(Graphics g,Cat cat,float scale) {
        if(vapor!=null) {DrawSpirit(g,cat,scale);return;}
        mask.Clear(Color.Transparent);
        cat.Pose(mask,X,Y,2/Cat.SmokeScale,false);
        mask.Flush(FlushIntention.Sync);
        float time=(float)(cat.SmokeTime%128);
        var data=tile.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadWrite,tile.PixelFormat);
        try {
            Marshal.Copy(data.Scan0,source,0,source.Length);
            Array.Clear(output,0,output.Length);

            float drift=cat.Drift,twist=cat.Twist;
            for(int y=4;y<H-4;y++) for(int x=4;x<W-4;x++) {
                int i=y*W+x;
                int a=Alpha(i);
                if(a<24) continue;
                // Two drifting, warped noise domains form folded smoke ridges.
                float u=(x-X)*.043f,v=(y-Y)*.057f;
                float f=Noise(u+.25f*v,time+v*.74f);
                float h=Noise(v*.9f-u*.3f+17,u*.84f-time);
                float q=u+.95f*f+.36f*h+drift*v*.32f;
                float w=v+.84f*h-twist*f*.8f;
                float n=Noise(q+time,w)+.38f*Noise(w*2.15f+time,-q*2.2f)+
                    .16f*Noise(q*4.3f,w*4.3f-time);
                float ridge=1/(1+13*n*n);
                int nearby=Alpha(i-3)+Alpha(i+3)+Alpha(i-3*W)+Alpha(i+3*W);
                float edge=1-nearby/1020f;
                int baseTone=(source[i]&255)*255/a;
                int grey=(int)(18+62*ridge+18*f+14*h+edge*104+Math.Max(0,baseTone-26)*.55f);
                grey=Math.Max(15,Math.Min(168,grey));
                if(baseTone>105) grey=198;
                // Only antialias the outermost silhouette samples.
                a=a>=96?255:a*255/96;
                int r=grey*a/255,b=(grey+11)*a/255;
                output[i]=(a<<24)|(r<<16)|(((grey+5)*a/255)<<8)|b;
            }
            Marshal.Copy(output,0,data.Scan0,output.Length);
        } finally {tile.UnlockBits(data);}
        float k=scale*Cat.SmokeScale*.5f;
        float speed=cat.WakeStrength,dir=cat.WakeDirection;
        if(speed>.08f && Math.Abs(dir)>.65f) {
            var save=g.Save();
            g.TranslateTransform(cat.Position.X,cat.Position.Y);
            g.ScaleTransform(k*dir,k);
            using(var p=new Pen(Color.FromArgb((int)(49*speed),112,124,138),4)) {
                p.StartCap=p.EndCap=LineCap.Round;
                float curl=(float)Math.Sin(time*4)*4;
                g.DrawBezier(p,-22,-9,-38,-2,-43,-15+curl,-55,-10+curl);
            }
            g.Restore(save);
        }
        g.DrawImage(tile,cat.Position.X-X*k,cat.Position.Y-Y*k,W*k,H*k);
    }
    public void Dispose() {mask.Dispose();tile.Dispose();}
}


