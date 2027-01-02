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
    static void Beam(Graphics g,Cable cable,Motion m,DustStrip dust) {
        float s=cable.BarrelScale;
        var nozzle=cable.Nozzle;
        float dx=m.Tip.X-nozzle.X,dy=m.Tip.Y-nozzle.Y;
        float length=Length(dx,dy);
        if(length<.01f)return;

        var pose=g.Save();
        g.TranslateTransform(nozzle.X,nozzle.Y);
        g.RotateTransform((float)(Math.Atan2(dy,dx)*180/Math.PI));
        g.ScaleTransform(s,s);
        Barrel(g,m.Spot);
        float span=length/s;
        if(span>.05f)dust.Draw(g,cable,m,span);
        g.Restore(pose);
    }
    // Side view. Feet land in diagonal pairs. The hock folds back under
    // the haunch while the foreleg folds at the elbow behind the shoulder.
    bool ink,gold;
    // Keep the pointer's own palette independent of the kitten.
    Color Fur(int rgb) {
        if(white)return C(rgb==Coat?0xffffff:rgb==Far?0xb6c4df:rgb==0xa6a7ab?0x30374c:rgb==0x383c43?0xa9bad9:0xd9e1ef);
        if(fox)return C(rgb==Coat?Ginger:rgb==Far?Chestnut:rgb==0x383c43 || rgb==0xa6a7ab?Coffee:rgb==Cream?Cream:0xe75d18);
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
        float strideShift=gallop*3*(float)Math.Cos(phase);
        float hip=fore?Fore+5*brace+strideShift:Rear-strideShift;
        int index=(fore?1:0)+(near?2:0);
        PointF offset=Paw(index);
        float toe=hip+(near?3:-3)+offset.X-(fore?strideShift:-strideShift);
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
        if(!fore){toe+=hunt*5;floor-=hunt*2;}
        if(attack){toe+=(fore?11:-8)*lift;floor-=6*lift;}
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
        FurOval(g,fox?Cream:tone,toe-1.6f,floor-1.8f,5.7f,3.3f);
    }
    void Profile(Graphics g,float hit) {
        if(fox){Vixen(g);return;}
        float stride=(float)Math.Sin(phase)*run;
        float curl=Smooth(Rest);
        float inhale=(float)Math.Sin(breath)*curl;
        float strike=Math.Max(leftPaw,rightPaw);
        float bob=bounce*(1-curl);

        float flex=gallop*(float)Math.Cos(phase);
        float extension=3*flex+gallop*2+Math.Abs(stride)*1.6f+stretch*4+5*strike;
        float arch=1+fluid-3*flex+4*startle+2*inhale+wiggle*1.7f+3*(run-Math.Abs(stride))+stretch*3;
        float wag=(tail[4]*.33f+(float)Math.Sin(breath)*.32f)*(1-Rest);
        var pose=g.Save();
        g.TranslateTransform(0,-bob);

        // The root follows the pelvis; the tip trails the stride.
        float twitch=hunt*4*(float)Math.Sin(AirTime*27);
        float tx=-20+wag*2+curl*8-9*gallop-7*hunt;
        float ty=-25+wag*1.6f+curl*34+stalk*4-stretch*2+hit*4+gallop*12+hunt*14+twitch;
        float tailTurn=Smooth((Rest-.15f)/.8f);
        if(white){Plume(g,tx,ty,1-curl);Plume(g,-9,-13-arch,.53f);}
        Curve(g,white?Vapor:Fur(Coat),ink?3.2f:4.1f,-14,-5,-22+tail[0]*(1-curl)+curl*5,-7+curl*7+tail[1]*(1-curl),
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
        if(!fox)Curve(g,Fur(0x282b30),1.1f,-14,-9,-12,-12,-9,-13-arch,-5,-12-arch);
        // Sweep the tail across the folded paws, then lower the chin onto it.
        
        if(!fox && (!white || curl>.01f))Curve(g,white?Color.FromArgb((int)(255*curl),255,255,255):Fur(Coat),(ink?3:3.6f)+curl,tx,ty,tx-6+tailTurn*12,ty-1+curl*6,
            tx-7+tailTurn*25,ty+4,tx-5+tailTurn*31+tail[4]*.4f*(1-curl),ty+6-4*curl+tail[4]*.5f*(1-curl));
        if(curl>.01f) {
            Curve(g,Color.FromArgb((int)(220*curl),Fur(0x474950)),1.6f,-15,7,-9,12,-2,8,7,10);
            FurOval(g,0x26272c,6,9,7*curl,3*curl);
        }
        g.TranslateTransform(15+extension-6*curl-2*strike,-12+nod+2.35f*tuck-5*strike-6*scrollPose+curl*12.7f-inhale*.38f+bat*2+hit*2+wash*6+stalk*4+stretch*8);
        if(gold) Oval(g,white?0xffffff:0,-10,-9,19,17);
        g.ScaleTransform(1.06f/(.84f+.16f*Math.Min(1,Math.Abs(turn)/.96f)),1.07f/(1-.35f*hunt));g.RotateTransform(-21*scrollPose+gaze*33*(1-curl)-curl*9+hit*9+wash*26+stretch*12);
        using(var h=new GraphicsPath())
        using(var coat=new SolidBrush(Fur(Coat))) {
            h.AddBezier(-9,2,-9,-1,-8,-3,-9+ear*2*(1-curl)-4.5f*tuck,-12-curl*1.6f+3.4f*tuck);
            h.AddLine(-9+ear*2*(1-curl)-4.5f*tuck,-12-curl*1.6f+3.4f*tuck,-2,-7);
            h.AddLine(-2,-7,4-ear*(1-curl)+3*curl-4*tuck,-12-curl*1.6f+2.6f*tuck);
            h.AddLine(4-ear*(1-curl)+3*curl-4*tuck,-12-curl*1.6f+2.6f*tuck,5+curl*2,-6);
            h.AddBezier(5+curl*2,-6,8,-4,7,-1,10-2*curl,0);
            h.AddBezier(10-2*curl,0,10-2*curl,2,8,2,8,4);
            h.AddBezier(8,4,7,7,2,5,-2,8);
            h.AddLine(-2,8,-9,2);
            g.FillPath(coat,h);
        }
        using(var lining=new SolidBrush(Fur(0x383c43))) g.FillPolygon(lining,new[]{new PointF(-7.6f+ear*1.35f*(1-curl)-3.4f*tuck,-9-curl+2.2f*tuck),new PointF(-3.5f,-6),new PointF(-6.5f,-4)});
        if(white) SnowFace(g,curl,0,false);
        if(Rest<.75f) {
            if(gold) Eye(g,3,-1.2f,2.85f,.8f*look*face); else FurOval(g,0xb6b9b1,3,-3,2.7f,2.1f);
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
        float hx=px+side*span,hy=py-10-depth*(span-5)+3*coil+1.6f*tuck;
        float wave=tail[4]+3*(float)Math.Sin(breath);
        float endX=px-side*16+wave*.72f-depth*(10+3*lift)-side*9*(1-back);
        float endY=py+depth*(11+5*lift)-5*(1-lift)-26*(1-back);
        if(fox)BrushTail(g,px,py,px-6*side+tail[0],py+10,endX+4,endY+4,endX-9,endY-3);
        else {
            if(white) Plume(g,endX,endY,.7f);
            Curve(g,white?Vapor:Fur(Coat),ink?3.1f:4,px,py,px-6*side+tail[0],py+12,endX+7,endY+4,endX,endY);
            Curve(g,Fur(Coat),2.6f,endX,endY,endX-3,endY-1,endX-4+ear,endY-4,endX-2,endY-6);
        }
        for(int i=-1;i<=1;i+=2) {
            float reach=pull*(11+i*3);
            float ax=hx+i*(7+depth),ay=hy+6;
            float fx=ax+i*(2+lift+(ink?3*pull:0))+side*reach,fy=ay+6-depth*reach-9*pull;
            float strike=i<0?leftPaw:rightPaw;
            fx+=Limit(aimX-fx,12)*strike;fy-=7*strike+3*scrollPose;
            Curve(g,Fur(Far),4.6f,ax,ay,ax,ay+3,fx-i,fy+4,fx,fy);
            FurOval(g,fox?Cream:Coat,fx-2.6f,fy-2,5.2f,5);
        }
        Curve(g,Fur(Coat),16,px,py-4,px,py-10,hx-side*6,hy+5,hx,hy+3);
        if(fox)for(int j=-1;j<=1;j+=2)FeltEar(g,hx+j*5.8f+ear,hy-5+push,j,false);
        FurOval(g,Coat,hx-9,hy-7,18,15);
        if(fox)g.FillEllipse(Plush.Nap,hx-9,hy-7,18,15);
        else using(var b=new SolidBrush(Fur(Coat))) for(int i=-1;i<=1;i+=2)
            g.FillPolygon(b,new[]{new PointF(hx+i*9,hy),new PointF(hx+i*(9+coil)+ear,hy-13+2*push+3*tuck),new PointF(hx+i*1,hy-5)});
        FurOval(g,Coat,px-10-coil,py-12,20+2*coil,17);
        if(fox)g.FillEllipse(Plush.Nap,px-10-coil,py-12,20+2*coil,17);
        for(int i=-1;i<=1;i+=2) {
            float kx=px+i*(6+coil+(ink?3*fold:0)),ky=py-3;
            float footX=kx-side*(11*push+3)+i*(1-3*fold);
            float footY=py+5+9*push-(ink?1:5)*fold-coil;
            Curve(g,Fur(Coat),6,kx,ky,kx+i*3,ky+2,footX,footY-3,footX,footY);
            FurOval(g,fox?Cream:Far,footX-2.4f,footY-1,4.8f,3.8f);
        }
        Curve(g,Fur(0x30333a),1.2f,px-7,py-4,px-7,py-9,px-4,py-10,px,py-10);
    }
    void Eye(Graphics g,float x,float y,float radius,float glance) {
        if(white){Amber(g,x,y,radius,glance);return;}
        if(fox) {
            float r=radius*.82f;x+=glance;
            Oval(g,Coffee,x-r,y-r,2*r,2*r);
            Oval(g,0xffffff,x-r*.55f,y-r*.7f,r*.58f,r*.58f);return;
        }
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
        if(fox)BrushTail(g,6,7,18,14,tailX+6,3,tailX+4,-10+tail[3]*.28f);
        else if(white){Plume(g,tailX,-3+tail[3]*.28f,1);Curve(g,Vapor,3.8f,6,7,18,14,tailX+6,3,tailX,-3+tail[3]*.28f);}
        else Curve(g,Color.Black,3.8f,6,7,18,14,tailX+6,3,tailX,-3+tail[3]*.28f);
        int baseColor=fox?Ginger:white?0xffffff:0;
        Oval(g,baseColor,-13,0,26,13);
        Oval(g,baseColor,-10,-10-rise*2,20,23+rise*2);
        if(fox){g.FillEllipse(Plush.Nap,-10,-10-rise*2,20,23+rise*2);Oval(g,Cream,-5,-6,10,15);}
        for(int i=-1;i<=1;i+=2)
            Oval(g,fox?Cream:baseColor,4*i-3,7,6,7);
        WaitingHead(g,rise);
        if(fox){g.ScaleTransform(1.3f,1.24f);FoxHead(g,0,0);return;}
        for(int i=-1;i<=1;i+=2) {
            using(var b=new SolidBrush(C(baseColor)))g.FillPolygon(b,new[]{new PointF(i*12,0),new PointF(i*(12+ear*.65f),-17),new PointF(i*2,-8)});
        }
        Oval(g,baseColor,-13,-10,26,21);
        
        if(white) SnowFace(g,0,0,true);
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
            g.FillEllipse(white?Brushes.SlateGray:Brushes.White,x-radius,y-radius,2*radius,2*radius);
        }
        g.Restore(state);
    }
    void Toward(Graphics g) {
        float side=Limit(frontSide,.94f),depth=(float)Math.Sqrt(1-side*side);
        float jump=descending?lift:0;
        float rump=-side*(10+3*jump),chin=side*(14+4*jump);
        float crown=-10+depth*6+.85f*(float)Math.Cos(phase*2)*run+3*jump+3*coil;
        float bend=Limit(-side*1.65f+.35f*(float)Math.Sin(breath),1);
        // Let the white plume read beside the ears in the straight-on pose.
        if(white) bend+=1.17f*(1-bend*bend);
        float tip=rump+bend*13+tail[4]*.35f;
        float topY=-23+2*(float)Math.Sin(breath)+jump*4;
        if(fox)BrushTail(g,rump,-8,rump+bend*12,-8,tip-bend*6,topY,tip+bend*9,topY-4);
        else {
            if(white) Plume(g,tip,topY,.9f);
            Curve(g,white?Vapor:Fur(Coat),3.2f,rump,-8,rump+bend*12,-8,tip-bend*6,topY,tip,topY);
            Curve(g,Fur(Coat),2.5f,tip,topY,tip+bend*4,topY,tip+bend*5,topY+4+ear,tip+bend*3,topY+5);
        }
        for(int pass=0;pass<2;pass++) {
            bool front=pass==1;
            for(int i=-1;i<=1;i+=2) {
                int index=pass+(i>0?2:0);
                float t=FootCycle(index),swing=run*(float)Math.Sin(6.283185f*t);
                float near=-i*side;
                float root=(front?chin-side*6:rump)+i*(front?4.2f:5)*depth;
                float top=front?crown+3:-6;
                float reach=front?8*(i>0?leftPaw:rightPaw):0;
                float toe=root+side*(swing*6+(front?3+5*jump+reach:-3*jump))+i*1.25f;
                float y=(front?8:7-depth*5)+near*2.6f+3*depth*swing-2*run*Math.Max(0,(float)Math.Cos(phase+i));
                y+=front?(4+i*1.6f)*jump-4*scrollPose+reach*depth:-5*jump;
                float elbow=root+(front?-side*3:side*4)+i*(1.6f+swing);
                float mid=top+(y-top)*.54f-1.7f*Math.Abs(swing);
                Curve(g,Fur(front?Coat:Far),front?5:6,root,top,elbow,mid,toe-side*2,y-2,toe,y);
                FurOval(g,fox?Cream:Coat,toe-2.9f+side,y-2,5.8f,4.4f);
            }
            if(!front) {
                FurOval(g,Coat,rump-9,-15,18,18);
                Curve(g,Fur(Coat),17,rump,-7,rump,-11,chin-side*7,-7,chin-side*5,crown+1);
            }
        }
        g.TranslateTransform(chin,crown+nod+1.5f*tuck);
        float yaw3=side*.82f+look*.12f;
        g.RotateTransform(yaw3*6);
        if(fox){g.ScaleTransform(1.2f,1.1f);FoxHead(g,yaw3,0);return;}
        FurOval(g,Coat,-10.6f,-8.6f,21.2f,17.4f);
        using(var b=new SolidBrush(Fur(Coat))) for(int i=-1;i<=1;i+=2) {
            g.FillPolygon(b,new[]{new PointF(i*9.8f,0),new PointF(i*9.7f+ear-yaw3-3*yaw3*tuck,-14+i*yaw3+3*tuck),new PointF(i*1,-5)});
        }
        
        for(int i=-1;i<=1;i+=2) {
            if(white && i<0) SnowFace(g,0,yaw3,true);
            // Foreshorten the spacing, never collapse the far eye to a pinprick.
            float far=1-.12f*Math.Max(0,i*yaw3);
            float eyeX=i*(4.9f-.95f*yaw3*yaw3)+yaw3*3.6f;
            if(gold) Eye(g,eyeX,.65f,3.05f*far,look*.58f*far);
            else FurOval(g,0xb6b9b1,eyeX-1,0,2*far,2);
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
        if(fox){FoxPose(g);g.Restore(state);return;}
        if(descending || attack)g.TranslateTransform(0,-lift*impulse+coil*3);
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
        g.TranslateTransform(0,4.2f*hunt);
        g.ScaleTransform(1-Math.Max(back,toward)*.45f,1-.35f*hunt);
        float flip=turn<0?-1:1;
        float width=Math.Max(.04f,Math.Min(1,Math.Abs(turn)/.96f));
        width=.84f+.16f*width;
        g.ScaleTransform(flip*width*(1-(Liquid?.17f:0)*Rest),1-(Liquid?-.12f:.16f)*Rest-.1f*stalk);

        if(Math.Abs(turn)<.56f && !waiting && hunt<.2f && (fox?Rest<.38f:Rest<.25f)) {
            g.Restore(state);state=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(s*KittenScale,s*KittenScale);
            float keep=frontSide;frontSide=turn*1.5f;
            Toward(g);frontSide=keep;
        } else if(fox && Rest>.05f) FoldFox(g);
        else Profile(g,0);
        g.Restore(state);
    }
    internal void Draw(Graphics g,Motion m,Cable cable,DustStrip dust,SmokeArt smoke=null,SnowLayer snow=null) {
        float s=m.Scale;
        white=m.White;fox=m.Fox!=null;ink=m.Ink || m.Black || white || fox;gold=m.Black || white || fox;
        if(!fox && !m.DotOnly)Beam(g,cable,m,dust);
        float catScale=s*m.CatFactor;
        if(white)snow.Paint(g,this,catScale);
        else if(smoke==null) Pose(g,Position.X,Position.Y,catScale,true);
        else smoke.Draw(g,this,catScale);
        if(gold) Indicator(g,catScale*KittenScale);
        if(fox){Charm(g,m);return;}
        g.TranslateTransform(m.Tip.X,m.Tip.Y);g.ScaleTransform(s,s);

        Light(g,m.Spot.Diameter*.5f,m.Spot.Tint,m.Spot.Power,m.Spot.Glow);
    }
}



