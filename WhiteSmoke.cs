using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

internal sealed partial class Cat {
    bool white;
    static readonly Color Vapor=Color.FromArgb(188,250,253,255);
    void Plume(Graphics g,float x,float y,float strength) {
        if(strength<.02f)return;
        var state=g.Save();
        g.TranslateTransform(x,y);
        float s=strength*(1-.18f*Rest);
        g.ScaleTransform(s*1.3f,s*.79f);
        float a=(float)Math.Sin(AirTime*3.1+x*.14),b=(float)Math.Cos(AirTime*2.3+y*.17);
        float bend=-3*run;
        using(var path=new GraphicsPath()){
            path.AddBezier(-1.5f,1,-6,-5,6+a,-5,1+a,-9);
            path.AddBezier(1+a,-9,-3+b,-12,bend-5,-14,bend+2+b,-17);
            path.AddBezier(bend+2+b,-17,bend-4,-12,8+a,-12,4+a,-7);
            path.AddBezier(4+a,-7,3+a,-4,0,-3,1.5f,1);
            path.CloseFigure();
            using(var fog=new LinearGradientBrush(new PointF(0,2),new PointF(0,-18),
                Color.FromArgb(218,255,255,255),Color.FromArgb(52,220,232,255)))g.FillPath(fog,path);
        }
        Curve(g,Color.FromArgb(135,255,255,255),1.25f,0,0,-3,-5,6+a,-6,2+a,-9);
        g.Restore(state);
    }
    void Amber(Graphics g,float x,float y,float r,float glance) {
        Oval(g,0x302b32,x-r-.3f,y-r-.2f,2*r+.6f,2*r+.4f);
        Oval(g,0xf5bd4b,x-r+.24f,y-r+.76f,2*r-.48f,2*r-1);
        Oval(g,0xffdb78,x-r*.74f,y-r*.07f,1.48f*r,.95f*r);
        Oval(g,0x201e27,x+glance-r*.37f,y-r*.81f,.74f*r,1.57f*r);
        Oval(g,0xffffff,x+glance-.08f*r,y-.58f*r,.42f*r,.42f*r);
    }
    void SnowFace(Graphics g,float curl,float yaw,bool front) {
        if(front)for(int i=-1;i<=1;i+=2){
            g.FillPolygon(Brushes.LightSteelBlue,new[]{new PointF(i*8.6f+ear*.7f-yaw-2*yaw*tuck,-10.7f+i*yaw+2*tuck),new PointF(i*5,-6),new PointF(i*8.5f,-4)});
            g.FillPolygon(Brushes.White,new[]{new PointF(i*9,-2),new PointF(i*12,2),new PointF(i*8,2),new PointF(i*11,4),new PointF(i*5,6)});
        }
        float x=front?yaw*4:9-8*curl,y=front?4:1+3*curl;
        g.FillPolygon(Brushes.DarkSlateGray,new[]{new PointF(x-1.45f,y),new PointF(x+1.45f,y),new PointF(x,y+1.4f)});
    }
}

// Outline the union, never the individual limb joints. Only the small local tile is cached.
internal sealed class SnowLayer : IDisposable {
    Bitmap tile;
    Graphics surface;
    int[] pixels;
    byte[] alpha;
    void Outline(int n,int d){
        var bits=tile.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadWrite,PixelFormat.Format32bppPArgb);
        try{
            System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,pixels,0,n*n);
            for(int i=0;i<n*n;i++)alpha[i]=(byte)(pixels[i]>>24);
            for(int y=d;y<n-d;y++)for(int i=y*n+d;i<y*n+n-d;i++){
                int a=alpha[i];
                if(a==255)continue;
                int edge=Math.Max(Math.Max(alpha[i-d],alpha[i+d]),Math.Max(alpha[i-n*d],alpha[i+n*d]))-a;
                if(edge<=0)continue;
                // Only the outward alpha gradient gets ink. Keep smoke cores translucent.
                int w=edge*215/255;
                pixels[i]=unchecked(pixels[i]+(w<<24)+((w*68/255)<<16)+((w*85/255)<<8)+w*117/255);
            }
            System.Runtime.InteropServices.Marshal.Copy(pixels,0,bits.Scan0,n*n);
        }finally{tile.UnlockBits(bits);}
    }
    internal void Paint(Graphics g,Cat cat,float scale){
        int radius=16*(int)Math.Ceiling((66*Cat.SmokeScale*scale+4)/16);
        if(tile==null || tile.Width<2*radius){
            if(tile!=null){surface.Dispose();tile.Dispose();}
            tile=new Bitmap(radius*2,radius*2,PixelFormat.Format32bppPArgb);
            pixels=new int[tile.Width*tile.Height];alpha=new byte[pixels.Length];surface=Graphics.FromImage(tile);
            surface.SmoothingMode=SmoothingMode.AntiAlias;
            surface.PixelOffsetMode=PixelOffsetMode.HighQuality;
        }
        int n=tile.Width;
        int x=(int)Math.Round(cat.Position.X)-n/2,y=(int)Math.Round(cat.Position.Y)-n/2;
        surface.Clear(Color.Transparent);
        cat.Pose(surface,cat.Position.X-x,cat.Position.Y-y,scale,false);
        int d=Math.Max(1,(int)Math.Round(scale*.66f));
        Outline(n,d);
        g.DrawImageUnscaled(tile,x,y);
    }
    public void Dispose(){if(tile!=null){surface.Dispose();tile.Dispose();}}
}
