using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

// One physical-pixel coordinate space. Screens[0] is always the primary.
// Bounds may include holes. Screens and usable corridors never do.
internal sealed class Desktop
{
    internal readonly Rectangle[] Screens,Work;
    internal readonly float[] Zoom;
    internal readonly Rectangle Bounds;
    internal Rectangle Primary {get{return Screens[0];}}
    readonly List<Rectangle> corridors=new List<Rectangle>();
    internal Desktop(Size size):this(new[]{new Rectangle(Point.Empty,size)},new[]{1f}) {}
    internal Desktop(Rectangle[] screens,float[] zoom,Rectangle[] work=null) {
        if(screens.Length==0 || screens.Length!=zoom.Length) throw new ArgumentException();
        Work=new Rectangle[screens.Length];
        Screens=screens; Zoom=zoom; Bounds=Primary;
        for(int i=0;i<screens.Length;i++) {
            Rectangle a=screens[i];
            Work[i]=work==null?a:Rectangle.Intersect(a,work[i]);
            if(Work[i].Width<1 || Work[i].Height<1)Work[i]=a;
            if(a.Width<=0 || a.Height<=0 || zoom[i]<=0) throw new ArgumentException();
            Bounds=Rectangle.Union(Bounds,a);
            for(int j=0;j<i;j++) {
                Rectangle b=screens[j];
                if(a.Left==b.Right || b.Left==a.Right) {
                    var r=Rectangle.FromLTRB(Math.Min(a.Left,b.Left),Math.Max(a.Top,b.Top),
                        Math.Max(a.Right,b.Right),Math.Min(a.Bottom,b.Bottom));
                    if(r.Height>0) corridors.Add(r);
                }
                if(a.Top==b.Bottom || b.Top==a.Bottom) {
                    var r=Rectangle.FromLTRB(Math.Max(a.Left,b.Left),Math.Min(a.Top,b.Top),
                        Math.Min(a.Right,b.Right),Math.Max(a.Bottom,b.Bottom));
                    if(r.Width>0) corridors.Add(r);
                }
            }
        }
    }
    internal int Index(Point p) {
        for(int i=0;i<Screens.Length;i++) if(Screens[i].Contains(p)) return i;
        return -1;
    }
    // Windows may report zero while typing. Only touch/pen suppression
    // (CURSOR_SUPPRESSED), an invalid position or fullscreen suspends art.
    internal int ActiveScreen(Point position,int flags,bool fullscreen) {
        return fullscreen || (flags&2)!=0 ? -1 : Index(position);
    }
    internal float ScaleAt(int index,int height) {
        Rectangle r=Screens[index];
        return Math.Min(Zoom[index]*height/100f,Math.Min(r.Height/190f,r.Width/280f));
    }
    // Cross an internal seam without treating it as an outer wall.
    internal Rectangle Travel(Point p,int index,float scale) {
        Rectangle best=Screens[index];
        foreach(Rectangle r in corridors) {
            if(!r.Contains(p)) continue;
            bool vertical=r.Height>best.Height;
            if(vertical && r.Width>=116*scale ||
                !vertical && r.Height>=154*scale) best=r;
        }
        return best;
    }
    // Keep the cable socket on a real display even on a single-frame
    // jump to a far corner. The two-screen corridor is also a valid fit.
    static void Fit(Rectangle r,PointF p,float s,ref PointF best,ref float cost) {
        if(r.Width<110*s || r.Height<140*s) return;
        float x=Math.Max(r.Left+53*s,Math.Min(r.Right-53*s,p.X));
        float y=Math.Max(r.Top+60*s,Math.Min(r.Bottom-65*s,p.Y));
        float d=(p.X-x)*(p.X-x)+(p.Y-y)*(p.Y-y);
        if(d<cost) {cost=d;best=new PointF(x,y);}
    }
    internal PointF Contain(PointF p,float scale) {
        float cost=float.MaxValue;
        PointF best=p;
        foreach(Rectangle r in Screens) Fit(r,p,scale,ref best,ref cost);
        foreach(Rectangle r in corridors) Fit(r,p,scale,ref best,ref cost);
        return best;
    }
    internal void Clip(Graphics g) {
        if(Screens.Length==1) {g.SetClip(Primary,CombineMode.Intersect);return;}
        using(var region=new Region(Primary)) {
            for(int i=1;i<Screens.Length;i++) region.Union(Screens[i]);
            g.SetClip(region,CombineMode.Intersect);
        }
    }
}




