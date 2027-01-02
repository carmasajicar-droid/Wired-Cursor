using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

internal sealed class Metrics {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfo(IntPtr monitor,IntPtr data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettings(string name,int index,IntPtr mode);
    internal static int Refresh(Rectangle rect){
        IntPtr data=Marshal.AllocHGlobal(220);
        try {
            Marshal.WriteInt32(data,104);
            if(!GetMonitorInfo(Native.MonitorFromPoint(rect.Location,2),data))return 0;
            string name=Marshal.PtrToStringUni(IntPtr.Add(data,40));
            Marshal.WriteInt16(data,68,220);Marshal.WriteInt16(data,70,0);
            if(!EnumDisplaySettings(name,-1,data))return 0;
            return Marshal.ReadInt32(data,184);
        } finally {Marshal.FreeHGlobal(data);}
    }
    static readonly string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WiredCursor.debug.log");
    internal static void Log(string value){
        try {
            if(File.Exists(path)&&new FileInfo(path).Length>65536)File.WriteAllText(path,"");
            File.AppendAllText(path,typeof(Metrics).Assembly.GetName().Version.ToString(3)+" "+DateTime.UtcNow.ToString("s")+" "+value+Environment.NewLine);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static void Error(Exception e){
        var b=new StringBuilder(e.GetType().Name);
        var trace=new StackTrace(e,false);
        for(int i=0;i<Math.Min(10,trace.FrameCount);i++)b.Append(" > "+trace.GetFrame(i).GetMethod().Name);
        Log(b.ToString());
    }
    internal int Hz;
    readonly string info;
    readonly double[] times=new double[360];
    int count;long last;float prevSpan;string state="";
    internal Metrics(Rectangle r,float zoom,int i){
        Hz=Refresh(r);
        info="M"+i+" "+r+" "+Math.Round(96*zoom)+"dpi "+Hz+"Hz";
        Log(info);
    }
    internal void Reset(){last=0;prevSpan=0;}
    internal void Frame(Motion m,Settings s){
        long now=Stopwatch.GetTimestamp();
        double ms=(now-last)*1000.0/Stopwatch.Frequency;
        if(last!=0 && ms<500)times[count++%360]=ms;
        last=now;
        var c=m.Cat;
        if(c.Vulpine && (c.Span>27 || float.IsNaN(c.Span) || (prevSpan>0 && Math.Abs(prevSpan-c.Span)>6)))Log("rig anomaly "+c.PoseName+" span="+c.Span);
        prevSpan=c.Span;
        state=Settings.Names[s.SkinId]+" "+c.PoseName+" span="+c.Span.ToString("F1")+" scale="+m.Scale.ToString("F2");
        if(count>0 && count%600==0)Log(Report());
    }
    internal string Report(){
        int n=Math.Min(count,360);
        var a=new double[n];Array.Copy(times,a,n);Array.Sort(a);
        return info+" "+state+(n==0?" —":String.Format(" n={0} p50/95/99 {1:F2}/{2:F2}/{3:F2} ms",n,a[n/2],a[(n-1)*95/100],a[(n-1)*99/100]));
    }
}

// One outstanding tick, owned by the UI thread, no global timer changes.
internal sealed class Pulse:IDisposable {
    [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr CreateWaitableTimerEx(IntPtr attr,string name,uint flags,uint access);
    [DllImport("kernel32.dll")]static extern bool SetWaitableTimer(IntPtr h,ref long time,int period,IntPtr fn,IntPtr arg,bool resume);
    [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int id,IntPtr w,IntPtr l);
    readonly IntPtr target;
    readonly Thread worker;
    volatile bool stopped;
    volatile int rate=120;
    int pending;
    internal static bool Reserve(ref int slot){return Interlocked.Exchange(ref slot,1)==0;}
    internal void Ack(){Interlocked.Exchange(ref pending,0);}
    internal int Rate {get{return rate;}set{rate=value;}}
    internal Pulse(IntPtr h){target=h;worker=new Thread(Run){IsBackground=true};worker.Start();}
    void Run(){
        IntPtr timer=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);
        double next=0;
        try{
            while(!stopped){
                int hz=rate;
                if(hz==0){Thread.Sleep(32);continue;}
                double now=Stopwatch.GetTimestamp()*1.0/Stopwatch.Frequency;
                next=Math.Max(next,now-.001)+1.0/hz;
                long due=-(long)Math.Max(1000,(next-now)*10000000);
                if(timer==IntPtr.Zero || !SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false))
                    Thread.Sleep(Math.Max(1,1000/hz));
                else WaitForSingleObject(timer,250);
                if(!stopped && Reserve(ref pending) && !PostMessage(target,0x8051,IntPtr.Zero,IntPtr.Zero))Ack();
            }
        }finally{if(timer!=IntPtr.Zero)CloseHandle(timer);}
    }
    public void Dispose(){stopped=true;worker.Join();}
}



