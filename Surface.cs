using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// A reusable premultiplied BGRA DIB. Only upload the bounding rectangle of
// the Bezier control polygon, cursor and shell, never a desktop snapshot.
internal sealed class Surface : IDisposable
{
    IntPtr dc,dib,old;
    readonly Damage damage=new Damage();
    Bitmap image;
    Graphics g;
    Renderer renderer=new Renderer();
    void Ensure(Size size) {
        if(image!=null && image.Width>=size.Width && image.Height>=size.Height) return;
        int w=Math.Max(image==null?0:image.Width,(size.Width+255)&~255);
        int h=Math.Max(image==null?0:image.Height,(size.Height+255)&~255);
        Release();
        var header=new Native.Header{Size=Marshal.SizeOf(typeof(Native.Header)),Width=w,Height=-h,Planes=1,Bits=32};
        dc=Native.CreateCompatibleDC(IntPtr.Zero);
        if(dc==IntPtr.Zero) throw new InvalidOperationException();
        IntPtr pixels;
        dib=Native.CreateDIBSection(dc,ref header,0,out pixels,IntPtr.Zero,0);
        if(dib==IntPtr.Zero || pixels==IntPtr.Zero) throw new OutOfMemoryException();
        old=Native.SelectObject(dc,dib);
        if(old==IntPtr.Zero) throw new InvalidOperationException();
        image=new Bitmap(w,h,4*w,PixelFormat.Format32bppPArgb,pixels);
        g=Graphics.FromImage(image);g.Clear(Color.Transparent);
    }
    public void Show(IntPtr window,Motion motion,Desktop desktop,byte alpha,Edge edge) {
        Cable cable=new Cable(motion,desktop,edge);
        Rectangle bounds=cable.Bounds(motion,desktop.Bounds);
        Size size=bounds.Size;
        Ensure(size);
        damage.Begin(g,bounds,motion,cable);
        g.TranslateTransform(-bounds.X,-bounds.Y);
        if(renderer==null)renderer=new Renderer();
        renderer.Draw(g,motion,cable,desktop);
        g.ResetTransform();g.ResetClip();
        g.Flush(FlushIntention.Sync);
        var blend=new Native.Blend{Alpha=alpha,Format=1};
        Point at=bounds.Location,from=Point.Empty;
        if(!Native.UpdateLayeredWindow(window,IntPtr.Zero,ref at,ref size,dc,ref from,0,ref blend,2))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    public void Release() {
        damage.Reset();if(g!=null) {g.Dispose();g=null;}
        if(image!=null) {image.Dispose();image=null;}
        if(old!=IntPtr.Zero) Native.SelectObject(dc,old);
        if(dib!=IntPtr.Zero) Native.DeleteObject(dib);
        if(dc!=IntPtr.Zero) Native.DeleteDC(dc);
        dc=dib=old=IntPtr.Zero;
    }
    internal void Recover(){
        Release();
        var failed=renderer;renderer=null;
        if(failed!=null)failed.Dispose();
    }
    public void Dispose() {Recover();}
}


// Coordinates are local to the reusable DIB, including when its origin moves.
// Erase all previous paint, even if the next upload is smaller.
internal sealed class Damage {
    readonly System.Collections.Generic.List<Rectangle> prior=new System.Collections.Generic.List<Rectangle>(96);
    Rectangle last;
    internal void Reset(){prior.Clear();last=Rectangle.Empty;}
    void Cover(Rectangle box,float l,float t,float r,float b){
        var rect=Rectangle.Intersect(box,Rectangle.FromLTRB((int)Math.Floor(l)-3,(int)Math.Floor(t)-3,(int)Math.Ceiling(r)+3,(int)Math.Ceiling(b)+3));
        if(rect.Width<=0 || rect.Height<=0)return;
        rect.Offset(-box.X,-box.Y);prior.Add(rect);
    }
    internal void Begin(Graphics g,Rectangle bounds,Motion m,Cable cable){
        g.CompositingMode=CompositingMode.SourceCopy;
        if(!last.IsEmpty)g.FillRectangle(Brushes.Transparent,last);
        else foreach(var rect in prior)g.FillRectangle(Brushes.Transparent,rect);
        last=Rectangle.Empty;
        g.CompositingMode=CompositingMode.SourceOver;
        g.SetClip(new Rectangle(Point.Empty,bounds.Size));
        prior.Clear();
        if(m.Fox!=null || m.Cat==null || (long)bounds.Width*bounds.Height<=1920L*1080){
            last=new Rectangle(Point.Empty,bounds.Size);return;
        }
        var cat=m.Cat.Position;
        float k=m.Scale*m.CatFactor;
        float l=cat.X-100*k,t=cat.Y-130*k,r=cat.X+100*k,b=cat.Y+100*k;
        if(m.Ink)m.InkTrail.Expand(ref l,ref r,ref t,ref b);
        Cover(bounds,l,t,r,b);
        float pad=24*Math.Max(1,Math.Max(m.Scale,cable.BarrelScale));
        var a=cable.Rear;
        float dx=m.Tip.X-a.X,dy=m.Tip.Y-a.Y;
        int n=1+(int)(Math.Max(Math.Abs(dx),Math.Abs(dy))/64);
        for(int i=0;i<n;i++){
            float x=a.X+dx*i/n,y=a.Y+dy*i/n;
            Cover(bounds,x-pad-Math.Abs(dx/n),y-pad-Math.Abs(dy/n),x+pad+Math.Abs(dx/n),y+pad+Math.Abs(dy/n));
        }
    }
}


