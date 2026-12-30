using System;
using System.Drawing;
using System.Drawing.Drawing2D;

internal sealed class Renderer : IDisposable
{
    readonly MouseArt art=new MouseArt();
    SmokeArt smoke,spirit;
    public void Draw(Graphics g, Motion m, Cable cable,Desktop desktop=null) {
        var state=g.Save();
        if(desktop!=null) desktop.Clip(g);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        bool vapor=m.Spirit || m.Black;
        if(spirit!=null && (!vapor || spirit.Black!=m.Black)) {spirit.Dispose();spirit=null;}
        if(m.Cat!=null) {
            if(vapor && spirit==null) spirit=new SmokeArt(true){Black=m.Black};
            if(m.Smoke && smoke==null) smoke=new SmokeArt();
            m.Cat.Draw(g,m,cable,vapor?spirit:m.Smoke?smoke:null);
            g.Restore(state);return;
        }
        cable.Draw(g);
        var body=g.Save();
        g.TranslateTransform(m.Centre.X,m.Centre.Y);
        g.RotateTransform(m.Tilt); g.ScaleTransform(m.Scale,m.Scale); g.TranslateTransform(-38,-50);
        art.Draw(g,m.Left,m.Right,m.Wheel);
        g.Restore(body);
        // A four-point glint centred on the sampled point. Never part of the
        // rotated/edge-clamped body transform.
        g.TranslateTransform(m.Tip.X,m.Tip.Y); g.ScaleTransform(m.Scale,m.Scale);
        using(var star=new GraphicsPath())
        using(var outline=new Pen(Color.FromArgb(56,29,44),2.7f))
        using(var gold=new SolidBrush(Color.FromArgb(255,215,95))) {
            star.AddBezier(-9,0,-3,-1,-2,-2,0,-9);
            star.AddBezier(0,-9,2,-2,3,-1,9,0);
            star.AddBezier(9,0,3,1,2,2,0,9);
            star.AddBezier(0,9,-2,2,-3,1,-9,0);
            star.CloseFigure();
            outline.LineJoin=LineJoin.Round;
            g.DrawPath(outline,star);g.FillPath(gold,star);
            g.FillEllipse(Brushes.Black,-3,-3,6,6);
            g.FillEllipse(Brushes.White,-1.45f,-1.45f,2.9f,2.9f);
        }
        g.Restore(state);
    }
    public void Dispose() {art.Dispose();if(smoke!=null) smoke.Dispose();if(spirit!=null) spirit.Dispose();}
}








