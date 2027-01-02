using System;
using System.Drawing;
using System.Drawing.Drawing2D;

internal sealed partial class Cat {
    double sleepAt=-1;
    internal void TrackSleep(Motion m,bool action){
        if(Rest<1 || quiet<1 || wake>0 || m.Busy || action){sleepAt=-1;return;}
        if(sleepAt<0)sleepAt=AirTime;
    }
    internal RectangleF Letters {get;private set;}
    internal int DrawSleep(Graphics g,Motion m,Desktop desk){
        Letters=RectangleF.Empty;
        if(sleepAt<0 || Rest<1 || desk==null)return 0;
        int idx=desk.Index(Point.Round(Position));if(idx<0)return 0;
        Rectangle screen=desk.Screens[idx];
        float k=m.Scale*m.CatFactor;
        float unit=Math.Max(.64f,k);
        float side=turn<0?-1:1;
        if(Position.X+side*37*unit<screen.Left || Position.X+side*37*unit>=screen.Right)side=-side;
        bool low=Position.Y-screen.Top<54*unit;
        int tint=m.Fire==3?0x79ddff:m.Fire==2?0xff9a72:m.Fire>0?0xffd66c:m.Fox!=null?0xffbc82:
                 m.Spirit?0xcbd6e8:m.Ink?0xd4c4fa:0xffe69b;
        int count=0;
        double time=AirTime-sleepAt;
        for(int i=0;i<3;i++){
            double a=time-i*.87;if(a<0)continue;
            float t=(float)(a%3.1)/2.28f;if(t>=1)continue;
            float fade=Smooth(t*5)*Smooth((1-t)*3);
            float size=unit*(5.6f+3.4f*t);
            float x=Position.X+side*unit*((low?22:10)+10*t+1.6f*(float)Math.Sin(t*5));
            float y=Position.Y-unit*(low?7+13*t:20+25*t);
            float radius=size*.85f+1;
            if(x-radius<screen.Left || x+radius>=screen.Right || y-radius<screen.Top || y+radius>=screen.Bottom)continue;
            float dx=x-m.Tip.X,dy=y-m.Tip.Y;
            if(dx*dx+dy*dy<Math.Pow(radius+10*m.Scale,2) || fade<.01f)continue;
            var bounds=new RectangleF(x-radius,y-radius,radius*2,radius*2);
            Letters=count==0?bounds:RectangleF.Union(Letters,bounds);
            var state=g.Save();
            Color color=Color.FromArgb((int)(248*fade),C(tint));
            Color shade=Color.FromArgb((int)(205*fade),31,33,51);
            if(m.Fire==4){
                g.SmoothingMode=SmoothingMode.None;
                int step=Math.Max(1,(int)Math.Round(size/5));
                g.TranslateTransform((float)Math.Round(x-2.5*step),(float)Math.Round(y-2.5*step));
                using(var dark=new SolidBrush(shade))using(var light=new SolidBrush(color)){
                    for(int pass=0;pass<2;pass++)for(int row=0;row<5;row++){
                        int start=row==0||row==4?0:4-row;
                        int width=start==0?5:1;
                        int border=1-pass;
                        g.FillRectangle(pass==0?dark:light,start*step-border,row*step-border,width*step+2*border,step+2*border);
                    }
                }
            }else{
                g.TranslateTransform(x,y);g.RotateTransform(-10*side);
                float r=size*.43f;
                PointF[] z={new PointF(-r,-r),new PointF(r,-r),new PointF(-r,r),new PointF(r,r)};
                for(int pass=0;pass<2;pass++)using(var p=new Pen(pass==0?shade:color,size*.205f+(pass==0?1.55f:0))){
                    p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;g.DrawLines(p,z);
                }
            }
            g.Restore(state);count++;
        }
        return count;
    }
}
