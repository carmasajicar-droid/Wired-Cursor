using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Footprints follow the shared rig, never the laser or the pointer.
internal sealed class Fox {
    struct Print {internal float X,Y,Angle,Life,Size;}
    readonly Print[] prints=new Print[26];
    int next;
    internal int Fire;
    internal int Count {get;private set;}
    internal void Contact(PointF at,float angle,float k) {
        prints[next]=new Print{X=at.X,Y=at.Y,Angle=angle,Life=Fire==0?.79f:1.29f,Size=k};
        next=(next+1)%prints.Length;
    }
    internal bool Step(Motion m,float dt) {
        Count=0;
        for(int i=0;i<prints.Length;i++)if((prints[i].Life-=dt)>0)Count++;
        return Count>0;
    }
    internal void Expand(ref float l,ref float r,ref float t,ref float b) {
        foreach(var p in prints)if(p.Life>0){
            float a=10*p.Size;
            l=Math.Min(l,p.X-a);r=Math.Max(r,p.X+a);
            t=Math.Min(t,p.Y-a);b=Math.Max(b,p.Y+a);
        }
    }
    internal void Draw(Graphics g) {
        foreach(var p in prints) if(p.Life>0) {
            if(Fire==4){
                var state=g.Save();
                g.SmoothingMode=SmoothingMode.None;
                float grid=p.Size*3.5f;
                g.TranslateTransform((float)Math.Round(p.X/grid)*grid,(float)Math.Round(p.Y/grid)*grid);
                g.RotateTransform(90*(float)Math.Round(p.Angle/90));
                g.ScaleTransform(grid,grid);
                float life=p.Life/1.29f;
                using(var b=new SolidBrush(Color.FromArgb((int)(210*life*life),235,(int)(65+150*life),33))){
                    g.FillRectangle(b,-1,0,2,1);
                    g.FillRectangle(b,-2,-1,1,1);
                    g.FillRectangle(b,1,-1,1,1);
                    g.FillRectangle(b,0,-2,1,1);
                }
                g.Restore(state);continue;
            }
            var save=g.Save();g.TranslateTransform(p.X,p.Y);g.RotateTransform(p.Angle);g.ScaleTransform(p.Size,p.Size);
            float t=p.Life/(Fire==0?.79f:1.29f);
            Color tint=Color.FromArgb((int)(80*t),211,105,46);
            if(Fire!=0){
                Color hot=Fire==3?Color.FromArgb(95,235,255):Fire==2?Color.FromArgb(255,131,41):Color.FromArgb(255,218,87);
                Color cool=Fire==3?Color.FromArgb(33,67,180):Color.FromArgb(160,46,19);
                float blend=t*t*t;
                tint=Color.FromArgb((int)(180*t*t),(int)(cool.R+(hot.R-cool.R)*blend),(int)(cool.G+(hot.G-cool.G)*blend),(int)(cool.B+(hot.B-cool.B)*blend));
                using(var halo=new SolidBrush(Color.FromArgb((int)(63*blend),hot)))g.FillEllipse(halo,-6,-6,12,11);
                using(var core=new SolidBrush(Color.FromArgb((int)(240*blend),255,242,202)))g.FillEllipse(core,-2,0,4,3);
            }
            using(var b=new SolidBrush(tint)) {
                g.FillEllipse(b,-2.8f,-.5f,5.6f,4);
                for(int i=-1;i<=1;i++)g.FillEllipse(b,i*2.7f-1.1f,-4.5f+Math.Abs(i),2.2f,2.7f);
            }
            g.Restore(save);
        }
    }
}

internal sealed partial class Cat {
    bool fox;
    const int Ginger=0xe47a35, Cream=0xfff4df, Chestnut=0xac4c25, Coffee=0x100b09;
    // A small fixed swatch follows the part's local axes. No frame noise.
    static class Plush {
        internal static readonly TextureBrush Nap=Swatch();
        static TextureBrush Swatch() {
            using(var tile=new Bitmap(96,96))
            using(var g=Graphics.FromImage(tile))
            using(var sun=new Pen(Color.FromArgb(48,255,248,213),1.2f))
            using(var shade=new Pen(Color.FromArgb(32,91,36,17),1.1f)) {
                var rng=new Random(722);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                for(int i=0;i<870;i++) {
                    int x=rng.Next(96),y=rng.Next(96);
                    g.DrawLine(i%2==0?sun:shade,x,y,x+rng.Next(-2,2),y+rng.Next(1,4));
                }
                g.Flush();
                var brush=new TextureBrush(tile,WrapMode.TileFlipXY);
                brush.ScaleTransform(.25f,.25f);
                return brush;
            }
        }
        internal static void Stuff(Graphics g,GraphicsPath p,int light,int dark) {
            var box=p.GetBounds();box.Inflate(1,1);
            using(var cloth=new LinearGradientBrush(box,C(light),C(dark),80f))
                g.FillPath(cloth,p);
            g.FillPath(Nap,p);
        }
        internal static void Seam(Graphics g,float x,float y,float a,float b,float c,float d,float u,float v) {
            using(var thread=new Pen(Color.FromArgb(154,255,219,159),.42f)) {
                thread.DashPattern=new float[]{2.6f,2.1f};
                thread.DashCap=DashCap.Round;
                g.DrawBezier(thread,x,y,a,b,c,d,u,v);
            }
        }
    }
    void FeltEar(Graphics g,float x,float y,float facing,bool inner,float sweep=0) {
        var saved=g.Save();g.TranslateTransform(x,y);g.RotateTransform(-sweep*34);g.ScaleTransform(facing,1);
        using(var path=new GraphicsPath()) {
            path.AddBezier(-5,1,-4,-1,1,-9,3,-7);
            path.AddBezier(3,-7,4.6f,-6,4,0,3,4);
            path.CloseFigure();
            Plush.Stuff(g,path,0xe88943,0xae4a24);
            if(inner) {
                path.Reset();
                path.AddBezier(-2,0,0,-2,1,-5,2,-4.7f);
                path.AddBezier(2,-4.7f,3,-4,2.6f,0,2,2);
                Plush.Stuff(g,path,0x964322,0xf2ac77);
            }
        }
        g.Restore(saved);
    }
    void VixenLeg(Graphics g,bool fore,bool near,float root,float height,float bow) {
        int i=(fore?1:0)+(near?2:0);
        PointF stride=brush.feet[i];
        float side=near?1:-1;
        float toe=(fore?11:-11)+side*1.25f+stride.X;
        float y=12+stride.Y+side*.65f;
        float slap=fore?(near==(turn<0)?leftPaw:rightPaw):0;
        if(fore) {
            toe+=12*bow+8*bat;
            toe+=(Limit(aimX*face,36)-toe)*slap;
            y+=(Limit(aimY,14)-y)*slap-24*slap*(1-slap)-bat*6;
            if(near){toe+=(16-toe)*wash;y+=(-6-y)*wash;}
        } else toe-=3*bow;
        if(attack){toe+=(fore?13:-9)*lift;y-=7*lift;}
        y-=startle*6;toe+=startle*(fore?4:-4);
        // Solve shoulder/elbow/carpus or pelvis/stifle/hock, then the short distal segment.
        float ankle=(fore?1.5f:3.3f)*(1-brush.extend)+(fore?4.5f:-5.5f)*brush.extend;
        float heel=toe-ankle,hy=y-(float)Math.Sqrt((fore?25:45)-ankle*ankle);
        float dx=heel-root,dy=hy-height;
        float d=Math.Max(.01f,Length(dx,dy)),bone=fore?8.1f:8.6f;
        float scale=Math.Min(1,1.99f*bone/d);
        if(scale<1){toe+=dx*(scale-1);y+=dy*(scale-1);heel=root+dx*scale;hy=height+dy*scale;}
        float bend=(fore?-1:1)*Math.Min(5.5f,(float)Math.Sqrt(Math.Max(0,bone*bone-.25f*d*d)));
        float kx=(root+heel)*.5f+dy*bend/d,ky=(height+hy)*.5f-dx*bend/d;
        Color fur=C(near?Ginger:Chestnut),sock=C(near?0x884022:0x63321e);
        FoxStroke(g,fur,fore?6:8,root,height,root,height+2,kx,ky-1,kx,ky);
        FoxStroke(g,fur,5,kx,ky,kx,ky+1,heel,hy-2,heel,hy);
        FoxStroke(g,sock,4.4f,heel,hy,heel,hy+1,toe-1,y-1,toe,y);
        Oval(g,near?Cream:0xe9c5a6,toe-2.1f,y-1.95f,6.6f,4.2f);
    }
    void Vixen(Graphics g,float fold=0) {
        var bodyPose=g.Save();
        g.TranslateTransform(0,fold*3);
        g.ScaleTransform(1-.65f*fold,1-.56f*fold);
        float bow=Math.Max(stretch,Math.Max(0,-scrollPose));
        float flex=(Span-22-bow)*.5f;
        float pitch=trot*(float)Math.Sin(phase)*.78f+brush.pitch;
        float hip=-11-flex,shoulder=11+flex+bow;
        float rump=-7+pitch-bounce-3*bow-.6f*brush.gather+2*hunt;
        float chest=-6-pitch-bounce+11*bow+3*stalk+2*hunt;

        float neck=shoulder+8+bat+brush.gather*2,head=chest+.45f*brush.nod-9+2.35f*tuck+brush.sniff*(3+(float)Math.Sin(quiet*22))+brush.dive*7-5*scrollPose*(scrollPose>0?1:0)+4*bow+wash*6;
        float wave=brush.balance+2*(float)Math.Sin(breath)+tail[4]*.45f;
        float end=hip-28+pitch*.45f+wave*.4f+3*bow;
        float drop=1+wave-pitch-8*gallop-6*brush.extend+5*bow+hunt*3*(float)Math.Sin(AirTime*22);
        BrushTail(g,hip,rump-2,hip-10,rump-6+5*brush.extend,end+10,drop+6-6*brush.extend,end,drop);
        VixenLeg(g,false,false,hip,rump,bow);
        VixenLeg(g,true,false,shoulder,chest,bow);
        using(var body=new GraphicsPath()) {
            body.AddBezier(hip-5,rump,hip-7,rump-14+flex*2,1,(chest+rump)*.5f-6-10*brush.gather,shoulder,chest-7);
            body.AddBezier(shoulder,chest-7,shoulder+5,chest-9,neck-6,head-4,neck,head-4);
            body.AddLine(neck,head-4,neck+2,head+5);
            body.AddBezier(neck+2,head+5,shoulder+5,chest+10,shoulder,chest+8,shoulder-5,chest+6);
            body.AddBezier(shoulder-5,chest+6,-7,chest+6-8*brush.gather,hip-3,rump+9,hip-5,rump);
            Plush.Stuff(g,body,0xffac55,0xc65822);
            Plush.Seam(g,hip-3,rump-4,hip,rump-10,0,chest-5,shoulder-2,chest-5);
        }
        using(var bib=new GraphicsPath())
        using(var pale=new SolidBrush(C(Cream))) {
            bib.AddBezier(neck-5,head+1,neck-6,head+7,shoulder+5,chest+1,shoulder-1,chest+7);
            bib.AddBezier(shoulder-1,chest+7,shoulder+7,chest+7,neck+2,head+6,neck+4,head+3);
            g.FillPath(pale,bib);g.FillPath(Plush.Nap,bib);
        }
        VixenLeg(g,false,true,hip,rump,bow);
        VixenLeg(g,true,true,shoulder,chest,bow);
        g.Restore(bodyPose);
        if(fold>.02f){
            var bed=g.Save();
            float k=Smooth(fold*1.35f);
            g.ScaleTransform(k,k);
            Den(g,fold);g.Restore(bed);
        }
        var saved=g.Save();
        g.TranslateTransform(neck*(1-fold)+3*fold,head*(1-fold)-5*fold);
        if(fold>.22f){
            g.RotateTransform(20-28*fold);
            g.ScaleTransform(1.12f,1.06f);
            FoxHead(g,.84f*(1-fold),Smooth((fold-.4f)*2));
            g.Restore(saved);return;
        }
        g.RotateTransform(35*brush.dive+brush.sniff*12+gaze*19-17*Math.Max(0,scrollPose)+wash*24-12*bow);
        g.ScaleTransform(1.02f,.99f+.22f*hunt);
        FoxProfile(g);g.Restore(saved);
    }
    // Taper the brush along a cubic spine. The white blaze bends with the tip.
    void BrushTail(Graphics g,float x,float y,float a,float b,float c,float d,float u,float v) {
        PointF[] outline=new PointF[34];
        for(int i=0;i<=16;i++) {
            float t=i/16f,s=1-t;
            float px=s*s*s*x+3*s*s*t*a+3*s*t*t*c+t*t*t*u;
            float py=s*s*s*y+3*s*s*t*b+3*s*t*t*d+t*t*t*v;
            float dx=s*s*(a-x)+2*s*t*(c-a)+t*t*(u-c);
            float dy=s*s*(b-y)+2*s*t*(d-b)+t*t*(v-d);
            float width=(3.1f*s+5.25f*(float)Math.Sin(Math.PI*t))*(1-.18f*t*t)/Math.Max(.01f,Length(dx,dy));
            outline[i]=new PointF(px-dy*width,py+dx*width);
            outline[33-i]=new PointF(px+dy*width,py-dx*width);
        }
        using(var brush=new GraphicsPath()){
            brush.AddPolygon(outline);Plush.Stuff(g,brush,0xffa653,0xc65322);
        }
        using(var shade=new SolidBrush(Color.FromArgb(48,106,43,17))) {
            var underside=new PointF[22];
            Array.Copy(outline,17,underside,0,17);
            for(int j=0;j<5;j++) {
                int n=2+3*j;
                underside[17+j]=new PointF(.27f*outline[n].X+.73f*outline[33-n].X,.27f*outline[n].Y+.73f*outline[33-n].Y);
            }
            g.FillPolygon(shade,underside);
        }
        using(var white=new SolidBrush(C(Cream))) {
            PointF[] cap=new PointF[15];
            Array.Copy(outline,11,cap,0,12);
            cap[12]=new PointF(.25f*outline[10].X+.75f*outline[23].X,.25f*outline[10].Y+.75f*outline[23].Y);
            cap[13]=new PointF((outline[12].X+outline[21].X)/2,(outline[12].Y+outline[21].Y)/2);
            cap[14]=new PointF(.75f*outline[10].X+.25f*outline[23].X,.75f*outline[10].Y+.25f*outline[23].Y);
            g.FillPolygon(white,cap);g.FillPolygon(Plush.Nap,cap);
        }
    }
    void FoxProfile(Graphics g) {
        FeltEar(g,2-ear,-5,1,false,tuck);
        FeltEar(g,-5+ear,-5,-1,true,tuck);
        using(var faceShape=new GraphicsPath())
        using(var bib=new GraphicsPath()) {
            faceShape.AddBezier(-10,1,-11,-10,2,-12,7,-4);
            faceShape.AddBezier(7,-4,9,-1,12,-2,12,1);
            faceShape.AddBezier(12,1,12,6,3,9,-3,8);
            faceShape.AddBezier(-3,8,-8,8,-10,5,-10,1);
            Plush.Stuff(g,faceShape,0xffac55,0xd36528);
            bib.AddBezier(-8,2,-8,-2,1,3,9,1);
            bib.AddBezier(9,1,16,2,7,9,-2,8.5f);
            bib.AddBezier(-2,8.5f,-5,8,-8,6,-8,2);
            Plush.Stuff(g,bib,0xfffaeb,0xf5d7af);
            Plush.Seam(g,-7,3,-7,0,1,4,8,2);
        }
        if(flameFace)MarkFace(g,11.3f,1.1f,true);
        else Oval(g,0,9.3f,-.5f,4,3.2f);
        FoxEye(g,3,-2.05f,2.1f);
    }
    internal bool flameFace;
    internal int eyeCount;
    internal PointF muzzle;
    internal readonly PointF[] eyes=new PointF[2];
    readonly PointF[] landmark=new PointF[1];
    void MarkFace(Graphics g,float x,float y,bool nose){
        landmark[0]=new PointF(x,y);
        g.TransformPoints(CoordinateSpace.Device,CoordinateSpace.World,landmark);
        if(nose)muzzle=landmark[0];else eyes[eyeCount++]=landmark[0];
    }
    void FoxEye(Graphics g,float x,float y,float r) {
        if(flameFace){MarkFace(g,x,y,false);return;}
        r*=1.24f;
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(r,r);
        g.FillEllipse(Brushes.Black,-1,-1,2,2);
        using(var rim=new Pen(C(0x585352),.12f))g.DrawEllipse(rim,-.83f,-.83f,1.66f,1.66f);
        Oval(g,0x211e20,-.69f,-.69f,1.38f,1.38f);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
            g.FillEllipse(Brushes.Black,i*.355f-.21f,j*.355f-.21f,.42f,.42f);
        using(var thread=new Pen(C(0xffdfae),.195f)){
            thread.StartCap=thread.EndCap=LineCap.Round;
            g.DrawLine(thread,-.35f,-.35f,.35f,.35f);g.DrawLine(thread,-.35f,.35f,.35f,-.35f);
        }
        g.Restore(state);
    }
    void FoxHead(Graphics g,float yaw3,float shut) {
        float nose=5.8f*yaw3;
        for(int i=-1;i<=1;i+=2)
            FeltEar(g,i*6.7f-yaw3,-6+ear*.5f+i*yaw3+2*tuck,i,true,tuck*yaw3);
        using(var cheek=new GraphicsPath()) {
            cheek.AddBezier(-11,0,-11,-13,11,-13,11,0);
            cheek.AddBezier(11,0,11,6,nose+5,9,nose,9);
            cheek.AddBezier(nose,9,nose-5,9,-11,6,-11,0);
            Plush.Stuff(g,cheek,0xffb665,0xd96121);
            Plush.Seam(g,yaw3*2,-9,yaw3*2,-5,nose,0,nose,5);
        }
        using(var shape=new GraphicsPath()) {
            shape.AddBezier(-10,2,-10,-1,nose-4,2,nose,4);
            shape.AddBezier(nose,4,nose+4,2,10,-1,10,2);
            shape.AddBezier(10,2,10,6,nose+4,9,nose,9);
            shape.AddBezier(nose,9,nose-4,9,-10,6,-10,2);
            Plush.Stuff(g,shape,0xfffaeb,0xf6d9ba);
        }
        if(flameFace)MarkFace(g,nose,5.4f,true);
        else Oval(g,0,nose-1.7f,4.1f,3.4f,2.65f);
        for(int i=-1;i<=1;i+=2) {
            float x=nose*.62f+i*(4.7f-.84f*yaw3*yaw3);
            float y=-1.42f+i*yaw3*.35f;
            float r=2.02f*(1-.08f*Math.Max(0,i*yaw3));
            if(shut<.5f)FoxEye(g,x,y,r);
            else Curve(g,C(Coffee),1,x-r-.3f,y,x-.85f,y-1.4f*shut,x+.85f,y-1.4f*shut,x+r+.3f,y);
        }
    }
    void FoldFox(Graphics g) {
        float fold=Smooth((Rest-.05f)/.88f);
        Vixen(g,fold);
    }

    // The brush wraps forward as the shoulders settle into the haunches.
    void Den(Graphics g,float fold) {
        float air=(float)Math.Sin(breath)*fold;
        var saved=g.Save();
        g.TranslateTransform(0,-2-air*.28f);
        g.ScaleTransform(1+.012f*air,.74f+.26f*fold+.022f*air);
        Oval(g,0xb84413,-18,-17,36,32);
        using(var tailShape=new GraphicsPath())
        
        using(var ivory=new SolidBrush(C(Cream))) {
            tailShape.AddBezier(-15,-9,-24,5,-13,16,0,16);
            tailShape.AddBezier(0,16,11,16,18,10,18,0);
            tailShape.AddBezier(18,0,11,8,7,-2,1,-1);
            tailShape.AddBezier(1,-1,-10,3,-14,0,-15,-9);
            Plush.Stuff(g,tailShape,0xffaf54,0xda6628);
            using(var cap=new GraphicsPath()) {
                cap.AddBezier(-16,1,-14,9,-9,12,-4,12);
                cap.AddBezier(-4,12,-5,9,-6,6,-5,4);
                cap.AddBezier(-5,4,-9,4,-13,4,-16,1);
                g.FillPath(ivory,cap);
            }
        }
        BrushTail(g,-13,1,-18,17,5,16,12,6);
        g.Restore(saved);
    }
}







