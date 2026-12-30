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
    Bitmap image;
    Graphics g;
    readonly Renderer renderer=new Renderer();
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
        g=Graphics.FromImage(image);
    }
    public void Show(IntPtr window,Motion motion,Desktop desktop,byte alpha,Edge edge) {
        Cable cable=new Cable(motion,desktop,edge);
        Rectangle bounds=cable.Bounds(motion,desktop.Bounds);
        Size size=bounds.Size;
        Ensure(size);
        g.CompositingMode=CompositingMode.SourceCopy;
        g.FillRectangle(Brushes.Transparent,0,0,size.Width,size.Height);
        g.CompositingMode=CompositingMode.SourceOver;
        g.TranslateTransform(-bounds.X,-bounds.Y);
        renderer.Draw(g,motion,cable,desktop);
        g.ResetTransform();
        g.Flush(FlushIntention.Sync);
        var blend=new Native.Blend{Alpha=alpha,Format=1};
        Point at=bounds.Location,from=Point.Empty;
        if(!Native.UpdateLayeredWindow(window,IntPtr.Zero,ref at,ref size,dc,ref from,0,ref blend,2))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    public void Release() {
        if(g!=null) {g.Dispose();g=null;}
        if(image!=null) {image.Dispose();image=null;}
        if(old!=IntPtr.Zero) Native.SelectObject(dc,old);
        if(dib!=IntPtr.Zero) Native.DeleteObject(dib);
        if(dc!=IntPtr.Zero) Native.DeleteDC(dc);
        dc=dib=old=IntPtr.Zero;
    }
    public void Dispose() {Release();renderer.Dispose();}
}


