using System;
using System.Drawing;

internal sealed class Motion
{
    public float Left,Right,Wheel,Tilt,Sway;
    float speed,side,roll,offsetX,offsetY;
    Point previous;
    public Point Tip;
    public PointF Centre;
    public float Scale;
    public bool Active;
    internal bool DotOnly,Busy,Spirit,Ink,Black,White;
    internal Laser Spot=new Laser();
    internal float Scatter,MountScale;
    // Rising edges are consumed once per visual frame. A raw press that
    // starts and ends between two polls must survive until the next tick.
    int edges,held;
    internal void Press(int mask) {edges|=mask;}
    internal bool HasPress {get{return edges!=0;}}
    internal bool MiddleHeld {get{return (held&4)!=0;}}
    internal Fox Fox;
    internal int Fire;
    internal readonly Drops InkTrail=new Drops();
    internal Cat Cat;
    internal float CatFactor=1;
    internal void Skin(Settings settings,Desktop desk,float dt) {
        MountScale=desk.ScaleAt(0,settings.Height);
        DotOnly=settings.Laser && settings.DotOnly;Spot=settings.Spot;Fire=settings.Fire;Spirit=settings.Spirit;Ink=settings.Ink;Black=settings.Black;White=settings.White;
        float target=settings.CatPercent/100f;
        CatFactor=Cat==null && Fox==null?target:Ease(CatFactor,target,Clamp(dt,.001f,.04f),.085f);
        Active|=(settings.Laser || settings.Fox) && CatFactor!=target;
        if(settings.Fox && (Fox==null || Fox.Fire!=Fire))Fox=new Fox{Fire=Fire};
        UpdateCat(true,desk,dt);
        Active|=InkTrail.Step(this,dt);
        if(settings.Fox) {

            Active|=Fox.Step(this,Clamp(dt,.001f,.05f));
        } else Fox=null;
    }
    internal void UpdateCat(bool laser,Desktop desktop,float dt) {
        int buttons=edges;edges=0;
        if(!laser) {Cat=null;return;}
        if(Cat==null) Cat=new Cat();
        bool isFox=Fire!=0 || (!White&&!Black&&!Ink&&!Spirit);
        if(Cat.Vulpine!=isFox)Cat=new Cat{Position=Cat.Position,Vulpine=isFox};
        Cat.Liquid=Ink;
        Cat.React(buttons);
        dt=Clamp(dt,.001f,.04f);
        Cat.SampleDash(this,dt);
        Active|=isFox?Cat.FoxStep(this,desktop,dt):Cat.Step(this,desktop,dt);
        Cat.TrackSleep(this,buttons!=0 || held!=0);
    }
    bool started;
    static float Clamp(float x,float min,float max) {return Math.Max(min,Math.Min(max,x));}
    static float Ease(float a,float b,float dt,float tau) {
        float v=b+(a-b)*(float)Math.Exp(-dt/tau);
        return Math.Abs(v-b)<.004f?b:v;
    }
    public void Reset() {edges=held=0;Busy=false;InkTrail.Clear();Fox=null;Cat=null;started=false; speed=roll=Tilt=Sway=Wheel=Left=Right=0;}
    public void Step(Size area, float scale, Point pos, bool l,bool r, int scroll,float dt) {
        Step(new Desktop(area),0,scale,pos,l,r,scroll,dt);
    }
    public void Step(Desktop desktop,int screen,float requested,Point pos,bool l,bool r,int scroll,float dt,bool middleDown=false) {
        int now=(l?1:0)|(r?2:0)|(middleDown?4:0);
        edges|=now & ~held;
        held=now;
        if(scroll!=0) edges|=scroll>0?8:16;
        Tip=pos;
        float transition=Clamp(dt,.001f,.02f);
        Scale=started?Ease(Scale,requested,transition,.115f):requested;
        float scale=Scale;
        Rectangle travel=desktop.Travel(pos,screen,scale);
        int middle=travel.Left+travel.Width/2;
        bool first=!started;
        dt=Clamp(dt,.001f,.06f);
        if(!started) {previous=pos; side=pos.X>middle?-1:1; started=true;}
        float dx=(pos.X-previous.X)/scale;
        speed=Ease(speed,Clamp(dx/dt,-1800,1800),dt,.075f);
        Tilt=Ease(Tilt,speed*.004f,dt,.055f);
        Sway=Ease(Sway,-speed*.061f,dt,.14f);
        Left=Ease(Left,l?1:0,dt,l?.012f:.081f);
        Right=Ease(Right,r?1:0,dt,r?.012f:.081f);
        roll=Clamp(roll+scroll/120f*.86f,-3,3);
        float next=Ease(roll,0,dt,.105f); Wheel=(Wheel+roll-next)%1; roll=next;
        // Move clear of the tip before the shell meets the taskbar.
        float nearBottom=Clamp((pos.Y+158*scale-travel.Bottom)/(36*scale),0,1);
        nearBottom=nearBottom*nearBottom*(3-2*nearBottom);
        float target=side>=0?1:-1;
        if(pos.X>travel.Right-126*scale) target=-1;
        if(pos.X<travel.Left+126*scale) target=1;
        if(nearBottom==0) target=pos.X>middle?-1:1;
        side=Ease(side,target,dt,.065f);
        float cx=pos.X+scale*(14*(1-nearBottom)+side*66*nearBottom);
        float wantX=Clamp(cx,travel.Left+56*scale,travel.Right-56*scale)-pos.X;
        float wantY=Math.Min(68*scale,travel.Bottom-76*scale-pos.Y);
        // Only ease offsets. The actual pointer delta is always applied in full.
        offsetX=first?wantX:Ease(offsetX,wantX,transition,.058f);
        offsetY=first?wantY:Ease(offsetY,wantY,transition,.058f);
        Centre=desktop.Contain(new PointF(pos.X+offsetX,pos.Y+offsetY),scale);
        float distance=(float)Math.Sqrt((double)(pos.X-previous.X)*(pos.X-previous.X)+(double)(pos.Y-previous.Y)*(pos.Y-previous.Y));
        Scatter=Ease(Scatter,Math.Min(1,distance/(dt*700)),dt,.14f);
        previous=pos;
        Active=Scatter!=0 || speed!=0 || Tilt!=0 || Sway!=0 || Left!=(l?1:0) || Right!=(r?1:0) || roll!=0 ||
               side!=target || Scale!=requested || offsetX!=wantX || offsetY!=wantY;
    }
}




