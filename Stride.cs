using System;

// Travel determines cycle phase. Contact distance, rather than a fixed
// fraction of the cycle, limits how long a paw can stay on the ground.
internal sealed partial class Cat {
    readonly bool[] liftedEarly=new bool[4];
    float paceFilter,brisk,canter,strideLength,supportPart,extreme,burstTime;
    internal float Sprint {get;private set;}
    internal void SampleDash(Motion m,float dt){
        float delta=started?Math.Abs(m.Tip.X-last.X)/Math.Max(.1f,m.Scale):0;
        float verticalTravel=Math.Abs(m.Tip.Y-last.Y)/Math.Max(.1f,m.Scale);
        bool sharp=delta>verticalTravel*1.35f && delta>dt*3000;
        extreme=sharp?extreme+delta:0;
        if(!m.Busy && extreme>190)burstTime=.34f;
        else burstTime=Math.Max(0,burstTime-dt);
        Sprint=Approach(Sprint,burstTime>0 && !m.Busy?1:0,dt,.074f);
    }
    float AdvanceStride(float speed,float travel,float dt,bool suspended){
        paceFilter=Approach(paceFilter,suspended?0:speed,dt,.083f);
        brisk=Smooth((paceFilter-49)/106);
        float diagonal=Smooth((paceFilter-145)/112);
        canter=Smooth((paceFilter-245)/138);
        float bound=Smooth((paceFilter-365)/225);
        float target=.46f*canter+.54f*bound;
        gallop=Approach(gallop,suspended?0:target,dt,.064f);
        trot=Approach(trot,suspended?0:diagonal*(1-gallop),dt,.062f);
        float drive=Sprint*gallop;
        float natural=Vulpine?38+13*brisk+20*diagonal+27*canter+36*bound:
                              32+11*brisk+23*diagonal+22*canter+31*bound;
        float hz=(Vulpine?2.55f:2.7f)+.52f*brisk+.42f*diagonal+.45f*bound+1.05f*drive;
        strideLength=Math.Max(natural,paceFilter/hz);
        float plantDistance=(Vulpine?19:15)+brisk*2+diagonal;
        supportPart=Math.Min(.61f,plantDistance/strideLength);
        WindPose(paceFilter,dt);
        return suspended?0:Math.Min(dt*hz,travel/strideLength);
    }
}

