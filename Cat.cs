using System;
using System.Drawing;
using System.Drawing.Drawing2D;

internal sealed partial class Cat
{
    internal PointF Position;
    internal float Rest;
    internal float Jump {get{return lift;}}
    float phase,quiet,turn=1,face=1,run,lean;
    float wake,stretch,wash,stalk;
    bool started;
    Point last;
    static float Approach(float a,float b,float dt,float seconds) {
        float v=b+(a-b)*(float)Math.Exp(-dt/seconds);
        return Math.Abs(v-b)<.005f?b:v;
    }
    static Color C(int rgb) {return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
    static void Oval(Graphics g,int rgb,float x,float y,float w,float h) {
        using(var b=new SolidBrush(C(rgb))) g.FillEllipse(b,x,y,w,h);
    }
    static void Curve(Graphics g,Color color,float width,float x,float y,float ax,float ay,float bx,float by,float ex,float ey) {
        using(var p=new Pen(color,width)) {
            p.StartCap=p.EndCap=LineCap.Round;
            g.DrawBezier(p,x,y,ax,ay,bx,by,ex,ey);
        }
    }
    // Compact optical profile. The emitter has a saturated centre and a
    // softer outer lobe; neither moves relative to the sampled point.
    static void Light(Graphics g,float radius,Color tint,float power,float glow) {
        float r=radius*4;
        using(var path=new GraphicsPath()) {
            path.AddEllipse(-r,-r,2*r,2*r);
            using(var paint=new PathGradientBrush(path)) {
                paint.CenterPoint=PointF.Empty;
                int a=(int)Math.Min(255,235*power);
                var white=Color.FromArgb(255,Math.Min(255,tint.R+183),Math.Min(255,tint.G+183),Math.Min(255,tint.B+183));
                paint.InterpolationColors=new ColorBlend {
                    Positions=new[]{0f,.35f,.64f,.75f,.84f,.92f,1f},
                    Colors=new[]{Color.FromArgb(0,tint),Color.FromArgb((int)(11*glow),tint),
                        Color.FromArgb((int)(50*glow),tint),Color.FromArgb((int)(84*glow),tint),
                        Color.FromArgb(a,tint),Color.FromArgb(255,tint),white}
                };
                g.FillPath(paint,path);
            }
        }
        float core=Math.Max(.66f,radius*.25f)*power;
        using(var b=new SolidBrush(Color.FromArgb((int)Math.Min(255,206*power),Color.White)))
            g.FillEllipse(b,-core,-core,core*2,core*2);
    }
    static void Barrel(Graphics g,Laser spot) {
        // The local origin is the centre of the output aperture.
        using(var metal=new LinearGradientBrush(new PointF(0,-7),new PointF(0,7),C(0x363b43),C(0x121217)))
        using(var seam=new Pen(C(0x0d0f15),1.2f))
        using(var shine=new Pen(C(0x7d848a),.7f)) {
            metal.InterpolationColors=new ColorBlend {
                Positions=new[]{0f,.12f,.24f,.56f,.83f,1f},
                Colors=new[]{C(0x191c23),C(0x535965),C(0x737983),C(0x373c44),C(0x191b21),C(0x30333b)}
            };
            g.FillRectangle(metal,-72,-6.8f,66,13.6f);
            g.DrawRectangle(seam,-72,-6.8f,66,13.6f);
            g.DrawLine(shine,-71,-6.4f,-7,-6.4f);
            for(int i=0;i<5;i++) {
                float x=-61+2.6f*i;
                g.DrawLine(seam,x,-6,x,6);g.DrawLine(shine,x+.9f,-5,x+.9f,2);
            }
            g.DrawLine(seam,-15,-6,-15,6);
            g.DrawLine(shine,-14,-6,-14,5);
            g.FillRectangle(metal,-12,-7,8,14);
            g.DrawRectangle(seam,-12,-7,8,14);
            Oval(g,0x0f1117,-9,-7,8,14);
            Oval(g,0x4e5057,-8,-6,6,12);
            Oval(g,0x15151a,-7,-5.7f,6,11.4f);
            Oval(g,0x0e1016,-38,-5.3f,12,10);
            Oval(g,0x9299a1,-37,-5,10,8.5f);
            Oval(g,0x8d1226,-36.6f,-4.8f,9.3f,7.8f);
            Oval(g,0xe73940,-36,-4.5f,8,6.1f);
            Oval(g,0xff9081,-34.5f,-3.9f,4.7f,1.3f);
        }
        Oval(g,0x231e21,-5,-3.8f,5,7.6f);
        Light(g,2.1f,spot.Tint,.9f,.74f);
    }
    static void Beam(Graphics g,Cable cable,Motion m) {
        float s=cable.BarrelScale;
        var nozzle=cable.Nozzle;
        float dx=m.Tip.X-nozzle.X,dy=m.Tip.Y-nozzle.Y;
        float length=Length(dx,dy);
        if(length<.01f)return;
        float ux=dx/length,uy=dy/length;
        var pose=g.Save();
        g.TranslateTransform(nozzle.X,nozzle.Y);
        g.RotateTransform((float)(Math.Atan2(dy,dx)*180/Math.PI));
        g.ScaleTransform(s,s);
        Barrel(g,m.Spot);
        float span=length/s;
        if(span>.05f) {
            var tint=m.Spot.Tint;
            float wave=.5f+.5f*(float)Math.Sin(m.Cat.SmokeTime*1.38+ux*2.7+uy);
            float peak=.22f+.56f*wave;
            float gain=.86f+.14f*m.Spot.Power;
            float width=Math.Max(.85f,.95f/s);
            // A continuous low-intensity shaft with a drifting specular lobe.
            using(var axis=new LinearGradientBrush(new PointF(-.5f,0),new PointF(span+.5f,0),tint,tint))
            using(var air=new Pen(Color.FromArgb(4,tint),width*5.2f))
            using(var halo=new Pen(Color.FromArgb((int)(7+3*m.Spot.Glow),tint),width*2.35f)) {
                int glint=(int)(gain*(68+12*m.Scatter+9*wave));
                axis.InterpolationColors=new ColorBlend {
                    Positions=new[]{0f,.056f,peak-.14f,peak,peak+.14f,.95f,1f},
                    Colors=Array.ConvertAll(new[]{104,62,43,glint,44,55,92},
                        delegate(int alpha){return Color.FromArgb(alpha,tint);})
                };
                g.DrawLine(air,0,0,span,0);
                g.DrawLine(halo,0,0,span,0);
                using(var ray=new Pen(axis,width))g.DrawLine(ray,0,0,span,0);
            }
        }
        g.Restore(pose);
    }
    // Side view. Feet land in diagonal pairs. The hock folds back under
    // the haunch while the foreleg folds at the elbow behind the shoulder.
    bool ink,gold;
    // Keep the pointer's own palette independent of the kitten.
    Color Fur(int rgb) {
        if(!ink) return C(rgb);
        return rgb==0xb6b9b1 || rgb==0xa6a7ab ? Color.Ivory : Color.Black;
    }
    void FurOval(Graphics g,int rgb,float x,float y,float w,float h) {
        using(var b=new SolidBrush(Fur(rgb))) g.FillEllipse(b,x,y,w,h);
    }
    const int Coat=0x141519,Far=0x33363c;
    void Leg(Graphics g,bool fore,bool near,float reach,float bob) {
        int tone=near?Coat:Far;
        float brace=Math.Max(leftPaw,rightPaw);
        float hip=fore?Fore+5*brace:Rear;
        int index=(fore?1:0)+(near?2:0);
        PointF offset=Paw(index);
        float toe=hip+(near?3:-3)+offset.X;
        float floor=Ground+offset.Y+bob;
        if(fore) {
            toe+=stretch*10;
            if(near) {
                toe+=(19-toe)*wash;
                floor+=(-5+2*(float)Math.Cos(quiet*21)-floor)*wash;
            }
            toe+=reach*10;floor-=reach*9;
            toe+=(8-toe)*Smooth(Rest);
        } else toe+=(-7-toe)*Smooth(Rest);
        floor+=(10-floor)*Smooth(Rest);
        // Anatomical left is nearer when the kitten faces screen-left.
        if(fore) {
            float strike=near==(turn<0)?leftPaw:rightPaw;
            float liftPaw=4*strike*(1-strike);
            toe+=(Math.Max(13,Math.Min(38,aimX*face-1))-toe)*strike;
            floor+=(Limit(aimY,14)+bob-floor)*strike-liftPaw*(near?4:12);
            floor+=(near?1.2f:-1.2f)*strike;
            toe+=Math.Max(0,-scrollPose)*6;
            floor-=Math.Max(0,scrollPose)*4;
        }
        floor-=startle*(fore?6:4);toe+=startle*(fore?3:-3);
        // Two-link inverse kinematics. Bend the elbow and stifle on
        // opposite sides of the hip-to-foot chord. Fold the rear hock.
        float dx=toe-hip,dy=floor+3,d=Math.Max(.1f,Length(dx,dy));
        float bend=(fore?-1:1)*(float)Math.Sqrt(Math.Max(0,68-d*d*.25f));
        float knee=hip+.5f*dx+bend*dy/d,ky=-3+.5f*dy-bend*dx/d;
        if(fore) ky+=(near?4:-2)*(near==(turn<0)?leftPaw:rightPaw);
        float heel=(knee+toe)*.5f-(fore?0:3);
        float hy=ky+(floor-ky)*.53f;
        // Round joints keep foreshortened legs connected through folds.
        Curve(g,Fur(tone),fore?6:8,hip,-3,hip,0,knee,ky-3,knee,ky);
        Curve(g,Fur(tone),4.3f,knee,ky,knee,ky,heel,hy,heel,hy);
        Curve(g,Fur(tone),3.3f,heel,hy,heel,hy,toe-1,floor-1,toe,floor);
        FurOval(g,tone,toe-1.6f,floor-1.8f,5.7f,3.3f);
    }
    void Profile(Graphics g,float hit) {
        float stride=(float)Math.Sin(phase)*run;
        float curl=Smooth(Rest);
        float inhale=(float)Math.Sin(breath)*curl;
        float strike=Math.Max(leftPaw,rightPaw);
        float bob=bounce*(1-curl);

        float extension=Math.Abs(stride)*1.6f+stretch*4+5*strike;
        float arch=1+4*startle+2*inhale+wiggle*1.7f+3*(run-Math.Abs(stride))+stretch*3;
        float wag=(tail[4]*.33f+(float)Math.Sin(breath)*.32f)*(1-Rest);
        var pose=g.Save();
        g.TranslateTransform(0,-bob);

        // The root follows the pelvis; the tip trails the stride.
        float tx=-26+wag*3+curl*12,ty=-36+wag*2+curl*45+stalk*7-stretch*3+hit*4;
        float tailTurn=Smooth((Rest-.15f)/.8f);
        Curve(g,Fur(Coat),ink?3.2f:4.1f,-14,-5,-26+tail[0]*(1-curl)+curl*5,-7+curl*7+tail[1]*(1-curl),
            tx+6+tail[2]*(1-curl)-curl*12,ty+tail[3]*(1-curl),tx,ty);
        float nearReach=bat*(1-strike);
        Leg(g,false,false,0,bob);
        Leg(g,true,false,0,bob);
        using(var shape=new GraphicsPath())
        using(var coat=new SolidBrush(Fur(Coat))) {
            shape.AddBezier(-17,-1,-19,-10,-14,-15-arch,-6,-14-arch);
            shape.AddBezier(-6,-14-arch,1,-14-arch,5,-11,12+extension,-14+Rest*7);
            shape.AddBezier(12+extension,-14+Rest*7,17+extension,-9,16+extension,1+curl*7,10,5+curl*6);
            shape.AddBezier(10,5+curl*6,4,9+curl*5,-2,5+curl*8,-7,6+curl*6);
            shape.AddBezier(-7,6+curl*6,-14,8+curl*5,-17,4+curl*3,-17,-1);
            shape.CloseFigure();g.FillPath(coat,shape);
        }
        Leg(g,false,true,0,bob);
        Leg(g,true,true,nearReach,bob);
        Curve(g,Fur(0x282b30),1.1f,-14,-9,-12,-12,-9,-13-arch,-5,-12-arch);
        // Sweep the tail across the folded paws, then lower the chin onto it.
        Curve(g,Fur(Coat),(ink?3:3.6f)+curl,tx,ty,tx-6+tailTurn*12,ty-1+curl*6,
            tx-7+tailTurn*25,ty+4,tx-7+tailTurn*33+tail[4]*.4f*(1-curl),ty+6-4*curl+tail[4]*.5f*(1-curl));
        if(curl>.01f) {
            Curve(g,Color.FromArgb((int)(220*curl),Fur(0x474950)),1.6f,-15,7,-9,12,-2,8,7,10);
            FurOval(g,0x26272c,6,9,7*curl,3*curl);
        }
        g.TranslateTransform(15+extension-6*curl-2*strike,-12-5*strike-6*scrollPose+curl*12.7f-inhale*.38f+bat*2+hit*2+wash*6+stalk*4+stretch*8);
        if(gold) Oval(g,0,-10,-9,19,17);
        g.ScaleTransform(1.06f,1.07f);g.RotateTransform(-21*scrollPose+gaze*43*(1-curl)-curl*9+hit*9+wash*26+stretch*12);
        using(var h=new GraphicsPath())
        using(var coat=new SolidBrush(Fur(Coat))) {
            h.AddBezier(-9,2,-9,-1,-8,-3,-9+ear*2*(1-curl),-12-curl*1.6f);
            h.AddLine(-9+ear*2*(1-curl),-12-curl*1.6f,-2,-7);
            h.AddLine(-2,-7,4-ear*(1-curl)+3*curl,-12-curl*1.6f);
            h.AddLine(4-ear*(1-curl)+3*curl,-12-curl*1.6f,5+curl*2,-6);
            h.AddBezier(5+curl*2,-6,8,-4,7,-1,10-2*curl,0);
            h.AddBezier(10-2*curl,0,10-2*curl,2,8,2,8,4);
            h.AddBezier(8,4,7,7,2,5,-2,8);
            h.AddLine(-2,8,-9,2);
            g.FillPath(coat,h);
        }
        using(var lining=new SolidBrush(Fur(0x383c43))) g.FillPolygon(lining,new[]{new PointF(-7.6f+ear*1.35f*(1-curl),-9-curl),new PointF(-3.5f,-6),new PointF(-6.5f,-4)});
        if(Rest<.75f) {
            if(gold) Eye(g,3,-1.2f,2.85f,.55f); else FurOval(g,0xb6b9b1,3,-3,2.7f,2.1f);
            if(!gold) FurOval(g,Coat,4.7f,-3+gaze,.75f,1.8f);
        } else {
            Curve(g,Fur(0xa6a7ab),1.2f,-6,0,-5,2,-3,2,-2,0);
            Curve(g,Fur(0xa6a7ab),1.2f,2,0,3,2,5,2,6,0);
            Curve(g,Fur(0x42434b),1.1f,-8,-2,-10,5,-5,8,1,8);
        }
        g.Restore(pose);
    }
    // Project the spine and paired limbs separately. The head stays upright.
    void Away(Graphics g) {
        float side=yaw,depth=(float)Math.Sqrt(1-side*side);
        float pull=Smooth(progress*6)*(1-Smooth((progress-.64f)*2.78f));
        float push=Smooth(progress*11)*(1-Smooth((progress-.12f)*5));
        float fold=Smooth((progress-.16f)*4)*(1-Smooth((progress-.67f)*3));
        float span=16+6*lift-5*coil;
        float px=-side*span*.44f,py=4+depth*3+coil;
        float hx=px+side*span,hy=py-10-depth*(span-5)+3*coil;
        float wave=tail[4]+3*(float)Math.Sin(breath);
        float endX=px-side*22+wave-depth*(13+5*lift)-side*9*(1-back);
        float endY=py+depth*(14+7*lift)-5*(1-lift)-26*(1-back);
        Curve(g,Fur(Coat),ink?3.1f:4,px,py,px-6*side+tail[0],py+12,endX+7,endY+4,endX,endY);
        Curve(g,Fur(Coat),2.6f,endX,endY,endX-3,endY-1,endX-4+ear,endY-4,endX-2,endY-6);
        for(int i=-1;i<=1;i+=2) {
            float reach=pull*(11+i*3);
            float ax=hx+i*(7+depth),ay=hy+6;
            float fx=ax+i*(2+lift+(ink?3*pull:0))+side*reach,fy=ay+6-depth*reach-9*pull;
            float strike=i<0?leftPaw:rightPaw;
            fx+=Limit(aimX-fx,12)*strike;fy-=7*strike+3*scrollPose;
            Curve(g,Fur(Far),4.6f,ax,ay,ax,ay+3,fx-i,fy+4,fx,fy);
            FurOval(g,Coat,fx-2.6f,fy-2,5.2f,5);
        }
        Curve(g,Fur(Coat),16,px,py-4,px,py-10,hx-side*6,hy+5,hx,hy+3);
        FurOval(g,Coat,hx-9,hy-7,18,15);
        using(var b=new SolidBrush(Fur(Coat))) for(int i=-1;i<=1;i+=2)
            g.FillPolygon(b,new[]{new PointF(hx+i*9,hy),new PointF(hx+i*(9+coil)+ear,hy-13+2*push),new PointF(hx+i*1,hy-5)});
        FurOval(g,Coat,px-10-coil,py-12,20+2*coil,17);
        for(int i=-1;i<=1;i+=2) {
            float kx=px+i*(6+coil+(ink?3*fold:0)),ky=py-3;
            float footX=kx-side*(11*push+3)+i*(1-3*fold);
            float footY=py+5+9*push-(ink?1:5)*fold-coil;
            Curve(g,Fur(Coat),6,kx,ky,kx+i*3,ky+2,footX,footY-3,footX,footY);
            FurOval(g,Far,footX-2.4f,footY-1,4.8f,3.8f);
        }
        Curve(g,Fur(0x30333a),1.2f,px-7,py-4,px-7,py-9,px-4,py-10,px,py-10);
    }
    void Eye(Graphics g,float x,float y,float radius,float glance) {
        Oval(g,0xffcf38,x-radius,y-radius,2*radius,2*radius);
        float pupil=.51f*radius;
        Oval(g,0,x-pupil+glance,y-pupil,2*pupil,2*pupil);
    }
    // Same head transform for the mask and the ring drawn above it.
    void WaitingHead(Graphics g,float rise) {
        g.TranslateTransform(-1.6f*rise,-10-5*rise+.52f*(float)Math.Sin(breath));
        g.RotateTransform((-12+1.3f*(float)Math.Sin(breath*.63f))*rise);
    }
    void Sitting(Graphics g) {
        float rise=Smooth((seat-.28f)/.72f);
        g.ScaleTransform(.81f+.19f*rise,1);

        float tailX=12+6*rise+3*(float)Math.Sin(breath*.81f);
        Curve(g,Color.Black,3.8f,6,7,18,14,tailX+6,3,tailX,-3+tail[3]*.28f);
        Oval(g,0,-13,0,26,13);
        Oval(g,0,-10,-10-rise*2,20,23+rise*2);
        for(int i=-1;i<=1;i+=2)
            Oval(g,0,4*i-3,7,6,7);
        WaitingHead(g,rise);
        for(int i=-1;i<=1;i+=2) {
            g.FillPolygon(Brushes.Black,new[]{new PointF(i*12,0),new PointF(i*(12+ear*.65f),-17),new PointF(i*2,-8)});
        }
        Oval(g,0,-13,-10,26,21);
        for(int i=-1;i<=1;i+=2) Eye(g,i*5.7f,1.8f,3.55f,.34f*face);
    }
    // Draw the small ring in device space after the smoke pass.
    void Indicator(Graphics g,float scale) {
        if(!waiting || seat<.64f) return;
        float rise=Smooth((seat-.28f)/.72f);
        var state=g.Save();
        g.TranslateTransform(Position.X,Position.Y+scale*(-25*startle+3*landing));
        g.ScaleTransform(scale*(.81f+.19f*rise),scale);
        WaitingHead(g,rise);
        for(int i=0;i<8;i++) {
            double angle=spin-i*Math.PI/4;
            float radius=1.04f-i*.068f;
            float x=3.5f*(float)Math.Cos(angle);
            float y=-5+3.5f*(float)Math.Sin(angle);
            g.FillEllipse(Brushes.White,x-radius,y-radius,2*radius,2*radius);
        }
        g.Restore(state);
    }
    void Toward(Graphics g) {
        float side=Limit(frontSide,.95f),depth=(float)Math.Sqrt(1-side*side);
        float rump=-side*12,chin=side*14;
        float nod=1.3f*(float)Math.Cos(phase*2)*run;
        float crown=-10+depth*4+nod;
        float tip=rump-side*19+tail[4]+5*(float)Math.Sin(breath)-depth*6;
        Curve(g,Fur(Coat),3.4f,rump,-9,rump-7,-23,tip+6,-39,tip,-36);
        Curve(g,Fur(Coat),2.8f,tip,-36,tip-3,-35,tip-4,-34,tip-4,-31);
        for(int i=-1;i<=1;i+=2) {
            float swing=i*run*(float)Math.Sin(phase);
            float heel=rump+i*8-side*5*swing;
            Curve(g,Fur(Far),5.4f,rump+i*5,-9,heel,-6,heel+i*2,-2,heel,6-swing*4);
        }
        Curve(g,Fur(Coat),15,rump,-6,rump,-9,chin,-5,chin,crown-1);
        for(int i=-1;i<=1;i+=2) {
            float swing=i*run*(float)Math.Sin(phase);
            float toe=chin+i*6+side*swing*6,y=11+swing*4;
            float strike=i>0?leftPaw:rightPaw;
            toe+=Limit(aimX-toe,12)*strike;y+=strike*9-4*scrollPose;
            Curve(g,Fur(Coat),4.4f,chin+i*6,0,chin+i*8,6,toe,8,toe,y);
            FurOval(g,Coat,toe-2.8f,y-1.6f,5.6f,3.8f);
        }
        g.TranslateTransform(chin,crown);
        FurOval(g,Coat,-10,-8,20,16);
        using(var b=new SolidBrush(Fur(Coat))) for(int i=-1;i<=1;i+=2) {
            g.FillPolygon(b,new[]{new PointF(i*9,0),new PointF(i*11+ear,-15),new PointF(i*1,-5)});
            if(gold) Eye(g,i*4.6f+side*2,0,2.9f,side*.5f); else FurOval(g,0xb6b9b1,i*4+side*3-1,-1,2.4f,2.1f);
        }
    }
    internal double SmokeTime;
    internal float WakeStrength {get{return Smooth((run-.8f)*5)*(1-Rest)*(1-Jump);}}
    internal float WakeDirection {get{return Limit(vx/200,1);}}
    internal float Drift {get{return run*turn+accel*.4f;}}
    internal float Twist {get{return (1-Math.Abs(turn))*face+lift*.8f+back*accel+wiggle*.15f;}}
    internal const float SmokeScale=KittenScale;
    internal void Pose(Graphics g,float x,float y,float s,bool shadow) {
        var state=g.Save();
        g.TranslateTransform(x,y);g.ScaleTransform(s*KittenScale,s*KittenScale);
        if(shadow && !ink) using(var shade=new SolidBrush(Color.FromArgb(32,14,18,24)))
            g.FillEllipse(shade,-17+Jump*5,11,35-10*Jump,4);
        g.TranslateTransform(0,-25*startle+3*landing);
        g.ScaleTransform(1+.08f*landing,1-.23f*landing);
        if(gold && seat>.45f) {Sitting(g);g.Restore(state);return;}
        if(toward>.38f && back<.34f) {
            Toward(g);g.Restore(state);return;
        }
        if(back>.34f) {
            g.TranslateTransform(0,-lift*impulse);
            g.ScaleTransform(.72f+.28f*Smooth((back-.34f)/.48f),1);
            Away(g);
            g.Restore(state);return;
        }
        g.TranslateTransform(0,Rest*3+stalk*1.2f);
        g.ScaleTransform(1-Math.Max(back,toward)*.66f,1);
        float flip=turn<0?-1:1;
        g.ScaleTransform(flip*Math.Max(.04f,Math.Min(1,Math.Abs(turn)/.96f)),1-.16f*Rest-.1f*stalk);

        Profile(g,0);
        if(Math.Abs(turn)<.7f) {
            // Frontal projection during a turn bridges the two profiles.
            g.Restore(state);state=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(s*KittenScale,s*KittenScale);
            g.TranslateTransform(0,Rest*3+stalk*1.2f-25*startle+3*landing);
            float front=Smooth(1-Math.Abs(turn)/.7f);
            using(var frontal=new SolidBrush(Color.FromArgb(ink?255:(int)(255*front),Fur(Coat)))) {
                g.FillEllipse(frontal,-10,-14,20,24);
                g.TranslateTransform(15*turn,-12+Rest*8);
                g.FillEllipse(frontal,-9,-7,18,15);
                g.FillPolygon(frontal,new[]{new Point(-9,-12),new Point(-2,-5),new Point(-8,0)});
                g.FillPolygon(frontal,new[]{new Point(9,-12),new Point(2,-5),new Point(8,0)});
                if(front>.48f && gold) {Eye(g,-4,0,2.6f,0);Eye(g,4,0,2.6f,0);} else if(front>.48f) {FurOval(g,0xb6b9b1,-5,-2,2,2);FurOval(g,0xb6b9b1,3,-2,2,2);}
            }
        }
        g.Restore(state);
    }
    internal void Draw(Graphics g,Motion m,Cable cable,SmokeArt smoke=null) {
        float s=m.Scale;
        ink=m.Ink || m.Black;gold=m.Black;
        Beam(g,cable,m);
        float catScale=s*m.CatFactor;
        if(smoke==null) Pose(g,Position.X,Position.Y,catScale,true);
        else smoke.Draw(g,this,catScale);
        if(gold) Indicator(g,catScale*KittenScale);
        g.TranslateTransform(m.Tip.X,m.Tip.Y);g.ScaleTransform(s,s);

        Light(g,m.Spot.Diameter*.5f,m.Spot.Tint,m.Spot.Power,m.Spot.Glow);
    }
}



