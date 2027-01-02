using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class Overlay : NativeWindow, IDisposable
{
    const int HotkeyId=17;
    const int Layered=0x80000, Transparent=0x20, NoActivate=0x08000000, ToolWindow=0x80, Topmost=8;
    readonly Surface surface=new Surface();
    readonly PointerGuard pointer=new PointerGuard(false);
    bool menuOpen,reportOpen;
    internal void Menu(bool open){
        menuOpen=open;
        if(open)pointer.Release();
        else {dirty=true;checkFull=0;}
    }
    void SyncPointer(Native.CursorState cursor,long now){
        // A Mag-hidden cursor can report flags=0 or a null/changed handle.
        // Never retire a healthy lease merely because hiding changed the handle.
        bool valid=visible && !menuOpen && !reportOpen && !settings.Paused && !blocked &&
            motion.Tip==cursor.Position && (cursor.Flags&2)==0 && Native.IsWindowVisible(Handle);
        pointer.Frame(valid,(cursor.Flags&1)!=0);
    }
    readonly Motion motion=new Motion();
    Pulse pulse;
    Metrics[] meters;int current=-1;
    public void Report(){
        string text="Интервалы отправки кадров при движении";
        if(meters!=null)foreach(var m in meters){text+="\n"+m.Report();Metrics.Log(m.Report());}
        reportOpen=true;pointer.Release();
        try{MessageBox.Show(text+"\nWiredCursor.debug.log","Wired Cursor");}
        finally{reportOpen=false;dirty=true;}
    }
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Settings settings;
    readonly Action quit;
    Desktop desktop;
    long previous,lastChange,checkFull,retryAt;
    bool visible,listen,reconfigure=true,blocked,registered,dirty=true;
    int wheel;
    bool taskbar;
    readonly FrameGuard guard=new FrameGuard();
    void Raise(){
        if(!Native.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x53)) throw new System.ComponentModel.Win32Exception();
    }
    void Recover(Exception e){
        Metrics.Error(e);Hide();surface.Recover();reconfigure=true;
        retryAt=clock.ElapsedMilliseconds+1000/guard.Rate;
        pulse.Rate=guard.Rate;
    }
    public string Shortcut {get;private set;}
    public Overlay(Settings options,Action exit) {settings=options;quit=exit;}
    public void Start() {
        CreateHandle(new CreateParams {
            Caption="Wired Cursor",Style=unchecked((int)0x80000000),
            ExStyle=Layered|Transparent|NoActivate|ToolWindow|Topmost,
            X=0,Y=0,Width=1,Height=1
        });
        // Reserve only the explicit exit chord. Do not monitor keyboard input.
        foreach(char key in "QX") {
            if(Native.RegisterHotKey(Handle,HotkeyId,0x4007,key)) {
                registered=true; Shortcut="Ctrl+Alt+Shift+"+key; break;
            }
        }
        if(!registered) throw new InvalidOperationException("Сочетания Ctrl+Alt+Shift+Q и Ctrl+Alt+Shift+X заняты.");
        pulse=new Pulse(Handle);
    }
    void ResetScreen() {
        // An automatic DPI change while straddling a seam must not hide
        // the layer, reset the spring or apply Windows' suggested window size.
        reconfigure=false;
        Desktop next=Native.Displays();
        if(desktop!=null && next.Bounds!=desktop.Bounds){pointer.Release();surface.Release();}
        current=-1;meters=new Metrics[next.Screens.Length];for(int i=0;i<meters.Length;i++)meters[i]=new Metrics(next.Screens[i],next.Zoom[i],i);
        desktop=next;checkFull=0;dirty=true;
    }
    void Hide() {
        pointer.Release();
        if(visible) Native.ShowWindow(Handle,0);
        visible=false;current=-1;
        if(listen) {Native.WheelListen(IntPtr.Zero); listen=false;}
        wheel=0;motion.Reset();dirty=true;
    }
    public void RefreshOptions() {
        if(settings.Paused)pointer.Release();else pointer.ResetRetry();
        dirty=true;
        if(settings.Paused) {pulse.Rate=0;Hide();surface.Release();}
        else {pulse.Rate=120;checkFull=0;}
    }
    static int DisplayRate(int hz){return hz<25?120:Math.Min(144,hz);}
    // Budget one shared layer for the moving pet and the exact hotspot.
    // The stationary emitter and the beam must not pin it to the primary.
    internal static int ActiveRate(Desktop desk,Metrics[] displays,int tip,Motion m){
        int rate=DisplayRate(displays[tip].Hz);
        if(rate==144 || displays.Length==1 || m.Cat==null)return rate;
        var center=m.Cat.Position;
        float radius=48*Cat.SmokeScale*m.Scale*m.CatFactor;
        var pet=new RectangleF(center.X-radius,center.Y-radius,2*radius,2*radius);
        for(int i=0;i<displays.Length;i++)
            if(i!=tip && pet.IntersectsWith(desk.Screens[i]))
                rate=Math.Max(rate,DisplayRate(displays[i].Hz));
        return rate;
    }
    void Frame() {
        if(settings.Paused) return;
        long now=clock.ElapsedMilliseconds;
        if(reconfigure)ResetScreen();
        if(now>=checkFull) {
            bool bar;
            blocked=Native.FullScreen(out bar);checkFull=now+180;
            if(bar && !taskbar && visible && !blocked)Raise();
            taskbar=bar;
        }
        var cursor=new Native.CursorState{Size=Marshal.SizeOf(typeof(Native.CursorState))};
        int screen;
        if(!Native.GetCursorInfo(ref cursor) ||
            (screen=desktop.ActiveScreen(cursor.Position,cursor.Flags,blocked))<0) {
            Hide();pulse.Rate=blocked?5:20;return;
        }
        bool l=Native.GetAsyncKeyState(1)<0,r=Native.GetAsyncKeyState(2)<0,middle=Native.GetAsyncKeyState(4)<0;
        bool busy=(settings.Black || settings.White || settings.Fox) && !pointer.RecentStart && cursor.Cursor!=IntPtr.Zero &&
            (cursor.Cursor==Cursors.WaitCursor.Handle || cursor.Cursor==Cursors.AppStarting.Handle);
        bool changed=middle!=motion.MiddleHeld || busy!=motion.Busy || dirty || cursor.Position!=motion.Tip || wheel!=0 ||
            l!=(motion.Left>0) || r!=(motion.Right>0);
        motion.Busy=busy;
        if(!changed && !motion.Active) {
            if(motion.Cat!=null && motion.Cat.Rest==1) {
                if(now-previous>=28) {
                    motion.Cat.Breathe((now-previous)/1000f);
                    previous=now;
                    surface.Show(Handle,motion,desktop,settings.Alpha,settings.Dock);
                }
            }
            SyncPointer(cursor,now);
            if((motion.Cat!=null && motion.Cat.Rest==1) || now-lastChange>700) pulse.Rate=30;
            return;
        }
        lastChange=now;
        if(screen!=current){current=screen;meters[screen].Reset();Metrics.Log("active M"+screen);}
        float scale=desktop.ScaleAt(screen,settings.Height);
        motion.Step(desktop,screen,scale,cursor.Position,l,r,wheel,(now-previous)/1000f,middle);

        motion.Skin(settings,desktop,(now-previous)/1000f);
        pulse.Rate=motion.Cat!=null && motion.Cat.Rest==1 && !changed?30:ActiveRate(desktop,meters,screen,motion);
        wheel=0;previous=now;dirty=false;
        surface.Show(Handle,motion,desktop,settings.Alpha,settings.Dock);
        meters[screen].Frame(motion,settings);
        if(!visible) {
            Raise();
            visible=true;
            listen=Native.WheelListen(Handle);
        }
        SyncPointer(cursor,now);
    }
    protected override void WndProc(ref Message m) {
        switch(m.Msg) {
            case 0x8051:
                if(pulse!=null){
                    try{if(clock.ElapsedMilliseconds>=retryAt)guard.Tick(Frame,Recover,quit);}
                    finally{pulse.Ack();}
                }
                return;
            case 0x84: m.Result=new IntPtr(-1); return; // HTTRANSPARENT
            case 0x21: m.Result=new IntPtr(3); return;  // MA_NOACTIVATE
            case 0x7e: case 0x1a: reconfigure=true; break;
            case 0x2e0: reconfigure=true;return;
            case 0xff:
                if(listen && visible) {
                    wheel+=Native.MouseFeedback(m.LParam,motion);
                    if(pulse.Rate==30)pulse.Rate=120;
                    if(wheel!=0 || motion.Left>0 || motion.Right>0 || motion.HasPress) dirty=true;
                }
                break;
            case 0x312:
                if(m.WParam.ToInt32()==HotkeyId) quit();
                return;
            case 0x10: quit();return;
        }
        base.WndProc(ref m);
    }
    public void Dispose() {
        pointer.Dispose();
        if(pulse!=null)pulse.Dispose();
        Hide();
        if(registered) Native.UnregisterHotKey(Handle,HotkeyId);
        if(Handle!=IntPtr.Zero) DestroyHandle();
        surface.Dispose();
    }
}

internal sealed class FrameGuard {
    int failures;
    internal int Rate {get{return failures<=2?5:failures<6?2:1;}}
    internal void Tick(Action render,Action<Exception> recover,Action quit){
        try{render();failures=0;}
        catch(Exception e){
            failures++;
            try{recover(e);}catch(Exception cleanup){Metrics.Error(cleanup);quit();return;}
            if(failures>=10)quit();
        }
    }
}

