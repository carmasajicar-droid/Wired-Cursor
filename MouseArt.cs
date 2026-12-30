using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

// The shell drawing uses its own 76 x 100 design grid. Paths are immutable
// on the UI thread. The wheel tread is clipped separately from the outer rim.
internal sealed class MouseArt : IDisposable
{
    readonly Dictionary<string,GraphicsPath> paths = new Dictionary<string,GraphicsPath>();
    readonly Bitmap sprite = new Bitmap(116*3,136*3,PixelFormat.Format32bppPArgb);
    Graphics g;
    int lastL=-1, lastR=-1, lastT=-1;
    const string Ink="392034";
    static Color C(string rgb,int alpha=255) {
        return Color.FromArgb(alpha, Convert.ToInt32(rgb.Substring(0,2),16),
            Convert.ToInt32(rgb.Substring(2,2),16),Convert.ToInt32(rgb.Substring(4,2),16));
    }
    static PointF Read(string[] a, ref int i) {
        return new PointF(float.Parse(a[i++],CultureInfo.InvariantCulture),float.Parse(a[i++],CultureInfo.InvariantCulture));
    }
    GraphicsPath Path(string data) {
        GraphicsPath p;
        if(paths.TryGetValue(data,out p)) return p;
        p=new GraphicsPath();
        string[] a=data.Split(' ');
        PointF v=PointF.Empty;
        for(int i=0;i<a.Length;) {
            switch(a[i++]) {
                case "M": p.StartFigure(); v=Read(a,ref i); break;
                case "L": var next=Read(a,ref i); p.AddLine(v,next); v=next; break;
                case "C": var b=Read(a,ref i); var c=Read(a,ref i); var d=Read(a,ref i);
                          p.AddBezier(v,b,c,d); v=d; break;
                case "Z": p.CloseFigure(); break;
                default: throw new FormatException(data);
            }
        }
        paths.Add(data,p);
        return p;
    }
    void Fill(string path,string rgb,int alpha=255) {
        using(var b=new SolidBrush(C(rgb,alpha))) g.FillPath(b,Path(path));
    }
    void Fade(string path,string top,string bottom,float angle=75) {
        GraphicsPath p=Path(path);
        RectangleF r=p.GetBounds(); r.Inflate(1,1);
        using(var b=new LinearGradientBrush(r,C(top),C(bottom),angle)) g.FillPath(b,p);
    }
    void Line(string path, float w,string rgb,int alpha=255) {
        using(var p=new Pen(C(rgb,alpha),w)) {
            p.StartCap=p.EndCap=LineCap.Round; p.LineJoin=LineJoin.Round;
            g.DrawPath(p,Path(path));
        }
    }
    void Dot(float x,float y,float w,float h,string rgb,int alpha=255) {
        using(var b=new SolidBrush(C(rgb,alpha))) g.FillEllipse(b,x,y,w,h);
    }
    // Biscuit. The two sides of the face are separate hinged keycaps.
    const string Shell="M 38 8 C 62 8 71 22 72 43 C 73 58 79 72 69 85 C 58 103 18 103 7 85 C -3 72 3 58 4 43 C 5 22 14 8 38 8 Z";
    const string Palm="M 5 48 C 17 58 59 58 71 48 C 71 59 77 73 67 83 C 54 97 23 97 9 83 C -1 73 5 59 5 48 Z";
    const string Key="M 36.5 13 C 36.5 9 33 9 28 10 C 12 13 3 28 4 45 C 5 54 15 57 32 58 C 36 58 36.5 56 36.5 52 Z";
    const string Tire="M 32.5 24 C 32.5 17 34 15 38 15 C 42 15 43.5 17 43.5 24 L 43.5 29 C 43.5 34 42 37 38 37 C 34 37 32.5 34 32.5 29 Z";

    void Ear(bool right,float amount) {
        var state=g.Save();
        if(right) {g.TranslateTransform(76,0); g.ScaleTransform(-1,1);}
        g.TranslateTransform(-1.5f*amount,2.4f*amount);
        const string ear="M 25 12 C 21 -4 1 -6 -7 6 C -16 19 -6 37 10 34 C 23 31 29 24 25 12 Z";
        const string lining="M 21 17 C 20 7 10 3 3 8 C -6 14 -1 28 10 28 C 17 28 23 24 21 17 Z";
        Fade(ear,"FFDF99","CB693D",right?112:70);
        Line(ear,3.8f,Ink);
        Line("M -7 15 C -6 5 4 -1 14 3",2.5f,"FFF4CC",right?160:240);
        Fade(lining,"D95060","FFB799",58);Line(lining,1.9f,"933F42");
        Fill("M 1 19 C 2 11 11 10 17 17 C 12 17 9 21 9 25 C 5 25 2 23 1 19 Z","FFAE9B",185);
        Line("M 4 16 C 5 14 7 13 9 13",1.9f,"FFE4CB",220);
        g.Restore(state);
    }
    void Eye(bool right,float amount) {
        var state=g.Save();
        float open=1-.94f*amount;
        g.TranslateTransform(22,33);
        g.ScaleTransform(1,open);
        Dot(-5.9f,-6.2f,11.8f,14.2f,"FFF3CC",190);
        Dot(-5.6f,-6.8f,11.2f,13.4f,"321F31");
        Dot(-3.7f,.5f,7.4f,4.6f,"7D4150");
        Dot(-3.2f,-4.9f,6.6f,8.6f,"221828");
        Dot(right?.1f:-3.8f,-4.8f,3.8f,4.2f,"FFFFFF");
        Dot(right?-2.8f:1.2f,1.2f,2.1f,2.2f,"FFE9CE");
        g.Restore(state);
        if(amount>0) Line("M 16 34 C 19 30 24 30 27 34",2.5f,Ink,(int)(255*amount));
    }
    void Button(bool right,float amount) {
        var state=g.Save();
        if(right) {g.TranslateTransform(76,0); g.ScaleTransform(-1,1);}
        g.TranslateTransform(0,amount*2.35f);
        Fade(Key,right?"FFE5A6":"FFEAB0",right?"EA8441":"F49B49",right?114:69);
        Fill("M 6 46 C 5 38 13 35 18 35 C 27 35 27 24 36 24 L 36 55 C 28 59 10 54 6 46 Z","FFE2A4",170);
        Fill(Key,"FF714E",(int)(amount*186));
        Line(Key,2.15f,Ink);
        Line("M 8 32 C 12 18 21 14 31 13",2.5f,"FFF9DF",right?135:240);
        Dot(6.6f,35,2.8f,4.2f,"FFFBE5",170);
        Line("M 16 23 C 18 21 21 20 23 21",2,"97462C",205);
        Dot(10,39,12,7,"F77761",170);
        Line("M 12 42 L 14 40 M 16 43 L 18 41",1.5f,"FFDEBC",210);
        Eye(right,amount);
        Line("M 12 46 C 6 44 -1 43 -6 44 M 13 49 C 7 49 2 51 -2 54",1.85f,Ink);
        Line("M 13 52 C 18 54 26 55 31 55",1.7f,"FFF7C6",215);
        g.Restore(state);
    }
    void Muzzle() {
        const string cheeks="M 38 37 C 31 33 23 39 24 45 C 25 51 34 52 38 48 C 42 52 51 51 52 45 C 53 39 45 33 38 37 Z";
        Fill(cheeks,"FFF3CF");
        Line("M 32 45 C 33 48 37 47 38 44 C 39 47 43 48 44 45 M 38 44 L 38 42",1.65f,Ink);
        const string nose="M 32.5 38 C 32 34 44 34 43.5 38 C 43 41 40 43 38 43 C 36 43 33 41 32.5 38 Z";
        Fade(nose,"FFABB0","DC4760");Line(nose,1.9f,Ink);
        Line("M 35 37.6 L 37.5 37.2",1.5f,"FFF8EC");
        Dot(27,42,1.4f,1.4f,"CD7952");Dot(29,44,1.4f,1.4f,"CD7952");
        Dot(47,42,1.4f,1.4f,"CD7952");Dot(45,44,1.4f,1.4f,"CD7952");
    }
    void Wheel(int phase) {
        Fill("M 29 24 C 29 17 32 12 38 12 C 44 12 47 17 47 24 L 47 32 C 47 39 43 43 38 43 C 33 43 29 39 29 32 Z","FFFFFF",142);
        Fill("M 29 23 C 29 15 32 11 38 11 C 44 11 47 15 47 23 L 47 31 C 47 37 43 41 38 41 C 33 41 29 37 29 31 Z",Ink);
        Fade(Tire,"93FFF0","13999D",65);
        var s=g.Save(); g.SetClip(Path(Tire),CombineMode.Intersect);
        using(var dark=new Pen(C("13516B",195),1.2f))
        using(var light=new Pen(C("C1FFF1",175),1)) {
            for(float y=12+phase/4f;y<40;y+=5) {
                g.DrawBezier(dark,32,y,36,y-1.6f,40,y-1.6f,44,y);
                g.DrawBezier(light,32,y+1,36,y-.6f,40,y-.6f,44,y+1);
            }
        }
        g.Restore(s);
        Line("M 35 25 L 35 21 C 35 19 36 18 37 18",1.6f,"FFFFFF",205);
        Line(Tire,1.1f,"0B586A");
    }
    void Paint(float l,float r,int phase) {
        var s=g.Save(); g.TranslateTransform(1,5);
        Line(Shell,12,"301726",13); Line(Shell,8,"301726",23);
        Fill(Shell,"301726",65); Line(Shell,4,"301726",36); g.Restore(s);
        const string boot="M 30 92 L 46 92 L 44 107 C 44 111 32 111 32 107 Z";
        Fade(boot,"977078","4F3446",0); Line(boot,2.7f,Ink);
        Line("M 35 100 L 35 107",1.8f,"FFD2AC");
        Line("M 32 102 L 44 102 M 32 106 L 44 106",1.6f,Ink);
        Ear(false,l); Ear(true,r);
        Fade(Shell,"923D2C","7E3840",88); Line(Shell,3.8f,Ink);
        Line("M 16 88 C 25 96 47 97 55 92",1.4f,"FFA972",185);
        Fade(Palm,"FFD991","D76332",75);
        Fill("M 6 52 C 16 59 55 60 69 52 C 66 73 58 85 34 89 C 14 88 4 77 6 52 Z","FFCC78",149);
        const string belly="M 15 68 C 17 55 59 55 61 68 C 66 99 10 99 15 68 Z";
        Fade(belly,"FFDBA0","FFF4D2");
        Line("M 8 58 C 6 70 7 76 14 81",2.8f,"FFF4C6",220);
        Line("M 60 83 C 65 80 67 75 68 70",1.75f,"FFD081");
        Fill("M 3 45 C 3 33 9 11 38 9 C 67 10 73 32 73 45 C 73 67 3 67 3 45 Z",Ink);
        Button(false,l);Button(true,r);Muzzle();
        // Recessed turquoise roller between the lower ends of the keycaps.
        s=g.Save();g.TranslateTransform(0,39.5f);Wheel(phase);g.Restore(s);
        Line("M 33 84 C 36 85 40 85 43 84",2.4f,"B15A40",160);
        Line("M 34 83.3 L 42 83.3",1.2f,"FFFDF4");
    }
    public void Draw(Graphics dest,float left,float right,float wheel) {
        int l=(int)Math.Round(left*10),r=(int)Math.Round(right*10),t=((int)Math.Round(wheel*20)%20+20)%20;
        if(l!=lastL || r!=lastR || t!=lastT) {
            using(g=Graphics.FromImage(sprite)) {
                g.Clear(Color.Transparent); g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(3,3); g.TranslateTransform(20,14);
                Paint(l*.1f,r*.1f,t);
            }
            lastL=l; lastR=r; lastT=t;
        }
        dest.DrawImage(sprite,-20,-14,116,136);
    }
    public void Dispose() {
        sprite.Dispose(); foreach(var p in paths.Values) p.Dispose();
    }
}

