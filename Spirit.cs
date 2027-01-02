using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

internal sealed partial class SmokeArt
{
    // Bounded semi-Lagrangian density field in a moving frame of reference.
    // The pose is an emitter, not a clip. Only Smoke Spirit owns these grids.
    sealed class Vapor {
        internal float[] previous=new float[W*H],next=new float[W*H];
        internal readonly float[] emitter=new float[W*H];
        internal Cat owner;
        internal double time=-1;
        internal PointF last;
        internal float windX,windY,energy;
    }
    readonly Vapor vapor;
    internal bool Black;
    static float Sample(float[] field,float x,float y) {
        if(x<0 || y<0 || x>=W-1 || y>=H-1) return 0;
        int u=(int)x,v=(int)y,i=v*W+u;
        float a=x-u,b=y-v;
        return (field[i]*(1-a)+field[i+1]*a)*(1-b)+(field[i+W]*(1-a)+field[i+W+1]*a)*b;
    }
    static float Sat(float value) {return Math.Min(1,Math.Max(0,value));}
    void DrawSpirit(Graphics g,Cat cat,float scale) {
        var v=vapor;
        float k=scale*Cat.SmokeScale*.5f;
        if(v.owner!=cat || v.time!=cat.SmokeTime) {
            bool fresh=v.owner!=cat;
            if(fresh) {
                Array.Clear(v.previous,0,v.previous.Length);
                v.last=cat.Position; v.windX=v.windY=v.energy=0;
            }
            float dt=fresh?.033f:(float)Math.Min(.15,Math.Max(.001,cat.SmokeTime-v.time));
            float rate=1-(float)Math.Exp(-dt*10);
            float dx=(cat.Position.X-v.last.X)/k,dy=(cat.Position.Y-v.last.Y)/k;
            float length=(float)Math.Sqrt(dx*dx+dy*dy);
            float speed=Sat(length/(dt*460));
            v.energy+=rate*(speed-v.energy);
            v.windX+=rate*(dx/Math.Max(1,length)*speed-v.windX);
            v.windY+=rate*(dy/Math.Max(1,length)*speed-v.windY);
            v.last=cat.Position;v.owner=cat;v.time=cat.SmokeTime;
            mask.Clear(Color.Transparent);
            cat.flameFace=Fire>0;
            cat.eyeCount=0;cat.muzzle=PointF.Empty;
            cat.Pose(mask,X,Y,2/Cat.SmokeScale,false);
            cat.flameFace=false;
            mask.Flush(FlushIntention.Sync);
            var bits=tile.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadWrite,tile.PixelFormat);
            try {
                Marshal.Copy(bits.Scan0,source,0,source.Length);
                if(Ink)InkField(cat,dt);else if(Fire!=0) Burn(cat); else if(Black) Condense(cat,dt); else Evolve(cat,dt);

                Marshal.Copy(output,0,bits.Scan0,output.Length);
            } finally {tile.UnlockBits(bits);}
            if(Fire>0 && Fire!=4)PaintFace(cat);
            var swap=v.previous;v.previous=v.next;v.next=swap;
        }

        var filter=g.InterpolationMode;
        if(Fire==4){
            var state=g.Save();
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(sprite,(float)Math.Round(cat.Position.X-(X-2)*k),(float)Math.Round(cat.Position.Y-Y*k),PW*Cell*k,PH*Cell*k);
            g.Restore(state);return;
        }
        if(Black || Fire>0) g.InterpolationMode=InterpolationMode.Bilinear;
        g.DrawImage(tile,cat.Position.X-X*k,cat.Position.Y-Y*k,W*k,H*k);
        if(Black || Fire>0) g.InterpolationMode=filter;
    }
    // Transport the outer veil independently. The animated anatomical
    // emitter is always the opaque lower bound, even during a hard turn.
    void Condense(Cat cat,float dt) {
        var v=vapor;
        float t=(float)(v.time%128),e=v.energy;
        float decay=(float)Math.Exp(-dt*(13-1.6f*e));
        float bend=(2.6f+3.4f*e)*(1-.8f*cat.Rest);
        float replenish=1-(float)Math.Exp(-dt*22);
        float driftX=dt*v.windX*61,driftY=dt*(v.windY*56+22);
        int left=W,right=0,top=H,bottom=0;
        Array.Clear(output,0,output.Length);
        Array.Clear(v.next,0,v.next.Length);
        for(int i=2*W;i<W*(H-2);i++) {
            v.emitter[i]=Alpha(i)/255f;
            if(source[i]==0 && v.previous[i]<.025f) continue;
            int row=i/W,col=i%W;
            left=Math.Min(left,col);right=Math.Max(right,col);
            top=Math.Min(top,row);bottom=Math.Max(bottom,row);
        }
        left=Math.Max(2,left-14);right=Math.Min(W-3,right+14);
        top=Math.Max(2,top-14);bottom=Math.Min(H-3,bottom+14);
        for(int y=top;y<=bottom;y++) for(int x=left;x<=right;x++) {
            int i=y*W+x;
            float u=(x-X)/25f,w=(y-Y)/24f;
            float a=Noise(w+t,u+19),b=Noise(u-t,w+7);
            float roll=Noise(1.7f*u+.72f*a,1.8f*w+.73f*b+t);
            float ox=x+driftX+dt*47*(a+.56f*roll);
            float oy=y+driftY+dt*43*(b-.48f*roll);
            // Spread the advected gas across the flow before replenishing
            // it, so individual past poses cannot print into the trail.
            float spread=1.6f+2.6f*e;
            float old=(Sample(v.previous,ox,oy)*2+
                Sample(v.previous,ox-spread,oy)+Sample(v.previous,ox+spread,oy)+
                Sample(v.previous,ox,oy-spread)+Sample(v.previous,ox,oy+spread))*(decay/6);
            float core=v.emitter[i];
            float edge=Sample(v.emitter,x+bend*(a+.44f*roll),y+bend*(b-.38f*roll));
            float fresh=Math.Max(core,edge*.83f);
            float density=old+(1-old)*fresh*replenish;
            v.next[i]=density<.025f?0:density;
            // Continuous edge coverage. A dilute plume can detach, but
            // never removes a pixel of the head, feet, tail or torso.
            float rim=Sat((edge-.18f)*1.24f)*(.135f+.038f*roll);
            float veil=old*old*(.025f+.16f*e)*(.81f+.19f*roll);
            float coverage=Math.Max(core,1-(1-rim)*(1-veil));
            output[i]=((int)(coverage*255+.5f)<<24) | (source[i]&0xffffff);
        }
    }
    void Evolve(Cat cat,float dt) {
        var v=vapor;
        float t=(float)(v.time),energy=v.energy,twist=cat.Twist;
        float disperse=Sat(energy*.91f+cat.Jump*.23f);
        float flow=dt*(.72f+.47f*energy);
        float decay=(float)Math.Exp(-dt*(6.1f-1.6f*disperse));
        float mix=1-(float)Math.Exp(-dt*24);
        // Soften the emitter; narrow features retain a dense centre.
        for(int i=2*W;i<W*(H-2);i++)
            v.emitter[i]=(Alpha(i)*4+Alpha(i-2)+Alpha(i+2)+Alpha(i-W*2)+Alpha(i+W*2))/2040f;
        for(int y=3;y<H-3;y++) for(int x=3;x<W-3;x++) {
            int i=y*W+x;
            float u=(x-X)*.028f,w=(y-Y)*.036f;
            float a=Noise(u+t*.42f,w+.4f*u),b=Noise(w+t*.51f,u-.48f*w+31);
            float q=u+.52f*b+.28f*twist*a,r=w+.48f*a;
            float curl=Noise(q*1.65f,r*1.3f+t*.82f);
            float billow=Noise(2.1f*r+t*.94f,2.1f*q+.42f*curl);
            float swirl=27+68*disperse;
            // Advect old smoke independently of the cat, with counter-rotating
            // eddies and a slight upward drift. Nothing is spawned offscreen.
            float ox=x+flow*(v.windX*124+(b+.45f*curl)*swirl);
            float oy=y+flow*(v.windY*92+24+cat.Jump*30-(a+.43f*billow)*swirl);
            float old=Sample(v.previous,ox,oy)*decay;
            float raw=v.emitter[i];
            // Two moving cloud layers share the pose as a source of vapour.
            // Only accumulated optical depth contributes to the visible image.
            float warp=4+disperse*4;
            float near=Sample(v.emitter,x+warp*(a+.42f*curl),y+warp*(b+.4f*billow));
            float far=Sample(v.emitter,x-5*b,y+4-4*a);
            float cloud=Soft(.52f+.44f*curl+.27f*billow+.15f*a);
            float born=(.44f*raw+.36f*near+.20f*far)*(.60f+.39f*cloud);
            // Double the decay rate only for detached vapour. Keep fresh emission intact.
            float support=Soft(2*raw+.7f*near+.3f*far);
            old*=decay+(1-decay)*support;
            float density=old+born*mix*(1-old);
            float fade=Sat(Math.Min(Math.Min(x,W-1-x),Math.Min(y,H-1-y))/18f);
            v.next[i]=density*fade;
            float depth=density*(.77f+.32f*cloud);
            float opacity=fade*.91f*(1-(1-depth)*(1-depth));
            // Broad upper highlights, with shadows under overlapping billows.
            float shade=Sample(v.previous,x-4,y-8);
            int tone=(int)(99+52*curl+29*billow+17*b+47*(density-shade)+24*(1-density));
            tone=Math.Max(65,Math.Min(174,tone));
            if((source[i]&255)>104) {tone=204;opacity=.93f;}
            int alpha=(int)(opacity*244);
            if(x==X && y==Y-10)Center=alpha;
            output[i]=(alpha<<24)|((tone*alpha/255)<<16)|(((tone+7)*alpha/255)<<8)|((tone+18)*alpha/255);
        }
    }
}






