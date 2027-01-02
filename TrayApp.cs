using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Wired Cursor")]
[assembly: AssemblyDescription("Wired Cursor · Black Smoke · White Smoke · Ink Cat · Smoke Spirit · FOX · FIRE FOX")]
[assembly: AssemblyVersion("0.3.42.0")]

internal sealed class TrayApp : ApplicationContext
{
    readonly Settings settings=new Settings();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly ToolStripMenuItem pause=new ToolStripMenuItem();
    readonly Icon icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    readonly Overlay window;
    public TrayApp() {window=new Overlay(settings,ExitThread);}
    public void Start() {
        string prefs=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WiredCursor.pet");
        settings.Preferences(prefs,false);
        window.Start();
        menu.Items.Add(new ToolStripMenuItem("Wired Cursor   ·   0.3.42"){Enabled=false});
        pause.Click+=delegate {Toggle();};
        menu.Items.Add(pause);
        menu.Items.Add(new ToolStripSeparator());
        Action persist=delegate {settings.Preferences(prefs,true);window.RefreshOptions();};
        menu.Opening+=delegate{window.Menu(true);};
        menu.Closed+=delegate{window.Menu(false);};
        var dock=settings.EdgeOptions(persist);
        var dot=new ToolStripMenuItem("Только точка"){CheckOnClick=true};
        Action syncOptics=delegate{
            dot.Enabled=settings.Laser;
            dot.Checked=settings.Laser && settings.DotOnly;
            dock.Enabled=settings.Laser && !settings.DotOnly;
        };
        dot.Click+=delegate{
            settings.DotOnly=dot.Checked;
            syncOptics();persist();
        };
        syncOptics();
        var opacity=settings.Options("Непрозрачность",new[]{50,70,85,100},false,persist);
        opacity.Enabled=!settings.Solid;if(settings.Solid)opacity.Text="Непрозрачность · 100 %";
        string path=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WiredCursor.laser");
        settings.Spot.Load(path);
        var spot=settings.Spot.Menu(path,window.RefreshOptions);
        var catSizes=settings.CatSizes(delegate {settings.Preferences(prefs,true);window.RefreshOptions();});
        spot.Enabled=settings.Laser;catSizes.Enabled=settings.Laser || settings.Fox;
        menu.Items.Add(settings.Skins(delegate {
            settings.Preferences(prefs,true);spot.Enabled=settings.Laser;catSizes.Enabled=settings.Laser || settings.Fox;
            syncOptics();opacity.Enabled=!settings.Solid;
            opacity.Text=settings.Solid?"Непрозрачность · 100 %":"Непрозрачность";
            window.RefreshOptions();
        }));
        menu.Items.Add(catSizes);menu.Items.Add(dot);menu.Items.Add(spot);
        menu.Items.Add(dock);
        menu.Items.Add("Диагностика",null,delegate {window.Report();});
        menu.Items.Add(settings.Options("Общий размер",new[]{70,88,100,115},true,persist));
        menu.Items.Add(opacity);
        menu.Items.Add(new ToolStripSeparator());
        var exit=new ToolStripMenuItem("Выход");
        exit.ShortcutKeyDisplayString=window.Shortcut;
        exit.Click+=delegate {ExitThread();};
        menu.Items.Add(exit);
        tray.ContextMenuStrip=menu;
        tray.Icon=icon;
        tray.MouseClick+=delegate(object sender,MouseEventArgs e) {if(e.Button==MouseButtons.Left) Toggle();};
        Labels();
        tray.Visible=true;
    }
    void Labels() {
        pause.Text=settings.Paused?"Включить":"Пауза";
        tray.Text="Wired Cursor"+(settings.Paused?" · Пауза":"")+"\nВыход "+window.Shortcut;
    }
    void Toggle() {
        settings.Paused=!settings.Paused;
        window.RefreshOptions();Labels();
    }
    protected override void Dispose(bool disposing) {
        if(disposing) {
            window.Dispose();
            tray.Visible=false;
            tray.Dispose();menu.Dispose();icon.Dispose();
        }
        base.Dispose(disposing);
    }
    [STAThread]
    static int Main(string[] args) {
        AppDomain.CurrentDomain.UnhandledException+=delegate(object src,UnhandledExceptionEventArgs err){if(err.ExceptionObject is Exception)Metrics.Error((Exception)err.ExceptionObject);};
        if(args.Length!=0) {
            if(args.Length==2 && (args[0]=="--guard" || args[0]=="--dry-guard"))
                return PointerGuard.Run(args[1],args[0]=="--dry-guard");
            if(args.Length==1 && args[0]=="--sleep-check")try{return SleepCheck.Run();}catch(Exception e){Metrics.Error(e);return 110;}
            if(args.Length==1 && (args[0]=="--white-check" || args[0]=="--white-sheet"))return WhiteCheck.Run(args[0]=="--white-sheet");
            if(args.Length==1 && args[0]=="--dot-check")try{return DotCheck.Run();}catch(Exception e){Metrics.Error(e);return 125;}
            if(args.Length==1 && args[0]=="--stride")try{return StrideCheck.Run();}catch(Exception e){Metrics.Error(e);return 123;}
                        if(args.Length==1 && args[0]=="--edges")try{return Audit.CheckEdges();}catch(Exception e){Metrics.Error(e);return 109;}
            if(args.Length==1 && args[0]=="--damage")try{return Audit.CheckDamage();}catch(Exception e){Metrics.Error(e);return 109;}
            if(args.Length==1 && args[0]=="--audit")try{return Audit.Run();}catch(Exception e){Metrics.Error(e);return 109;}
            if(args.Length==1 && args[0]=="--fox-turn")try{return Showcase.FoxTurnCheck();}catch(Exception e){Metrics.Error(e);return 100;}
            if(args.Length==1 && args[0]=="--cloud")try{return Showcase.Cloud();}catch(Exception e){Metrics.Error(e);return 97;}
            if(args.Length==1 && args[0]=="--effects")try{return Showcase.Effects();}catch(Exception e){Metrics.Error(e);return 95;}
            if(args.Length==1 && args[0]=="--beta")try{return Showcase.Beta();}catch(Exception e){Metrics.Error(e);return 94;}
            if(args.Length==1 && args[0]=="--gaits")try{return Showcase.Gaits();}catch(Exception e){Metrics.Error(e);return 80;}
            if(args.Length==1 && args[0]=="--flames")try{return Showcase.Flames();}catch(Exception e){Metrics.Error(e);return 34;}
            if(args.Length==1 && args[0]=="--showcase")try{return Showcase.Run();}catch(Exception e){Metrics.Error(e);return 33;}
            if(args.Length==1 && (args[0]=="--pets" || args[0]=="--angles" || args[0]=="--fox" || args[0]=="--vixen")) {try{return Studio.Pets(args[0]=="--angles",args[0]=="--fox",args[0]=="--vixen");}catch{return 3;}}
            if(args.Length==1 && args[0]=="--optics") {try{return Studio.Optics();}catch{return 3;}}
            if(args.Length==1 && args[0]=="--gestures") {try{return Studio.Gestures();}catch{return 3;}}
            if(args.Length!=1 || args[0]!="--preview") return 2;
            try {return Studio.Export();} catch {return 3;}
        }
        bool first;
        using(var mutex=new Mutex(true,@"Local\WiredCursor.Mint.01",out first)) {
            if(!first) return 0;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            try {
                using(var app=new TrayApp()) {
                    Application.ThreadException+=delegate(object sender,ThreadExceptionEventArgs err) {Metrics.Error(err.Exception);Environment.ExitCode=1;app.ExitThread();};
                    app.Start();
                    Application.Run(app);
                }
            } catch(Exception e) {
                Metrics.Error(e);MessageBox.Show("Запуск остановлен.\n"+e.Message,"Wired Cursor",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            }
            return Environment.ExitCode;
        }
    }
}

















