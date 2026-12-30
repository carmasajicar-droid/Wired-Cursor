using System;
using System.Drawing;
using System.Drawing.Drawing2D;

internal enum Edge { Bottom, Left, Right, Top }

internal sealed class Cable
{
    internal readonly PointF[] Points;
    public readonly PointF Anchor;
    readonly float s,rotation;
    internal readonly Edge Dock;
    internal readonly PointF Nozzle,Rear;
    internal readonly float BarrelScale;
    // The logical 72% anchor stays on the primary. Constrain the complete
    // rotated barrel (including the cap and glow) to its usable rectangle.
    void Aim(Desktop desk,Motion m,out PointF nozzle,out PointF rear,out float scale) {
        Rectangle area=desk.Work[0];
        scale=Math.Min(m.MountScale>0?m.MountScale:desk.ScaleAt(0,88),
            Math.Min(area.Width,area.Height)/280f);
        float nx=Dock==Edge.Left?1:Dock==Edge.Right?-1:0;
        float ny=Dock==Edge.Top?1:Dock==Edge.Bottom?-1:0;
        float tx=-ny,ty=nx;
        float margin=20*scale;
        float px=Math.Max(area.Left+margin,Math.Min(area.Right-margin,Anchor.X));
        float py=Math.Max(area.Top+margin,Math.Min(area.Bottom-margin,Anchor.Y));
        float length=72*scale;
        if(tx!=0)px=Math.Max(area.Left+margin+length,Math.Min(area.Right-margin-length,px));
        if(ty!=0)py=Math.Max(area.Top+margin+length,Math.Min(area.Bottom-margin-length,py));
        float along=(m.Tip.X-px)*tx+(m.Tip.Y-py)*ty;
        float depth=(m.Tip.X-px)*nx+(m.Tip.Y-py)*ny;
        float blend=Math.Max(0,Math.Min(1,.5f+depth/(12*scale)));
        float reach=length*blend*blend*(3-2*blend);
        float clear=reach+Math.Min(23*scale,Math.Max(14*scale,16*s));
        // For a tip directly over the mounting point, slide the rear cap
        // along the bezel instead of clipping the barrel or covering a click.
        if(Math.Abs(depth)<clear) {
            float need=(float)Math.Sqrt(clear*clear-depth*depth);
            if(Math.Abs(along)<need) {
                float sign=along<0?-1:1;
                float shift=along-sign*need;
                float safeX=margin+Math.Abs(tx)*(length-reach),safeY=margin+Math.Abs(ty)*(length-reach);
                if(px+tx*shift<area.Left+safeX-.1f || px+tx*shift>area.Right-safeX+.1f ||
                   py+ty*shift<area.Top+safeY-.1f || py+ty*shift>area.Bottom-safeY+.1f)
                    shift=along+sign*need;
                px+=tx*shift;py+=ty*shift;
            }
        }
        float dx=m.Tip.X-px,dy=m.Tip.Y-py;
        float distance=Math.Max(.001f,(float)Math.Sqrt(dx*dx+dy*dy));
        float ux=dx/distance,uy=dy/distance;

        nozzle=new PointF(px+ux*reach,py+uy*reach);
        rear=new PointF(nozzle.X-ux*length,nozzle.Y-uy*length);
    }
    public Cable(Motion m, Size size, Edge edge=Edge.Bottom):this(m,new Desktop(size),edge) {}
    public Cable(Motion m, Desktop desktop, Edge edge=Edge.Bottom) {
        Dock=edge;s=m.Scale;
        Rectangle primary=desktop.Primary;
        double angle=m.Tilt*Math.PI/180;
        float sin=(float)Math.Sin(angle),cos=(float)Math.Cos(angle);
        PointF start=new PointF(m.Centre.X-56*s*sin,m.Centre.Y+56*s*cos);
        bool side=edge==Edge.Left || edge==Edge.Right;
        Anchor=new PointF(side?(edge==Edge.Left?primary.Left:primary.Right):primary.Left+(float)Math.Round(primary.Width*.72),
                          side?primary.Top+(float)Math.Round(primary.Height*.72):(edge==Edge.Top?primary.Top:primary.Bottom));
        if(m.Cat!=null) Aim(desktop,m,out Nozzle,out Rear,out BarrelScale);
        rotation=edge==Edge.Left?90:edge==Edge.Right?-90:edge==Edge.Top?180:0;
        float dx=Anchor.X-start.X,h=primary.Bottom-start.Y;
        float slack=Math.Min(1,Math.Abs(h)/(200*s));
        float curve=(float)Math.Tanh(dx/(180*s));
        float swing=Math.Min(112,Math.Abs(h)/s*.27f)*(1-2*Math.Max(0,-curve));
        float pull=slack*(m.Sway+swing)*s;
        float drop=Math.Min(168*s,Math.Abs(h)*.58f+Math.Min(Math.Abs(dx)*.24f,Math.Abs(h)*.31f));
        PointF bend=new PointF(start.X-sin*drop+pull*.32f,start.Y+drop*cos),guide;
        if(side) {
            float reach=Math.Min(220*s,Math.Abs(dx)*.72f);
            guide=new PointF(Anchor.X+(edge==Edge.Left?reach:-reach),
                Anchor.Y+Math.Min(80*s,(primary.Bottom-Anchor.Y)*.75f));
        } else if(edge==Edge.Top) {
            float offset=155*s*(float)Math.Tanh((dx-155*s)/(90*s));
            bend.X+=offset*.65f;
            guide=new PointF(start.X+offset+dx*.42f+pull*.25f,
                primary.Top+Math.Min(190*s,Math.Abs(start.Y-primary.Top)*.7f));
        } else {
            // Even when the secondary is below the plug, approach the
            // primary edge from inside the primary screen.
            guide=new PointF(Anchor.X+pull+curve*slack*54*s,Anchor.Y-Math.Min(Math.Abs(h)*.88f,240*s));
            if(h<0) {
                float loop=slack*145*s*(float)Math.Tanh((dx-110*s)/(110*s));
                bend.X+=loop; guide.X+=loop;
            }
        }
        guide=Limit(guide,primary);
        int index=desktop.Index(new Point((int)Math.Floor(start.X),(int)Math.Floor(start.Y)));
        if(index==0) bend=Limit(bend,primary);
        Points=index>0?Route(start,bend,guide,desktop.Screens[index],primary):null;
        if(Points==null) Points=new[]{start,bend,guide,Anchor};
    }
    static float Bound(float v,float low,float high) {return Math.Max(low,Math.Min(high,v));}
    static PointF Limit(PointF p,Rectangle r) {
        return new PointF(Bound(p.X,r.Left,r.Right),Bound(p.Y,r.Top,r.Bottom));
    }
    static PointF Mix(PointF a,PointF b,float f) {
        return new PointF(a.X+(b.X-a.X)*f,a.Y+(b.Y-a.Y)*f);
    }
    static PointF Handle(PointF point,PointF vector,float factor,Rectangle box) {
        float x=vector.X*factor,y=vector.Y*factor,amount=1;
        if(x!=0) amount=Math.Min(amount,((x>0?box.Right:box.Left)-point.X)/x);
        if(y!=0) amount=Math.Min(amount,((y>0?box.Bottom:box.Top)-point.Y)/y);
        return new PointF(point.X+x*amount,point.Y+y*amount);
    }
    // Subdivide at the actual shared edge. At an offset seam, move the
    // junction onto its visible span, keeping a common tangent on both
    // sides. Each cubic is confined to its own display by its control hull.
    PointF[] Route(PointF start,PointF bend,PointF guide,Rectangle from,Rectangle to) {
        bool across=from.Right==to.Left || from.Left==to.Right;
        if(!across && from.Bottom!=to.Top && from.Top!=to.Bottom) return null;
        float low=across?Math.Max(from.Top,to.Top):Math.Max(from.Left,to.Left);
        float high=across?Math.Min(from.Bottom,to.Bottom):Math.Min(from.Right,to.Right);
        if(high<=low) return null;
        float inset=Math.Min(10*s,(high-low)*.25f);
        int sign=across?(from.Left<to.Left?1:-1):(from.Top<to.Top?1:-1);
        float seam=across?(sign==1?to.Left:to.Right):(sign==1?to.Top:to.Bottom);
        float distance=Math.Abs((across?start.X:start.Y)-seam);
        // Release the primary's bound gradually as the connector crosses.
        bend=Mix(Limit(bend,to),bend,Math.Min(1,distance/(100*s)));
        float lo=0,hi=1;
        for(int i=0;i<20;i++) {
            float q=(lo+hi)*.5f;
            PointF a=Mix(start,bend,q),b=Mix(bend,guide,q),c=Mix(guide,Anchor,q);
            PointF p=Mix(Mix(a,b,q),Mix(b,c,q),q);
            if(((across?p.X:p.Y)-seam)*sign<0) lo=q; else hi=q;
        }
        float t=(lo+hi)*.5f;
        PointF first=Mix(start,bend,t),mid=Mix(bend,guide,t),last=Mix(guide,Anchor,t);
        PointF before=Mix(first,mid,t),after=Mix(mid,last,t);
        PointF intersection=Mix(before,after,t);
        float cross=Bound(across?intersection.Y:intersection.X,low+inset,high-inset);
        PointF join=across?new PointF(seam,cross):new PointF(cross,seam);
        PointF tangent=new PointF(after.X-before.X,after.Y-before.Y);
        if(across) tangent.X=sign*Math.Max(1,sign*tangent.X);
        else tangent.Y=sign*Math.Max(1,sign*tangent.Y);
        return new[]{start,Limit(first,from),Handle(join,tangent,-t,from),join,
            Handle(join,tangent,1-t,to),Limit(last,to),Anchor};
    }
    public Rectangle Bounds(Motion m,Size area) {return Bounds(m,new Rectangle(Point.Empty,area));}
    public Rectangle Bounds(Motion m,Rectangle area) {
        float left=Math.Min(m.Centre.X-s*65,m.Tip.X-s*13);
        float right=Math.Max(m.Centre.X+s*65,m.Tip.X+s*13);
        float top=Math.Min(m.Centre.Y-s*70,m.Tip.Y-s*13);
        float bottom=Math.Max(m.Centre.Y+s*74,m.Tip.Y+s*13);
        foreach(PointF p in Points) {
            left=Math.Min(left,p.X-16*s);right=Math.Max(right,p.X+16*s);
            top=Math.Min(top,p.Y-16*s);bottom=Math.Max(bottom,p.Y+16*s);
        }
        if(m.Cat!=null) {
            PointF cat=m.Cat.Position;float k=s*m.CatFactor;
            float pad=12*BarrelScale+2;
            left=Math.Min(left,Math.Min(Rear.X,Nozzle.X)-pad);
            right=Math.Max(right,Math.Max(Rear.X,Nozzle.X)+pad);
            top=Math.Min(top,Math.Min(Rear.Y,Nozzle.Y)-pad);
            bottom=Math.Max(bottom,Math.Max(Rear.Y,Nozzle.Y)+pad);
            left=Math.Min(left,cat.X-85*k);right=Math.Max(right,cat.X+85*k);
            top=Math.Min(top,cat.Y-125*k);bottom=Math.Max(bottom,cat.Y+55*k);
            left=Math.Min(left,m.Tip.X-23*s);right=Math.Max(right,m.Tip.X+23*s);
            top=Math.Min(top,m.Tip.Y-23*s);bottom=Math.Max(bottom,m.Tip.Y+23*s);
        }
        return Rectangle.Intersect(area,Rectangle.FromLTRB((int)Math.Floor(left),(int)Math.Floor(top),
            (int)Math.Ceiling(right),(int)Math.Ceiling(bottom)));
    }
    void Stroke(Graphics g,float width,int argb,float dy) {
        using(var p=new Pen(Color.FromArgb(argb),s*width)) {
            p.StartCap=p.EndCap=LineCap.Round;
            g.TranslateTransform(0,dy*s);
            g.DrawBeziers(p,Points);
            g.TranslateTransform(0,-dy*s);
        }
    }
    public void Draw(Graphics g) {
        Stroke(g,12,0x27271427,3);
        Stroke(g,9,unchecked((int)0xff341e32),0);
        Stroke(g,5.1f,unchecked((int)0xff785062),0);
        Stroke(g,1.35f,unchecked((int)0xffffbb96),-.92f);
        var state=g.Save();
        g.TranslateTransform(Anchor.X,Anchor.Y); g.RotateTransform(rotation);g.ScaleTransform(s,s);
        using(var pen=new Pen(Color.FromArgb(55,31,49),17)) {
            pen.StartCap=LineCap.Round; g.DrawLine(pen,0,-6,0,2);
            pen.Width=11; pen.Color=Color.FromArgb(133,81,87); g.DrawLine(pen,0,-6,0,2);
            pen.Width=3; pen.Color=Color.FromArgb(111,245,219); g.DrawLine(pen,-4,-6,4,-6);
        }
        g.Restore(state);
    }
}









