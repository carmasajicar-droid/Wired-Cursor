using System;
using System.Drawing;
using System.Drawing.Drawing2D;

internal sealed class Renderer : IDisposable
{
    
    SmokeArt spirit;
    SnowLayer snow;
    internal int SleepCount;
    internal int Center {get{return spirit==null?-1:spirit.Center;}}
    readonly DustStrip dust=new DustStrip();
    public void Draw(Graphics g, Motion m, Cable cable,Desktop desktop=null) {
        var state=g.Save();
        if(desktop!=null) desktop.Clip(g);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        bool vapor=m.Ink || m.Spirit || m.Black || m.Fire>0;
        if(spirit!=null && (!vapor || spirit.Ink!=m.Ink || spirit.Black!=m.Black || spirit.Fire!=m.Fire)) {spirit.Dispose();spirit=null;}
        if(m.Fox!=null)m.Fox.Draw(g);
        if(m.Cat!=null) {
            if(vapor && spirit==null) spirit=new SmokeArt(true){Black=m.Black,Fire=m.Fire,Ink=m.Ink};
            if(m.Ink)m.InkTrail.Draw(g);
            var pose=g.Save();
            if(m.White && snow==null)snow=new SnowLayer();
            m.Cat.Draw(g,m,cable,dust,spirit,m.White?snow:null);
            g.Restore(pose);
            SleepCount=m.Cat.DrawSleep(g,m,desktop);
        }
        g.Restore(state);
    }
    public void Dispose() {dust.Dispose();if(snow!=null)snow.Dispose();if(spirit!=null) spirit.Dispose();}
}
internal sealed class DustStrip : IDisposable {
    const int Width=256, Height=9;
    readonly Bitmap strip=new Bitmap(Width,Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    readonly int[] pixels=new int[Width*Height];
    static readonly float[] radial={0,.018f,.062f,.205f,1,.205f,.062f,.018f,0};
    static readonly float[] lattice=Seed();
    static float[] Seed() {
        var table=new float[128*128];var rand=new Random(8153);
        for(int i=0;i<table.Length;i++)table[i]=(float)rand.NextDouble()*2-1;
        return table;
    }
    static float Smooth(float v) {return v*v*(3-2*v);}
    static float Noise(float x,float y) {
        int a=(int)Math.Floor(x),b=(int)Math.Floor(y);
        float u=Smooth(x-a),v=Smooth(y-b);
        int l=a&127,r=(a+1)&127,t=(b&127)*128,d=((b+1)&127)*128;
        return (lattice[t+l]*(1-u)+lattice[t+r]*u)*(1-v)
             + (lattice[d+l]*(1-u)+lattice[d+r]*u)*v;
    }
    static float Density(double x,double y,double time) {
        float a=(float)((x-10*time)/137%128),b=(float)((y+5*time)/137%128);
        float coarse=Noise(a,b);
        float detail=Noise((float)((x+4*time)/61%128)+19,(float)((y+7*time)/61%128)+37);
        float fine=Noise((float)((x-6*time)/29%128)+62,(float)((y-3*time)/29%128)+11);
        float field=.55f*coarse+.36f*detail+.19f*fine;
        return Smooth(Math.Min(1,Math.Max(0,(field+.018f)*2.65f)));
    }
    public void Draw(Graphics g,Cable cable,Motion m,float span) {
        var origin=cable.Nozzle;
        float dx=m.Tip.X-origin.X,dy=m.Tip.Y-origin.Y;
        var tint=m.Spot.Tint;
        float baseAlpha=24*(.8f+.2f*m.Spot.Power);
        for(int i=0;i<Width;i++) {
            float u=(i+.5f)/Width;
            float fog=Density(origin.X+dx*u,origin.Y+dy*u,m.Cat.AirTime);
            for(int j=0;j<Height;j++) {
                int alpha=(int)(baseAlpha*fog*radial[j]+.5f);
                pixels[j*Width+i]=(alpha<<24)|((tint.R*alpha/255)<<16)|
                    ((tint.G*alpha/255)<<8)|(tint.B*alpha/255);
            }
        }
        var bits=strip.LockBits(new Rectangle(0,0,Width,Height),System.Drawing.Imaging.ImageLockMode.WriteOnly,strip.PixelFormat);
        try {System.Runtime.InteropServices.Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);}
        finally {strip.UnlockBits(bits);}
        float h=Height*Math.Max(.95f,1/cable.BarrelScale);
        var filter=g.InterpolationMode;
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.DrawImage(strip,0,-h/2,span,h);
        g.InterpolationMode=filter;
    }
    public void Dispose() {strip.Dispose();}
}


