using System;
using System.Drawing;
using System.Drawing.Drawing2D;

internal sealed partial class SmokeArt {
    internal int Fire;
    // Three flat heat bands. Only the narrow interfaces are blended.
    static readonly int[][] colors={
        new[]{0xf45516,0xffb620,0xfff5c2},
        new[]{0x901932,0xf04919,0xffbc53},
        new[]{0x2349cf,0x139bf9,0xc0fcff}};
    static int Mix(int a,int b,float f){
        int n=(int)(Sat(f)*256);
        return ((((a&0xff00ff)*(256-n)+(b&0xff00ff)*n)>>8)&0xff00ff)|
               ((((a&0xff00)*(256-n)+(b&0xff00)*n)>>8)&0xff00);
    }
    const int Cell=7,PW=W/Cell,PH=H/Cell;
    Bitmap sprite;
    int[] cells;
    readonly float[] waveX=new float[W],waveY=new float[H];
    static float Soft(float f){f=Sat(f);return f*f*(3-2*f);}
    void Burn(Cat c) {
        float t=(float)c.SmokeTime;
        bool pixel=Fire==4;
        int[] ramp=colors[pixel?0:Fire-1];
        var field=vapor.emitter;
        Array.Clear(output,0,output.Length);
        // Close subpixel seams where the paws and shoulders meet.
        for(int i=2*W;i<source.Length-2*W;i++){
            int sides=Math.Max(Alpha(i-2),Alpha(i+2));
            int vertical=Math.Max(Alpha(i-2*W),Alpha(i+2*W));
            field[i]=Math.Max(Alpha(i),.74f*Math.Max(sides,vertical))/255f;
        }
        for(int x=0;x<W;x++)waveX[x]=(float)(.68*Math.Sin(.142*x+t*2.35)+.32*Math.Sin(.221*x-t*1.65));
        for(int y=0;y<H;y++)waveY[y]=(float)Math.Sin(.101*y+4.4*t);
        float wind=.39f*vapor.windX;
        for(int y=6;y<H-9;y++)for(int x=10;x<W-10;x++){
            int i=y*W+x;
            if(y<H-24 && field[i]+field[i+4*W]+field[i+8*W]+field[i+13*W]+field[i+18*W]+field[i+23*W]+field[i-6+9*W]+field[i+6+9*W]==0)continue;
            // Phase moves upward. Trace back toward the body through the
            // wind so each flame remains attached when the fox turns.
            float bend=waveY[y];
            float tongue=Soft(.47f+.58f*waveX[x+(int)(bend*4)]+.19f*bend);
            float lift=2+15*tongue*tongue;
            float dx=wind+.16f*bend;
            float alpha=field[i];
            for(int j=1;j<=6;j++){
                float h=lift*j/6;
                float u=x+h*dx;
                float a=Sample(field,u,y+h);
                alpha=Math.Max(alpha,a);
            }
            if(alpha<.005f)continue;
            float interior=(field[i-6]+field[i+6]+field[i-6*W]+field[i+6*W])*.25f;
            float heat=.43f*interior+.23f*field[i]+.18f*tongue+.10f*waveY[y+7];
            int rgb=Mix(ramp[0],ramp[1],Soft((heat-.55f)*12));
            rgb=Mix(rgb,ramp[2],Soft((heat-.855f)*14));
            if(Alpha(i)>205 && ((source[i]>>16)&255)<42)rgb=0x29121a;
            output[i]=((int)(255*alpha)<<24)|Mix(0,rgb,alpha);
        }
        Ripple(); Mist(t); if(pixel)Pixelate(ramp,c);
    }
    void PaintFace(Cat c){
        using(var warm=new SolidBrush(Color.FromArgb(255,52,24,28))){
            for(int j=0;j<c.eyeCount;j++){
                PointF p=c.eyes[j];
                mask.FillEllipse(warm,p.X-3.9f,p.Y-2.65f,7.8f,5.3f);
                using(var lid=new Pen(warm,1.35f))mask.DrawBezier(lid,p.X-4,p.Y-2.3f,p.X-1,p.Y-1,p.X+1,p.Y-1,p.X+4,p.Y-2.3f);
            }
            if(!c.muzzle.IsEmpty)mask.FillEllipse(warm,c.muzzle.X-3,c.muzzle.Y-2,6,4.7f);
        }
        mask.Flush();
    }
    void Pixelate(int[] ramp,Cat c){
        if(sprite==null){
            sprite=new Bitmap(PW,PH,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            cells=new int[PW*PH];
        }
        // Keep the 252-wide grid centred. Quantize landmarks independently.
        for(int y=0;y<PH;y++)for(int x=0;x<PW;x++){
            int fog=0,count=0,hot=0,gold=0,dark=0;
            for(int j=0;j<Cell;j++)for(int k=0;k<Cell;k++){
                int p=output[(y*Cell+j)*W+x*Cell+k+2];
                if((uint)p>>24<128){fog+=(int)((uint)p>>24);continue;}
                count++;
                if((p&0xffffff)==0x29121a)dark++;
                else if((p&255)>90)hot++;
                else if(((p>>8)&255)>130)gold++;
            }
            int haze=fog/(Cell*Cell);
            cells[y*PW+x]=count<17?((haze<<24)|Mix(0,0x928998,haze/255f)):unchecked((int)0xff000000)|
                (dark>=6?0x29121a:hot*2>=count?ramp[2]:(gold+hot)*2>=count?ramp[1]:ramp[0]);
        }
        for(int j=-1;j<c.eyeCount;j++){
            PointF p=j<0?c.muzzle:c.eyes[j];
            if(p.IsEmpty)continue;
            int x=(int)((p.X-2)/Cell),y=(int)(p.Y/Cell);
            if(x>=0 && x<PW && y>=0 && y<PH)cells[y*PW+x]=unchecked((int)0xff361b21);
        }
        var bits=sprite.LockBits(new Rectangle(0,0,PW,PH),System.Drawing.Imaging.ImageLockMode.WriteOnly,sprite.PixelFormat);
        try{System.Runtime.InteropServices.Marshal.Copy(cells,0,bits.Scan0,cells.Length);}
        finally{sprite.UnlockBits(bits);}
    }
}
internal sealed class Drops {
    static readonly PointF[][] marks=Build();
    static PointF[][] Build(){
        var rng=new Random(731);var paths=new PointF[16][];
        for(int i=0;i<paths.Length;i++){
            var p=paths[i]=new PointF[32];
            for(int j=0;j<p.Length;j++){
                double a=j*Math.PI/16,r=.77+.16*Math.Sin(a*(3+i%3)+i)+rng.NextDouble()*.25;
                r+=.12*Math.Cos(2*a+i*.6);
                p[j]=new PointF((float)(r*Math.Cos(a)),(float)(r*Math.Sin(a)));
            }
        }
        return paths;
    }
    struct Drop {internal int Shape;internal float X,Y,V,Age,R;}
    readonly Drop[] list=new Drop[18];
    int next,shape;float delay;
    internal void Clear(){Array.Clear(list,0,list.Length);}
    internal bool Step(Motion m,float dt) {
        if(!m.Ink){Clear();return false;}
        bool active=false;delay-=dt;
        float k=m.Scale*m.CatFactor;
        if(delay<=0 && (m.Scatter>.27f || m.Cat.leftPaw+m.Cat.rightPaw+m.Cat.startle>.2f)){
            delay=.081f;
            float dir=m.Cat.WakeDirection;
            list[next]=new Drop{Shape=shape++ & 15,X=m.Cat.Position.X-8*k*dir,Y=m.Cat.Position.Y+5*k,V=k*(6+next%4*3),R=k*(1+next%3*.55f)};
            next=(next+1)%list.Length;
        }
        for(int i=0;i<list.Length;i++){
            if(list[i].R==0)continue;
            active=true;list[i].Age+=dt;
            if(list[i].Age>.75f){list[i].R=0;continue;}
            list[i].Y+=list[i].V*dt;list[i].V+=56*k*dt;
        }
        return active;
    }
    internal void Draw(Graphics g){
        foreach(var p in list)if(p.R>0){
            var state=g.Save();
            g.TranslateTransform(p.X,p.Y);
            
            float w=p.R*(.84f+1.14f*(float)Math.Sqrt(p.Age));
            g.ScaleTransform(w,w*(1.04f+.57f*p.Age));
            using(var b=new SolidBrush(Color.FromArgb((int)(252*(1-p.Age*p.Age/.5625f)),0,0,0))){
                g.FillClosedCurve(b,marks[p.Shape]);
                g.FillEllipse(b,1.27f,-.5f,.39f,.39f);
                g.FillEllipse(b,-.78f,1.2f,.25f,.25f);
            }
            g.Restore(state);
        }
    }
    internal void Expand(ref float l,ref float r,ref float t,ref float b){
        foreach(var p in list)if(p.R>0){l=Math.Min(l,p.X-5*p.R);r=Math.Max(r,p.X+5*p.R);t=Math.Min(t,p.Y-5*p.R);b=Math.Max(b,p.Y+5*p.R);}
    }
}

internal sealed partial class Cat {
    internal bool Vulpine,Liquid;
    float nod,nodVelocity,fluid,trot;
    internal float Span;
    internal string PoseName {get{return seat>.45f?"wait":Rest>.4f?"sleep":hunt>.2f?"hunt":lift>.1f?"jump":gallop>.5f?"gallop":trot>.4f?"trot":"step";}}
    void Charm(Graphics g,Motion m){
        g.TranslateTransform(m.Tip.X,m.Tip.Y);
        float squeeze=Math.Max(m.Left,m.Right);
        g.RotateTransform(-24+18*(m.Right-m.Left));
        g.ScaleTransform(m.Scale*(1+.1f*squeeze),m.Scale*(1-.18f*squeeze));
        int tint=m.Fire==0?0xde8464:(m.Fire==1 || m.Fire==4)?0xff9418:m.Fire==2?0xf9391b:0x13cfff;
        using(var chain=new Pen(C(0x9c6635),1.6f))g.DrawEllipse(chain,-3,15,6,7);
        if(m.Fire>0)using(var halo=new SolidBrush(Color.FromArgb(70,C(tint))))g.FillEllipse(halo,-11,-1,22,23);
        Oval(g,0x673e32,-8,2,16,17);Oval(g,Cream,-7,2,14,16);
        for(int i=-1;i<=1;i++){
            float y=Math.Abs(i)*2;
            Oval(g,0x724436,i*5-3,y-2,6,8);Oval(g,Cream,i*5-2.4f,y-1.6f,4.8f,7);
            Oval(g,tint,i*5-1.55f,y-1.35f,3.1f,3.6f);
        }
        Oval(g,tint,-4,7,8,6);Oval(g,0x322125,-1.2f,-1.2f,2.4f,2.4f);
    }
}



internal sealed partial class SmokeArt {
    internal bool Ink;
    internal int Center;
    // Merge overlapping deposits in a small density atlas around the pose.
    void InkField(Cat cat,float dt){
        var field=vapor.emitter;
        float t=(float)cat.SmokeTime;
        Array.Clear(output,0,output.Length);
        for(int i=4*W;i<W*(H-4);i++)
            field[i]=(Alpha(i)*4+Alpha(i-3)+Alpha(i+3)+Alpha(i-3*W)+Alpha(i+3*W))/2040f;
        // Gravity is screen vertical. Never advect from a neighbouring column.
        float decay=(float)Math.Exp(-dt*21);
        for(int x=6;x<W-6;x++){
            float pulse=.5f+.5f*(float)Math.Sin(x*.37+t*3.1+1.6*Math.Sin(x*.17-t));
            float depth=(2+7*pulse*pulse)*(1-.77f*cat.Rest);
            for(int y=10;y<H-6;y++){
                int i=y*W+x;
                float core=field[i];
                if(core+field[i-3*W]+field[i-6*W]+field[i-9*W]+vapor.previous[i]<.01f){vapor.next[i]=0;continue;}
                float falling=Sample(field,x,y-depth);
                float mid=Sample(field,x,y-depth*.5f);
                float old=Sample(vapor.previous,x,y-dt*42)*decay;
                float mass=Math.Max(core,Math.Max(.64f*mid,.47f*falling));
                mass=Math.Max(mass,Math.Min(old,core+mid+falling));
                vapor.next[i]=mass;
            float opacity=Soft((mass-.205f)*5.8f);
            output[i]=(int)(opacity*255)<<24;
            if((source[i]&255)>92)output[i]=source[i];
        }
    }

    }
    // Stratify the current silhouette by occupied columns, including the tail.
    readonly int[] tops=new int[W],columns=new int[W];
    void Mist(float t){
        int count=0;
        for(int x=4;x<W-4;x++){
            int y=8;
            while(y<H-8 && ((uint)output[y*W+x]>>24)<135)y++;
            if(y>=H-8)continue;
            tops[x]=y;columns[count++]=x;
            // Paired light/shade bands suggest moving air outside the flame.
            for(int h=1;h<=Math.Min(y,24);h++){
                int i=(y-h)*W+x;
                if(output[i]!=0)continue;
                float phase=waveX[x]*2+waveY[y-h]+h*.42f;
                float ripple=(float)Math.Sin(phase)*(1-h/24f);
                int a=(int)(Math.Abs(ripple)*34);
                output[i]=(a<<24)|Mix(0,ripple>0?0xffeed9:0x493844,a/255f);
            }
        }
        if(count==0)return;
        for(int j=0;j<8;j++){
            float phase=t*(.72f+.043f*(j%3))+j*.618f;
            float age=phase-(float)Math.Floor(phase);
            int x=columns[(int)((j+.5f)*count/8)];
            float r=6+age*12;
            float u=x+age*(8*(float)Math.Sin(t*2+j)-vapor.windX*23),v=tops[x]-age*36;
            for(int l=0;l<3;l++){
                float angle=t*1.9f+l*2.094f+j;
                int cx=(int)(u+r*.53*Math.Cos(angle)),cy=(int)(v+r*.39*Math.Sin(angle));
                float strength=42*(float)Math.Sin(age*Math.PI);
                int radius=(int)r;
                for(int yy=Math.Max(0,cy-radius);yy<=Math.Min(H-1,cy+radius);yy++)
                for(int xx=Math.Max(0,cx-radius);xx<=Math.Min(W-1,cx+radius);xx++){
                    int i=yy*W+xx,old=(int)((uint)output[i]>>24);
                    if(old>=120)continue;
                    float q=1-((xx-cx)*(xx-cx)+1.2f*(yy-cy)*(yy-cy))/(r*r);
                    if(q<=0)continue;
                    int a=Math.Min(120,old+(int)(strength*q*q));
                    output[i]=(a<<24)|Mix(0,0x8e8793,a/255f);
                }
            }
        }
    }
    void Ripple(){
        for(int y=8;y<H-12;y++)for(int x=4;x<W-4;x++){
            int i=y*W+x;
            if(output[i]!=0 || output[i+W*8]==0)continue;
            int k=i+W*(4+(int)(3*waveX[x]))+(int)(waveY[y]*3);
            int p=output[k];
            if(p==0)continue;
            int a=(int)(48+26*waveY[y]);
            output[i]=(a<<24)|Mix(0,p&0xffffff,a/255f);
        }
    }
}

