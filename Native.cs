using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect {public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)]
    internal struct Monitor {public int Size; public Rect Full,Work; public int Flags;}
    [StructLayout(LayoutKind.Sequential)]
    internal struct CursorState {public int Size,Flags; public IntPtr Cursor; public Point Position;}
    [StructLayout(LayoutKind.Sequential)]
    internal struct Device {public ushort Page,Usage; public uint Flags; public IntPtr Target;}
    [StructLayout(LayoutKind.Sequential)]
    internal struct MousePacket {
        public uint Type,Size;
        public IntPtr Device,Param;
        public ushort Flags,Padding,ButtonFlags;
        public short Delta;
        public uint Buttons;
        public int X,Y;
        public uint Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Header {
        public int Size,Width,Height;
        public ushort Planes,Bits;
        public uint Compression,ImageSize;
        public int X,Y;
        public uint Colors,Important;
    }
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    internal struct Blend {public byte Op,Flags,Alpha,Format;}

    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out Rect r);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr h,StringBuilder name,int n);
    [DllImport("user32.dll")] internal static extern IntPtr MonitorFromPoint(Point p,int flags);
    [DllImport("user32.dll")] internal static extern IntPtr MonitorFromWindow(IntPtr h,int flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern bool GetMonitorInfo(IntPtr h,ref Monitor m);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool GetCursorInfo(ref CursorState info);
    [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] internal static extern bool RegisterRawInputDevices(ref Device device,uint count,uint size);
    [DllImport("user32.dll")] internal static extern uint GetRawInputData(IntPtr h,uint command,out MousePacket data,ref uint size,uint header);
    [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr h,int mode);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point at,ref Size size,IntPtr dc,ref Point from,uint key,ref Blend blend,uint flags);
    [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern IntPtr CreateDIBSection(IntPtr dc,ref Header header,uint usage,out IntPtr bits,IntPtr section,uint offset);
    [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc,IntPtr bitmap);
    [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr bitmap);

    delegate bool MonitorCallback(IntPtr monitor,IntPtr dc,IntPtr rect,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr clip,MonitorCallback callback,IntPtr data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex,string cls,string text,int style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr window);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr h,int kind,out uint dx,out uint dy);
    static float DisplayScale(IntPtr monitor,Rectangle r) {
        // The large layered window can be mostly on a different monitor
        // from the tip. Use a never-shown 1px popup at each display centre.
        IntPtr probe=CreateWindowEx(0x08000080,"STATIC","",unchecked((int)0x80000000),
            r.Left+r.Width/2,r.Top+r.Height/2,1,1,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
        if(probe==IntPtr.Zero) throw new InvalidOperationException("DPI probe");
        try {
            uint dpi=GetDpiForWindow(probe);
            if(dpi>0) return dpi/96f;
        } catch(EntryPointNotFoundException) {
            uint x,y;
            if(GetDpiForMonitor(monitor,0,out x,out y)==0 && x>0) return x/96f;
        } finally {DestroyWindow(probe);}
        throw new InvalidOperationException("Monitor DPI");
    }
    internal static Desktop Displays() {
        var handles=new System.Collections.Generic.List<IntPtr>();
        if(!EnumDisplayMonitors(IntPtr.Zero,IntPtr.Zero,delegate(IntPtr h,IntPtr dc,IntPtr r,IntPtr d) {
            handles.Add(h);return true;
        },IntPtr.Zero)) throw new InvalidOperationException("Display enumeration");
        var screens=new System.Collections.Generic.List<Rectangle>();
        var work=new System.Collections.Generic.List<Rectangle>();
        var scales=new System.Collections.Generic.List<float>();
        bool primary=false;
        foreach(IntPtr h in handles) {
            var info=new Monitor{Size=Marshal.SizeOf(typeof(Monitor))};
            if(!GetMonitorInfo(h,ref info)) throw new InvalidOperationException("Display info");
            Rect r=info.Full;
            Rectangle area=Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
            bool main=(info.Flags&1)!=0;
            int at=main?0:screens.Count;
            Rect w=info.Work;work.Insert(at,Rectangle.FromLTRB(w.Left,w.Top,w.Right,w.Bottom));
            screens.Insert(at,area);scales.Insert(at,DisplayScale(h,area));
            primary|=main;
        }
        if(!primary) throw new InvalidOperationException("Primary display");
        return new Desktop(screens.ToArray(),scales.ToArray(),work.ToArray());
    }
    internal static Size Primary() {
        var info=new Monitor{Size=Marshal.SizeOf(typeof(Monitor))};
        if(!GetMonitorInfo(MonitorFromPoint(Point.Empty,1),ref info)) throw new InvalidOperationException();
        return new Size(info.Full.Right-info.Full.Left,info.Full.Bottom-info.Full.Top);
    }
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Style(IntPtr h,int index);
    internal static bool Covers(Rect r,Rect full,bool zoomed,int style){
        const int Caption=0x00c00000;
        if(zoomed && (style&Caption)==Caption)return false;
        return r.Left<=full.Left && r.Top<=full.Top && r.Right>=full.Right && r.Bottom>=full.Bottom;
    }
    internal static bool FullScreen(out bool taskbar) {
        taskbar=false;
        IntPtr h=GetForegroundWindow();
        if(h==IntPtr.Zero || h==GetDesktopWindow()) return false;
        Rect r;
        var info=new Monitor{Size=Marshal.SizeOf(typeof(Monitor))};
        if(!GetWindowRect(h,out r) || !GetMonitorInfo(MonitorFromWindow(h,2),ref info)) return true;

        var cls=new StringBuilder(64);
        GetClassName(h,cls,cls.Capacity);
        string name=cls.ToString();
        taskbar=name=="Shell_TrayWnd" || name=="Shell_SecondaryTrayWnd";
        return !taskbar && name!="Progman" && name!="WorkerW" && Covers(r,info.Full,IsZoomed(h),Style(h,-16));
    }
    // Passive mouse notifications only. No hooks, suppression or keyboard device.
    internal static bool WheelListen(IntPtr target) {
        var d=new Device{Page=1,Usage=2,Flags=target==IntPtr.Zero?1u:0x100u,Target=target};
        return RegisterRawInputDevices(ref d,1,(uint)Marshal.SizeOf(typeof(Device)));
    }
    static readonly uint PacketSize=(uint)Marshal.SizeOf(typeof(MousePacket));
    internal static int MouseFeedback(IntPtr input,Motion motion) {
        MousePacket p;
        uint n=PacketSize;
        if(GetRawInputData(input,0x10000003,out p,ref n,(uint)(8+2*IntPtr.Size))==PacketSize &&
            p.Type==0) {
            motion.Press(((p.ButtonFlags&1)!=0?1:0)|((p.ButtonFlags&4)!=0?2:0)|((p.ButtonFlags&16)!=0?4:0));
            // Give even a press shorter than the idle timer a visible decay.
            if((p.ButtonFlags&1)!=0) motion.Left=Math.Max(motion.Left,.82f);
            if((p.ButtonFlags&4)!=0) motion.Right=Math.Max(motion.Right,.82f);
            if((p.ButtonFlags&0x400)!=0) return p.Delta;
        }
        return 0;
    }
}




