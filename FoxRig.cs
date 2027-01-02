using System;
using System.Drawing;

// The shared drawing shell holds the material, gesture timers and pose outputs.
// Fox locomotion never enters the kitten's Integrate, Plant, Paw or Chase paths.
internal sealed partial class Cat {
    internal sealed class FoxRig {
        internal readonly PointF[] feet=new PointF[4],anchor=new PointF[4];
        internal readonly bool[] support=new bool[4];
        internal float gather,extend,view,sniff,dive,nod,pitch,balance,vertical,brake,cycle,air,dirX,dirY;
        internal float nodV,tailV,flipTime,watch,cooldown,leap=-1,flight,rearm,pace;
        internal int heading=1,sign,flips,up,down,turns,landings,tracks;
        internal bool sideJump;
    }
    internal float FoxTrot {get{return trot;}}
    internal float FoxTurn {get{return turn;}}
    internal readonly FoxRig brush=new FoxRig();

    internal bool FoxStep(Motion m,Desktop desk,float dt) {
        var f=brush;
        float k=m.Scale*m.CatFactor*KittenScale;
        if(!started){
            if(Position.IsEmpty)Position=desk.Contain(new PointF(m.Tip.X-45*k,m.Tip.Y+3*k),k*.72f);
            last=m.Tip;started=true;
        }
        AirTime+=dt;
        float mx=(m.Tip.X-last.X)/k,my=(m.Tip.Y-last.Y)/k;
        inputX=Approach(inputX,Limit(mx/dt,1900),dt,.046f);
        inputY=Approach(inputY,Limit(my/dt,1900),dt,.046f);
        f.flipTime+=dt;f.cooldown=Math.Max(0,f.cooldown-dt);
        if(f.flipTime>.39f){f.flips=0;f.sign=0;}
        if(Math.Abs(inputX)>290 && f.cooldown==0 && !m.Busy){
            int dir=Math.Sign(inputX);
            if(dir!=f.sign && (f.sign==0 || f.flipTime>.08f)){
                if(f.sign!=0)f.flips++;
                f.flipTime=0;f.sign=dir;
                if(f.flips>=3 && f.leap<0){
                    f.watch=.46f;f.cooldown=4;f.flips=0;
                }
            }
        }
        bool moving=last!=m.Tip;
        if(moving && Rest>.65f)wake=.64f;
        quiet=moving || m.Busy || leftTime+rightTime+shockTime+scrollTime>0?0:quiet+dt;
        last=m.Tip;
        busyTime=m.Busy?busyTime+dt:0;
        waiting=busyTime>.16f;
        seat=Approach(seat,waiting?1:0,dt,.125f);
        if(waiting)spin=(spin+dt*6.4f)%6.283185f;
        Gestures(dt);
        wake=Math.Max(0,wake-dt);stretch=(float)Math.Sin(Math.PI*wake/.64);
        int ticks=(int)Math.Ceiling(dt*120);
        for(int i=0;i<ticks;i++)FoxAdvance(m,desk,k,dt/ticks);
        return waiting || Rest<1 || f.leap>=0;
    }
    void FoxAdvance(Motion m,Desktop desk,float k,float dt) {
        var f=brush;
        float dx=(m.Tip.X-Position.X)/k,dy=(m.Tip.Y-Position.Y)/k;
        aimX=Limit(dx,39);aimY=Limit(dy,25);
        float len=Math.Max(1,Length(dx,dy));
        f.rearm=Math.Max(0,f.rearm-dt);
        if(waiting)f.watch=0;
        float ahead=dy+Limit(inputY*.105f,36);
        bool spring=f.watch>0 && f.watch<=dt;
        f.watch=Math.Max(0,f.watch-dt);
        hunt=Approach(hunt,f.watch>0?1:0,dt,.082f);
        if(f.leap<0 && !waiting && (spring || (f.watch==0 && f.rearm==0 && Math.Abs(dy)>27 && Math.Abs(ahead)>54 && Math.Abs(inputY)>Math.Abs(inputX)*1.1f &&
           Math.Abs(ahead)>Math.Abs(dx)*.8f && Math.Abs(inputY)>190 && inputY*dy>0))){
            f.leap=0;f.sideJump=spring;attack=spring;
            if(spring)Pounces++;else if(dy<0)f.up++;else f.down++;
            f.flight=.255f+Math.Min(.145f,len*.00052f);
            float flightRange=Math.Max(1,Length(dx,ahead));
            f.dirX=dx/flightRange;f.dirY=ahead/flightRange;descending=dy>0;
        }
        if(f.leap>=0){
            f.leap+=dt;
            progress=Math.Max(0,Math.Min(1,(f.leap-.105f)/f.flight));
            lift=4*progress*(1-progress);
            float contact=f.leap-.105f-f.flight;
            coil=Smooth(f.leap/.105f)*(1-Smooth(progress*7))+
                .7f*Smooth(contact/.045f)*(1-Smooth((contact-.045f)/.095f));
            if(contact>.14f){f.leap=-1;f.rearm=.3f;attack=false;f.landings++;coil=lift=0;}
        }
        bool jumping=f.leap>=0;
        float sideSpeed=Math.Abs(inputX);
        int desire=sideSpeed>90 && sideSpeed>Math.Abs(inputY)*1.12f?Math.Sign(inputX):
            Math.Abs(dx)>22?Math.Sign(dx):f.heading;
        if(desire!=f.heading && f.watch==0 && !jumping && f.brake<=0){
            f.brake=.13f;f.heading=desire;f.turns++;
        }
        f.brake=Math.Max(0,f.brake-dt);
        face=f.heading;
        turn=Approach(turn,face,dt,.084f);
        float bearing=jumping && !f.sideJump?f.dirY:
            Math.Abs(dy)>21 && Math.Abs(dy)>Math.Abs(dx)*.85f?dy/len:0;
        f.vertical=Approach(f.vertical,bearing,dt,.07f);
        float planar=jumping && !f.sideJump?f.dirX:dx/len;
        yaw=Approach(yaw,Limit(planar,.8f),dt,.09f);
        frontSide=yaw;
        back=Math.Max(0,-f.vertical);toward=Math.Max(0,f.vertical);
        float gap=37-12*hunt;
        float gx=dx-(turn*(1-Math.Abs(f.vertical))+yaw*Math.Abs(f.vertical))*gap;
        float gy=dy+3-f.vertical*25;
        // Constrain the resting point before integration, not the current pose.
        // Projected pursuit still crosses corridors between touching monitors.
        var goal=desk.Contain(new PointF(Position.X+gx*k,Position.Y+gy*k),k*.72f);
        gx=(goal.X-Position.X)/k; gy=(goal.Y-Position.Y)/k;
        float speedGoal=Math.Min(930+450*Sprint,Length(gx,gy)*10);
        float norm=Math.Max(1,Length(gx,gy));
        float rate=.078f;
        if(f.watch>0 || f.brake>.053f || (jumping && f.leap<.105f)){speedGoal=0;rate=.029f;}
        else if(jumping){speedGoal=Math.Min(1200,norm/Math.Max(.052f,(1-progress)*f.flight));rate=.034f;}
        vx=Approach(vx,k*gx/norm*speedGoal,dt,rate);
        vy=Approach(vy,k*gy/norm*speedGoal,dt,rate);
        PointF prev=Position;
        Position=new PointF(prev.X+dt*vx,prev.Y+dt*vy);
        if(desk.Index(Point.Round(Position))<0){
            // Stop only the outward velocity on overshoot at an exposed edge.
            var fit=desk.Contain(Position,0);
            float x=fit.X,y=fit.Y;
            if(x!=Position.X || desk.Index(Point.Round(new PointF(x,prev.Y)))<0){x=prev.X;vx=0;}
            if(y!=Position.Y || desk.Index(Point.Round(new PointF(prev.X,y)))<0){y=prev.Y;vy=0;}
            Position=new PointF(x,y);
            if(desk.Index(Point.Round(Position))<0)Position=desk.Contain(Position,k*.72f);
        }
        float travel=Length(Position.X-prev.X,Position.Y-prev.Y)/k;
        float speed=travel/dt;
        Travel+=travel;
        f.pace=Approach(f.pace,speed,dt,.07f);
        float step=AdvanceStride(speed,travel,dt,jumping);
        run=Approach(run,jumping?0:Smooth(f.pace/42),dt,.048f);
        Rest=Approach(Rest,quiet>1.5f && f.pace<6 && !jumping?1:0,dt,.155f);
        wash=Approach(wash,quiet>.73f && quiet<1.17f && !jumping?1:0,dt,.1f);
        breath+=dt*(2.35f+run);SmokeTime+=dt*(1+.8*run+.65*lift-.68*Rest);
        float stride=strideLength;
        if(!jumping)f.cycle=(f.cycle+step)%1;
        phase=f.cycle*6.2831853f;
        f.gather=gallop*Smooth(((float)Math.Cos(phase-.02f)+.2f)/1.2f);
        f.extend=gallop*Smooth(((float)Math.Cos(phase-2.85f)+.28f)/1.28f);
        // Keep the spine chord current even in the frontal projection.
        float chord=22+2*f.extend-4.8f*f.gather+Math.Max(stretch,Math.Max(0,-scrollPose));
        Span=Span==0?chord:Span+Limit(chord-Span,dt*113);
        f.air=gallop*Smooth((f.cycle-.21f)/.14f)*(1-Smooth((f.cycle-.54f)/.12f));
        f.view=Approach(f.view,Math.Max(Math.Abs(f.vertical),1-Math.Abs(turn)),dt,.032f);
        f.sniff=Approach(f.sniff,quiet>.48f && quiet<1.12f && f.pace<24 && !waiting?1:0,dt,.09f);
        f.dive=Approach(f.dive,attack?Smooth((progress-.48f)*2.1f)*(1-Smooth((f.leap-f.flight-.1f)*10)):0,dt,.035f);
        bounce=run*(.38f+.61f*trot)*(1-(float)Math.Cos(phase*2))+(5.4f+1.4f*Sprint)*f.air;
        f.pitch=2.55f*gallop*(float)Math.Sin(phase-.15f)+coil*1.6f;
        Spring(ref f.nod,ref f.nodV,.66f*bounce+.48f*run*(float)Math.Sin(phase)-f.pitch*.4f,29,.77f,dt);
        Spring(ref f.balance,ref f.tailV,Limit((turn-face)*4+vy/k*.011f+lift*5,7),17,.72f,dt);
        gaze=Approach(gaze,Limit(dy/60,.52f),dt,.105f);
        ear=.25f*(float)Math.Sin(breath)+f.sniff*1.6f*(float)Math.Sin(quiet*13);
        tail[4]=f.balance*.6f+2*hunt*(float)Math.Sin(AirTime*22);
        FoxFeet(m,k,stride,speed,jumping);
    }
    void FoxFeet(Motion m,float k,float stride,float speed,bool jumping){
        var f=brush;
        // Order RH, RF, LH, LF. Opposite pairs share phase in the trot.
        float duty=supportPart;
        for(int i=0;i<4;i++){
            bool fore=(i&1)!=0;
            float offset=(i>=2?.5f:0)+(fore?.25f+.25f*trot:0);
            float landingPhase=(fore?.585f:0)+(i>=2?.057f:0);

            offset+=(landingPhase-offset)*gallop;
            float u=(f.cycle+2-offset)%1;
            float fly=Math.Max(0,(u-duty)/(1-duty));
            float arc=(float)Math.Sin(fly*Math.PI);
            float reach=stride*duty*.5f;
            float x=run*reach*(u<duty?1-2*u/duty:2*Smooth(fly)-1);
            float y=-run*arc*(4+2*trot+4*gallop);
            float spread=f.extend-f.gather;
            x+=(fore?1:-1)*spread*12;
            y-=f.extend*13+f.gather*(fore?6:3);
            if(jumping){
                x=fore?lift*9:-6*lift+9*Smooth(progress*3)*(1-Smooth((progress-.65f)*3));
                y=fore?-lift*4:-lift*8;
            }
            float root=(fore?11:-11)+(i>=2?1.25f:-1.25f);
            if(u>=duty || jumping)liftedEarly[i]=false;
            bool ground=!liftedEarly[i] && (!jumping || (progress>=1 && (fore || f.leap>.16f+f.flight))) && u<duty && f.air<.2f && speed>9 && Math.Abs(turn)>.91f &&
                Math.Abs(f.vertical)<.3f && startle+stretch+wash+Math.Abs(scrollPose)+hunt+Rest<.1f &&
                (!fore || leftPaw+rightPaw<.1f);
            if(ground){
                if(!f.support[i]){
                    f.anchor[i]=new PointF(Position.X+(root+x)*face*k,Position.Y+(12+(i>=2?.65f:-.65f))*k);
                    m.Fox.Contact(f.anchor[i],(float)(Math.Atan2(vy,vx)*180/Math.PI)+90,k);
                    f.tracks++;
                }
                x=(f.anchor[i].X-Position.X)*face/k-root;
                y=(f.anchor[i].Y-Position.Y)/k-12-(i>=2?.65f:-.65f);
                if(Math.Abs(x)>13 || Math.Abs(y)>4){liftedEarly[i]=true;ground=false;x=Limit(x,13);y=Limit(y,4);}
            }
            f.support[i]=ground;f.feet[i]=new PointF(x,y);
        }
    }
}
internal sealed partial class Cat {
    // At a projected reversal the tangent can vanish. GDI+ widening a
    // cubic can then emit a remote miter even with round endpoint caps.
    // Sweep short independent capsules only where the tangent reverses.
    static void FoxStroke(Graphics g,Color color,float width,float x,float y,float a,float b,float c,float d,float u,float v){
        float dx=u-x,dy=v-y;
        if((a-x)*dx+(b-y)*dy>0 && (c-a)*dx+(d-b)*dy>0 && (u-c)*dx+(v-d)*dy>0){
            Curve(g,color,width,x,y,a,b,c,d,u,v);return;
        }
        using(var pen=new Pen(color,width)){
            pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
            float px=x,py=y;
            for(int j=1;j<=8;j++){
                float t=j*.125f,s=1-t;
                float nx=s*s*s*x+3*s*s*t*a+3*s*t*t*c+t*t*t*u;
                float ny=s*s*s*y+3*s*s*t*b+3*s*t*t*d+t*t*t*v;
                if(nx!=px || ny!=py)g.DrawLine(pen,px,py,nx,ny);
                px=nx;py=ny;
            }
        }
    }
    void FoxPose(Graphics g){
        var f=brush;
        g.TranslateTransform(0,coil*3-lift*13+2.7f*hunt);
        if((f.view>.34f || Math.Abs(turn)<.4f) && Rest<.35f && hunt<.2f){
            float depth=Smooth((f.view-.32f)/.58f);
            float projected=turn*(1-depth)+yaw*depth;
            FoxLongitudinal(g,f.vertical<-.34f,Limit(projected,.98f));
            return;
        }
        g.ScaleTransform(turn<0?-1:1,1-.16f*hunt);
        if(Rest>.05f)FoldFox(g);else Vixen(g);
    }

    void FoxLongitudinal(Graphics g,bool away,float side){
        float dir=away?-1:1;
        float z=(float)Math.Sqrt(1-side*side);
        z*=.38f+.62f*Smooth((Math.Abs(brush.vertical)-.28f)/.56f);
        float span=Span-3*z-3*coil+lift;
        float px=-side*span*.48f,py=-5-dir*z*span*.42f+coil-bounce;
        float sx=px+side*span,sy=py+dir*z*span*.78f-brush.pitch;
        float hx=sx+side*6,hy=sy-6+dir*z*4+brush.nod+1.5f*tuck;
        float push=Smooth(progress*9)*(1-Smooth((progress-.12f)*5));
        float fold=Smooth((progress-.1f)*4)*(1-Smooth((progress-.67f)*3));
        float reach=Smooth(progress*4)*(1-Smooth((progress-.74f)*4));
        if(brush.leap<0)push=fold=reach=0;
        float tip=px-side*25-8*z+brush.balance;
        BrushTail(g,px,py,px-side*9,py-dir*13*z,tip+6,py-dir*21*z,tip-4*z,py-dir*20*z+2*(float)Math.Sin(breath));
        for(int pass=0;pass<2;pass++){
            bool fore=away?pass==0:pass==1;
            for(int j=-1;j<=1;j+=2){
                int i=(fore?1:0)+(j>0?2:0);
                float strike=fore?(j>0?leftPaw:rightPaw):0;
                float rx=(fore?sx:px)+j*5.2f,ry=fore?sy:py;
                float drive=fore?reach*14+strike*10:-push*10+fold*4;
                float offset=brush.feet[i].X*.55f+drive;
                float tx=rx+side*offset+j*(1.3f+lift);
                float ty=ry+10+dir*z*offset+brush.feet[i].Y*.45f-fold*(fore?2:5);
                float joint=rx+j*2+side*(fore?-3:3);
                FoxStroke(g,C(fore?Ginger:Chestnut),5.2f,rx,ry,joint,ry+5,tx-j,ty-4,tx,ty);
                Oval(g,Cream,tx-2.7f,ty-1.6f,5.4f,3.8f);
            }
            if(pass==0){
                FoxStroke(g,C(Ginger),16,px,py,px,py-4,sx,sy-4,sx,sy);
                if(away){
                    for(int i=-1;i<=1;i+=2)FeltEar(g,hx+i*6,hy-5+2*tuck,i,false);
                    Oval(g,Ginger,hx-10,hy-8,20,16);
                    g.FillEllipse(Plush.Nap,hx-10,hy-8,20,16);
                }
                Oval(g,Ginger,px-9,py-9,18,17);
                g.FillEllipse(Plush.Nap,px-9,py-9,18,17);
            }
        }
        if(!away){
            g.TranslateTransform(hx,hy-3*scrollPose);g.ScaleTransform(1.13f,1.08f);FoxHead(g,side,0);
        }
    }
}










