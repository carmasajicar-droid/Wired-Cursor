using System;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A separate process owns the temporary magnification cursor flag.
// Never edits the cursor scheme. Parent and child exchange a per-launch nonce through a private pipe.
sealed class PointerGuard:IDisposable {
 [DllImport("Magnification.dll")] static extern bool MagInitialize();
 [DllImport("Magnification.dll")] static extern bool MagUninitialize();
 [DllImport("Magnification.dll")] static extern bool MagShowSystemCursor(bool show);
 [DllImport("user32.dll")]static extern bool GetCursorInfo(ref CursorState c);
 [StructLayout(LayoutKind.Sequential)]struct CursorState{public int size,flags;public IntPtr h;public int x,y;}
 readonly bool dry;
 readonly object gate=new object();
 Process child,retiring;
 bool busy,closing,disposed,owned;
 public volatile bool fallback;
 public int starts,releases;
 public bool dryRestored;
 internal bool injectFailure;
 long lastFrame,nextLaunch,lastLaunch,nextBeat;
 public PointerGuard(bool test){dry=test;}
 int failures;
 long retryAt;
 void Failed(){
  lock(gate){
   if(fallback)return;
   fallback=true;
   failures++;
   retryAt=Stopwatch.GetTimestamp()+Stopwatch.Frequency*(1L<<Math.Min(4,failures-1));
   Metrics.Log("guard fallback attempt "+failures);
  }
 }
 public void ResetRetry(){lock(gate){failures=0;retryAt=0;fallback=false;}}
 internal bool BackoffProbe(){
  if(!dry)return false;
  Failed();Arm();bool ok=fallback&&!busy;
  ResetRetry();return ok&&!fallback;
 }
 // Exact same state transition is used by live frames and dry regression.
 internal bool RecentStart {
  get{lock(gate){return lastLaunch!=0&&Stopwatch.GetTimestamp()-lastLaunch<Stopwatch.Frequency;}}
 }
 internal void Frame(bool usable,bool showing){
  if(!usable){Release();return;}
  if(showing)Arm();else lock(gate){lastFrame=Stopwatch.GetTimestamp();}
  long now=Stopwatch.GetTimestamp();
  if(now>=nextBeat){nextBeat=now+Stopwatch.Frequency*180/1000;Beat();}
 }
 public void Arm(){
  lock(gate){
   lastFrame=Stopwatch.GetTimestamp();
   if(disposed||closing||busy||child!=null||lastFrame<nextLaunch)return;
   if(fallback&&(failures>=5||Stopwatch.GetTimestamp()<retryAt))return;
   fallback=false;
   lastLaunch=lastFrame;nextLaunch=lastFrame+Stopwatch.Frequency*3/2;
   busy=true;ThreadPool.QueueUserWorkItem(delegate{StartChild();});
  }
 }
 void StartChild(){
  Process local=null;
  bool ready=false;
  try{
   if(dry && injectFailure){injectFailure=false;throw new IOException();}
   var token=Guid.NewGuid().ToString("N");
   var psi=new ProcessStartInfo(Application.ExecutablePath,(dry?"--dry-guard ":"--guard ")+token){
    UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,WindowStyle=ProcessWindowStyle.Hidden};
   local=Process.Start(psi);starts++;
   var hello=local.StandardOutput.ReadLineAsync();
   if(!hello.Wait(1500)||hello.Result!="waiting")throw new IOException();
   lock(gate){
    if(closing || disposed || (!dry && Stopwatch.GetTimestamp()-lastFrame>Stopwatch.Frequency/3))
        throw new OperationCanceledException();
   }
   local.StandardInput.WriteLine(token);
   var response=local.StandardOutput.ReadLineAsync();
   ready=response.Wait(1200)&&response.Result=="ready";
   if(ready){Metrics.Log("guard ready");}
  }catch(OperationCanceledException){}catch(Exception e){Metrics.Log("guard startup "+e.GetType().Name);}
  lock(gate){
   if(!ready && !closing && !disposed)Failed();else if(ready&&!closing)failures=0;
   owned=ready;
   if(ready&&!closing&&!disposed)child=local;
   else retiring=local;
  }
  FinishIO();
 }
 public void Beat(){
  lock(gate){
   if(disposed||busy||closing||child==null)return;
   var proc=child;busy=true;
   ThreadPool.QueueUserWorkItem(delegate{
    try{if(proc.HasExited)throw new IOException();proc.StandardInput.WriteLine(".");}
    catch(Exception e){Failed();Metrics.Log("guard heartbeat "+e.GetType().Name);Release();}
    finally{FinishIO();}
   });
  }
 }
 public void Release(){
  lock(gate){
   if(closing)return;
   var local=Interlocked.Exchange(ref child,null);
   if(local==null&&!busy)return;
   closing=true;
   nextLaunch=Math.Max(nextLaunch,Stopwatch.GetTimestamp()+Stopwatch.Frequency/2);
   if(local!=null)retiring=local;
   Metrics.Log("guard release requested");
   if(!busy){busy=true;ThreadPool.QueueUserWorkItem(delegate{FinishIO();});}
  }
 }
 // Only the current worker can reach Retire. It never waits under gate.
 void FinishIO(){
  Process proc;
  lock(gate){
   proc=Interlocked.Exchange(ref retiring,null);
   if(proc==null){busy=closing=false;Monitor.PulseAll(gate);return;}
   closing=true;
  }
  try{Retire(proc);}
  finally{lock(gate){busy=closing=false;Monitor.PulseAll(gate);}}
 }
 void Retire(Process proc){
  bool restored=false;
  try{

   try{proc.StandardInput.Close();}catch(IOException){Metrics.Log("guard disconnected");}
   if(proc.WaitForExit(1250)&&proc.ExitCode==0){
    if(dry){dryRestored=proc.StandardOutput.ReadLine()=="restored";restored=dryRestored;}
    else restored=true;
   }
  }catch(Exception ex){Metrics.Log("guard shutdown "+ex.GetType().Name);}
  finally{
   if(!restored){
    Failed();
    if(!dry && owned)try{
     if(MagInitialize())try{restored=MagShowSystemCursor(true);}finally{MagUninitialize();}
    }catch(Exception ex){Metrics.Log("guard fallback "+ex.GetType().Name);}
   }
   string status=restored?(dry?"dry-restored":"system"):"restore-unconfirmed";
   Metrics.Log("guard release "+status);
   releases++;proc.Dispose();
  }
 }
 internal bool WaitIdle(){
  lock(gate){if(busy)Monitor.Wait(gate,3500);return !busy;}
 }
 public void Dispose(){
  lock(gate){disposed=true;}
  Release();
  // No UI waits. On process termination the watchdog also detects EOF.
 }
 public bool SimulateStall(){
  if(!dry||!WaitIdle())return false;
  Process p;lock(gate){p=child;}
  if(p==null||!p.WaitForExit(3500))return false;
  Release();return WaitIdle()&&dryRestored;
 }
 public static int Run(string nonce,bool test){
  if(nonce.Length!=32 || !Console.IsInputRedirected || !Console.IsOutputRedirected)return 2;
  Console.WriteLine("waiting");Console.Out.Flush();
  var request=Console.In.ReadLineAsync();
  if(!request.Wait(2000)||request.Result!=nonce)return 0;
  bool init=false,hidden=false;int result=0;
  try{
   if(!test){
    CursorState c=new CursorState{size=Marshal.SizeOf(typeof(CursorState))};
    if(!GetCursorInfo(ref c)||(c.flags&1)==0||(c.flags&2)!=0||!(init=MagInitialize()))return 0;
    if(!MagShowSystemCursor(false))return 0;
   }
   hidden=true;
   Console.WriteLine("ready");Console.Out.Flush();
   using(var alert=new AutoResetEvent(false)){
    int ended=0;
    var reader=new Thread(delegate(){
     try{while(Console.ReadLine()==".")alert.Set();}catch{}
     Interlocked.Exchange(ref ended,1);try{alert.Set();}catch{}
    }){IsBackground=true};
    reader.Start();
    while(alert.WaitOne(1500)&&Volatile.Read(ref ended)==0){}
   }
  }finally{
   if(hidden&&!test){
    result=1;
    for(int i=0;i<3;i++){if(MagShowSystemCursor(true)){result=0;break;}Thread.Sleep(50);}
   }
   if(init)MagUninitialize();
   if(test&&hidden){Console.WriteLine("restored");Console.Out.Flush();}
  }
  return result;
 }
}

