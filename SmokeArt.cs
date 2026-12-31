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
        DrawSpirit(g,cat,scale);
    }
    public void Dispose() {mask.Dispose();tile.Dispose();if(sprite!=null)sprite.Dispose();}
}

