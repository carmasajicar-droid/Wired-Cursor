using System;
using System.Drawing;

// Time integration only. Neither rendering nor frame count drives the rig.
internal sealed partial class Cat
{
    // Anatomical dimensions are shared with rendering and stance IK.
    const float KittenScale=.68f,Ground=12,Fore=9,Rear=-10;
    internal float tuck;
    void WindPose(float speed,float dt){
        float target=waiting?0:Smooth((speed-138)/255);
        tuck=Approach(tuck,target,dt,target>tuck?.087f:.17f);
    }
    float playClock,bat,wiggle,burst,wait;
    internal float Bat {get{return bat;}}
    readonly Random variation=new Random();
    readonly PointF[] feet=new PointF[4];
    readonly PointF[] contacts=new PointF[4];
    readonly bool[] stance=new bool[4];
    readonly float[] tail=new float[5],tailVelocity=new float[5];
    float vx,vy,accel,ear,earTarget,earClock,gaze,bounce,verticalSpeed;
    float strideCycle,breath,napDelay;
    internal float Wash {get{return wash;}}
    internal float Stretch {get{return stretch;}}
    internal float Travel {get;private set;}
    internal int Contacts {get;private set;}
    internal int Holds {get;private set;}
    internal float Slip {get;private set;}
    static float Limit(float v,float max) {return Math.Max(-max,Math.Min(max,v));}
    static float Length(float x,float y) {return (float)Math.Sqrt(x*x+y*y);}
    static float Smooth(float v) {v=Math.Min(1,Math.Max(0,v));return v*v*(3-2*v);}
    float Range(float a,float b) {return a+(float)variation.NextDouble()*(b-a);}
    static void Spring(ref float x,ref float velocity,float goal,float omega,float damping,float dt) {
        velocity+=((goal-x)*omega*omega-2*damping*omega*velocity)*dt;
        x+=velocity*dt;
    }
    // The settled rig only needs a slow breathing clock; keep feet fixed.
    internal double AirTime;
    internal void Breathe(float elapsed) {
        AirTime+=Math.Min(.25f,elapsed);
        SmokeTime+=Math.Min(.25f,elapsed)*.32;
        breath=(breath+Math.Min(.25f,elapsed)*2.35f)%6.2831853f;
    }
    // Track only the current filtered bearing and a short reversal count.
    float inputX,inputY,axisX,axisY,legTravel,sinceTurn,lockout,still;
    int reversals;
    bool armed=true,vertical;
    internal float gallop,hunt;
    internal bool descending,attack;
    internal int Pounces;
    float hold,delay,look;
    void Sense(Motion m,float dt) {
        float s=m.Scale*KittenScale*m.CatFactor;
        float dx=started?(m.Tip.X-last.X)/s:0,dy=started?(m.Tip.Y-last.Y)/s:0;
        inputX=Approach(inputX,Limit(dx/dt,2200),dt,.048f);
        inputY=Approach(inputY,Limit(dy/dt,2200),dt,.048f);
        float speed=Length(inputX,inputY);
        sinceTurn+=dt;lockout=Math.Max(0,lockout-dt);
        still=speed<100?still+dt:0;
        if(still>.4f && lockout==0)armed=true;
        if(sinceTurn>.34f) {reversals=0;axisX=axisY=legTravel=0;}
        if(speed>320 && armed && !m.Busy) {
            float x=inputX/speed,y=inputY/speed;
            if(axisX*x+axisY*y<-.58f && legTravel>28 && sinceTurn>.055f) {
                reversals++;axisX=axisY=legTravel=0;
                if(reversals>=3 && lockout==0 && clock<0) {
                    hold=.63f;armed=false;reversals=0;lockout=2.2f;playClock=0;
                }
            }
            if(legTravel==0) {axisX=x;axisY=y;sinceTurn=0;}
            legTravel+=Length(dx,dy);
        }
        if(m.Busy)hold=0;
        vertical=Math.Abs(inputY)>(vertical?.68f:1.04f)*Math.Abs(inputX) && Math.Abs(inputY)>(vertical?105:215);
    }
    internal bool Step(Motion m,Desktop desktop,float dt) {
        Sense(m,dt);AirTime+=dt;
        int count=Math.Max(1,(int)Math.Ceiling(dt*120));
        for(int i=0;i<count;i++) Integrate(m,desktop,dt/count);
        // Subpixel spring residue must not keep the full-rate loop awake.
        if(!m.Busy && seat==0 && back==0 && toward==0 && Rest==1 && quiet>napDelay) {
            vx=vy=run=0;
            return false;
        }
        return true;
    }
    // Screen XY is the carpet. Height is an independent local arc.
    internal float back,yaw,coil,lift,progress;
    internal float toward,seat;
    internal bool waiting;
    float busyTime,spin;
    internal float frontSide;
    float clock=-1,duration,impulse,heading;
    bool Chase(float dx,float up,float dt) {
        delay=Math.Max(0,delay-dt);
        bool fire=hold>0 && hold<=dt;
        hold=Math.Max(0,hold-dt);
        hunt=Approach(hunt,hold>0?1:0,dt,hold>0?.09f:.058f);
        bool jump=vertical && Math.Abs(up)>48 && Math.Abs(up)>Math.Abs(dx)*.54f && inputY*up<0;
        if(clock<0 && !waiting && (fire || (hold==0 && delay==0 && jump))) {
            attack=fire;if(fire)Pounces++;
            descending=up<0;
            clock=fire?.12f:0;playClock=0;
            heading=Limit(dx/Math.Max(1,Length(dx,up)),.88f);
        }
        bool active=clock>=0;
        if(active) {
            clock+=dt;
            if(clock<=.14f || Math.Abs(up)>45) heading=Limit(dx/Math.Max(1,Length(dx,up)),.88f);
            if(duration==0 && clock>=.14f) {
                duration=.32f+.14f*Math.Min(1,Length(dx,up)/300);
                impulse=Math.Min(20,9+Math.Abs(up)*.04f+(attack?7:0));
            }
            progress=duration==0?0:Math.Min(1,(clock-.14f)/duration);
            lift=4*progress*(1-progress);
            float settle=Math.Max(0,clock-.14f-duration);
            coil=Smooth(clock/.14f)*(1-Smooth(progress*5))
                +.65f*Smooth(settle/.05f)*(1-Smooth((settle-.05f)/.12f));
            if(settle>=.17f) {clock=-1;duration=0;delay=.22f;attack=false;}
        }
        back=Approach(back,active && !descending && !attack?1:0,dt,active?.043f:.105f);
        yaw=Approach(yaw,active?heading:face,dt,.065f);
        return active;
    }
    internal float leftPaw,rightPaw,startle,scrollPose;
    float leftTime,rightTime,shockTime,scrollTime,scrollSign,landing,aimX,aimY;
    internal void React(int buttons) {
        if(buttons==0)return;
        quiet=0;playClock=0;wait=.54f;
        if((buttons&1)!=0)leftTime=.44f;
        if((buttons&2)!=0)rightTime=.44f;
        if((buttons&4)!=0 && shockTime<=0)shockTime=.48f;
        if((buttons&24)!=0) {scrollSign=(buttons&8)!=0?1:-1;scrollTime=.52f;}
    }
    static float Slap(float time) {
        float t=.44f-time;
        return Smooth(t/.16f)*(1-Smooth((t-.21f)/.23f));
    }
    void Gestures(float dt) {
        if(waiting || seat>.45f) {leftTime=rightTime=shockTime=scrollTime=0;}
        leftTime=Math.Max(0,leftTime-dt);rightTime=Math.Max(0,rightTime-dt);
        leftPaw=Approach(leftPaw,Slap(leftTime),dt,.019f);
        rightPaw=Approach(rightPaw,Slap(rightTime),dt,.019f);
        shockTime=Math.Max(0,shockTime-dt);
        float elapsed=.48f-shockTime;
        float u=Math.Min(1,Math.Max(0,(elapsed-.045f)/.29f));
        startle=4*u*(1-u);
        landing=Smooth(elapsed/.04f)*(1-Smooth(u*6))+
            Smooth((elapsed-.335f)/.045f)*(1-Smooth((elapsed-.38f)/.1f));
        scrollTime=Math.Max(0,scrollTime-dt);
        scrollPose=Approach(scrollPose,scrollSign*Smooth(scrollTime/.36f),dt,.075f);
    }
    void Integrate(Motion m,Desktop desktop,float dt) {
        float s=m.Scale*m.CatFactor*KittenScale;
        Point tip=m.Tip;
        if(!started) {
            Position=desktop.Contain(new PointF(tip.X-80*s,tip.Y+20*s),s*.72f);
            last=tip;started=true;napDelay=Range(1.33f,1.52f);
        }
        Gestures(dt);
        busyTime=m.Busy?busyTime+dt:0;
        waiting=busyTime>.16f;
        seat=Approach(seat,waiting?1:0,dt,waiting?.14f:.105f);
        if(waiting) spin=(spin+dt*6.4f)%6.283185f;
        if(Rest>.6f && wake<=0 && quiet>1 && (tip!=last)) {
            wake=.64f;napDelay=Range(1.33f,1.52f);
        }
        wake=Math.Max(0,wake-dt);
        stretch=(float)Math.Sin(Math.PI*wake/.64);
        quiet=tip!=last || waiting?0:quiet+dt;last=tip;
        float dx=(tip.X-Position.X)/s;
        if(Math.Abs(dx)>18 && (clock<0 || attack) && hold<=0) face=dx<0?-1:1;
        turn=Approach(turn,waiting?0:face,dt,.104f);
        float down=(tip.Y-Position.Y)/s;
        bool chase=Chase(dx,waiting?0:-down,dt);
        // Keep the head facing the viewer through a downward stride.
        float bearing=(dx+inputX*.045f)/Math.Max(1,Length(dx+inputX*.045f,down+inputY*.045f));
        look=Approach(look,Limit(dx/38,1),dt,.08f);
        float approach=!chase && down>8 ? Smooth((down-8)/25)*Smooth((.94f-Math.Abs(bearing))/.34f):0;
        if(chase && descending && !attack)approach=1;
        if(hold>0)approach=0;
        toward=Approach(toward,approach,dt,approach>toward?.055f:.12f);
        frontSide=Approach(frontSide,chase && descending?heading:toward>.15f?bearing:face,dt,.078f);
        float stand=(1-back)*face*(38-6*bat)+back*yaw*31;
        stand+=(frontSide*27-stand)*toward;
        PointF target=desktop.Contain(new PointF(tip.X-stand*s,tip.Y+(4+back*(25-14*Math.Abs(yaw))-12*toward)*s),s*.72f);
        float x=target.X-Position.X,y=target.Y-Position.Y;
        aimX=Limit(dx,39);aimY=Limit(down,25);
        float distance=Length(x,y)/s;
        // A short bout of pawing only when within reach. Quiet time still
        // advances, so this cannot keep the kitten awake indefinitely.
        wait-=dt;
        if(!waiting && !chase && wait<=0 && wake<=0 && distance<14 && quiet<.34f && Rest<.1f) {
            burst=Range(.31f,.45f);playClock=burst;wait=Range(.85f,1.45f);
        }
        playClock=Math.Max(0,playClock-dt);
        float u=burst>0?1-playClock/burst:1;
        float pulse=(float)Math.Sin(2*Math.PI*u);
        bat=Approach(bat,playClock>0?pulse*pulse*(1-.35f*u):0,dt,.026f);
        wiggle=Approach(wiggle,playClock>0?pulse:0,dt,.045f);
        float groom=!chase && quiet>.5f && quiet<1.3f && distance<6 ?
            (float)Math.Sin((quiet-.5f)*Math.PI/.8f):0;
        wash=Approach(wash,groom,dt,.075f);
        stalk=Approach(stalk,quiet<.45f && distance>6 && distance<58?1:0,dt,.11f);
        Rest=Approach(Rest,!chase && quiet>napDelay && distance<2?1:0,dt,leftTime+rightTime+shockTime+scrollTime>0?.048f:.16f);
        float oldVx=vx,oldVy=vy;
        float rate=(12-stalk*3)*(1-.56f*stretch);
        float ax=x*rate*rate-1.88f*rate*vx,ay=y*rate*rate-1.88f*rate*vy;
        if(chase) {
            // Gather, drive along the current bearing, brake as paws reach.
            float drive=clock<.14f?0:9+12*Smooth(progress*2.7f);
            float drag=clock<.14f?22:drive*1.94f;
            ax=x*drive*drive-drag*vx;
            ay=y*drive*drive-drag*vy;
        }
        if(hold>0){ax=-vx*36;ay=-vy*36;}
        float cap=Math.Min(1,12500*s/Math.Max(1,Length(ax,ay)));
        vx+=ax*cap*dt;vy+=ay*cap*dt;
        float speed=Length(vx,vy)/s;

        float limit=1350+Sprint*260;if(speed>limit){vx*=limit/speed;vy*=limit/speed;}
        PointF prev=Position;
        Position=new PointF(prev.X+vx*dt,prev.Y+vy*dt);
        if(desktop.Index(Point.Round(Position))<0) Position=desktop.Contain(Position,s*.72f);
        float mx=(Position.X-prev.X)/s,my=(Position.Y-prev.Y)/s;
        float travel=Length(mx,my);
        Travel+=travel;
        accel=Approach(accel,Limit(((vx-oldVx)*face+(vy-oldVy)*.35f)/(dt*s*4200),1),dt,.06f);
        float cadence=AdvanceStride(speed,travel,dt,chase || hold>0);
        run=Approach(run,chase || hold>0?0:Smooth(speed/112),dt,.068f);
        lean=Approach(lean,Limit(vy/(460*s),1),dt,.08f);
        gaze=Approach(gaze,Limit((float)Math.Atan2((tip.Y-Position.Y)/s+12,Math.Max(12,Math.Abs(dx)-15)),.68f),dt,.075f);
        earClock-=dt;
        if(earClock<=0) {
            earTarget=Range(-1,1);earClock=Range(.42f,1.16f);
        }
        ear=Approach(ear,earTarget,dt,.11f);
        SmokeTime+=dt*(1+.8*run+.65*lift-.68*Rest);
        breath+=dt*(2.7f+1.6f*run);


        strideCycle=(strideCycle+cadence)%1;
        phase=strideCycle*6.2831853f;
        Spring(ref nod,ref nodVelocity,Limit((bounce-1)*run+.48f*accel,1.5f),24,.82f,dt);
        fluid=Liquid?Limit(1.7f*accel+run*1.6f*(float)Math.Sin(phase),2.6f):0;
        Spring(ref bounce,ref verticalSpeed,run*(1-(float)Math.Cos(phase*2))*(.62f+.55f*trot+.92f*gallop+.4f*Sprint*gallop)+.35f*(float)Math.Sin(breath),39,.77f,dt);
        for(int i=0;i<tail.Length;i++) {
            float goal=i==0?accel*4+wiggle*3+ear*1.6f+lean*3:tail[i-1];
            Spring(ref tail[i],ref tailVelocity[i],goal,23-i*2,.68f,dt);
        }
        Plant(speed,dt,s);
    }
    // Local offsets cancel the actual world displacement during stance.
    // In swing the paw passes over the floor and anticipates the landing.
    float FootCycle(int i) {
        float walk=((i==0 || i==3)?0:.5f)+(i%2==1?(.21f-.19f*(trot+gallop)):0);

        float bound=(i%2==1?.47f:0)+(i>=2?.105f:0);
        return (strideCycle+walk+(bound-walk)*gallop)%1;
    }
    void Plant(float speed,float dt,float scale) {
        float support=supportPart;
        for(int i=0;i<4;i++) {
            float t=FootCycle(i);
            float dir=turn<0?-1:1;
            var p=feet[i];
            bool track=clock<0 && Math.Abs(turn)>.96f && speed>2 && Rest==0 && stretch==0 && wash==0 && bat==0;
            if(t>=support || !track)liftedEarly[i]=false;
            bool plant=track && t<support && !liftedEarly[i];
            if(plant) {
                float hip=(i%2==1?Fore:Rear)+(i>=2?3:-3);
                float rise=1-.1f*stalk;
                if(!stance[i]) {
                    contacts[i]=new PointF(Position.X+(hip+p.X)*dir*scale,
                        Position.Y+(1.2f*stalk+(Ground+p.Y)*rise)*scale);
                    Contacts++;
                } else {
                    p.X=(contacts[i].X-Position.X)*dir/scale-hip;
                    p.Y=((contacts[i].Y-Position.Y)/scale-1.2f*stalk)/rise-Ground;
                    float travelLimit=Length(p.X,p.Y);
                    if(travelLimit>11){
                        float ratio=11/travelLimit;
                        feet[i]=new PointF(p.X*ratio,p.Y*ratio);
                        liftedEarly[i]=true;stance[i]=false;continue;
                    }
                    float ex=Position.X+(hip+p.X)*dir*scale-contacts[i].X;
                    float ey=Position.Y+(1.2f*stalk+(Ground+p.Y)*rise)*scale-contacts[i].Y;
                    Slip=Math.Max(Slip,Length(ex,ey));Holds++;
                }
            } else if(track && t>=support) {
                float u=(t-support)/(1-support);
                float lead=(2*Smooth(u)-1)*support*strideLength*.5f;
                p.X=Approach(p.X,dir*vx/Math.Max(1,Length(vx,vy))*lead,dt,.012f);
                p.Y=Approach(p.Y,vy/Math.Max(1,Length(vx,vy))*lead,dt,.012f);
            } else {
                p.X=Approach(p.X,0,dt,.055f);p.Y=Approach(p.Y,0,dt,.055f);
            }
            stance[i]=plant;feet[i]=p;
        }
    }
    PointF Paw(int i) {
        float support=supportPart;
        float t=FootCycle(i);
        float lift=t<support?0:(float)Math.Sin(Math.PI*(t-support)/(1-support))*run*(3+brisk+trot);
        float swing=Smooth((t-support)/(1-support));
        float bend=(float)Math.Sin(swing*Math.PI);
        float reach=(i%2==1?1:-1)*gallop*10*bend;
        return new PointF(feet[i].X+reach,feet[i].Y-lift-5*bend*gallop);
    }
}




