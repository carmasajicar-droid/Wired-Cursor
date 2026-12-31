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
        if(pixel)Pixelate(ramp,c);
    }
    void PaintFace(Cat c){
        using(var warm=new SolidBrush(Color.FromArgb(255,52,24,28))){
            for(int j=0;j<c.eyeCount;j++){
                PointF p=c.eyes[j];
                mask.FillEllipse(warm,p.X-3.6f,p.Y-3.9f,7.2f,7.8f);
                mask.FillEllipse(Brushes.Ivory,p.X-2,p.Y-2.6f,2.4f,2.4f);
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
            int count=0,hot=0,gold=0,dark=0;
            for(int j=0;j<Cell;j++)for(int k=0;k<Cell;k++){
                int p=output[(y*Cell+j)*W+x*Cell+k+2];
                if((uint)p>>24<128)continue;
                count++;
                if((p&0xffffff)==0x29121a)dark++;
                else if((p&255)>90)hot++;
                else if(((p>>8)&255)>130)gold++;
            }
            cells[y*PW+x]=count<17?0:unchecked((int)0xff000000)|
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
    struct Drop {internal float X,Y,U,V,Age,R;}
    readonly Drop[] list=new Drop[18];
    int next;float delay;
    internal void Clear(){Array.Clear(list,0,list.Length);}
    internal bool Step(Motion m,float dt) {
        if(!m.Ink){Clear();return false;}
        bool active=false;delay-=dt;
        float k=m.Scale*m.CatFactor;
        if(delay<=0 && (m.Scatter>.27f || m.Cat.leftPaw+m.Cat.rightPaw+m.Cat.startle>.2f)){
            delay=.052f;
            float dir=m.Cat.WakeDirection;
            list[next]=new Drop{X=m.Cat.Position.X-8*k*dir,Y=m.Cat.Position.Y+5*k,U=k*((next%3-1)*32-80*dir),V=-k*(30+next%4*17),R=k*(1+next%3*.55f)};
            next=(next+1)%list.Length;
        }
        for(int i=0;i<list.Length;i++){
            if(list[i].R==0)continue;
            active=true;list[i].Age+=dt;
            if(list[i].Age>.48f){list[i].R=0;continue;}
            if(list[i].Age<.21f){list[i].X+=list[i].U*dt;list[i].Y+=list[i].V*dt;list[i].V+=620*k*dt;}
        }
        return active;
    }
    internal void Draw(Graphics g){
        foreach(var p in list)if(p.R>0){
            float w=p.Age<.21f?p.R:p.R*1.65f;
            using(var b=new SolidBrush(Color.FromArgb((int)(220*(1-p.Age/.48f)),0,0,0)))
                g.FillEllipse(b,p.X-w,p.Y-p.R,2*w,2*p.R);
        }
    }
    internal void Expand(ref float l,ref float r,ref float t,ref float b){
        foreach(var p in list)if(p.R>0){l=Math.Min(l,p.X-2*p.R);r=Math.Max(r,p.X+2*p.R);t=Math.Min(t,p.Y-2*p.R);b=Math.Max(b,p.Y+2*p.R);}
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


