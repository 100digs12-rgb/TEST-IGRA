using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        static readonly string[] ratSoles={"Back.Leg0.Foot","Back.Leg1.Foot","Back.Leg2.Foot","Back.Leg3.Foot"};

        void Scuttle(Puppet a,Enemy e)
        {
            var settings=rules.toys;
            float clock=a.clock;
            bool key=e.mind==Mind.WindKey,air=e.mind==Mind.Strike;
            float t=e.Phase;
            float prep=e.mind==Mind.Prime?Ease(0,.84f,t):air?1-Ease(0,.21f,t):0;
            bool missed=e.mind==Mind.Recover && !e.connectedHit;
            float settle=e.mind==Mind.Recover?1-Ease(0,missed?.16f:.93f,t):0;
            float flip=missed?Ease(0,settings.flip[0],t)+Ease(settings.flip[1],settings.flip[2],t):0;
            float back=Sin(flip*PI*.5f);
            float turning=Abs(Sin(flip*PI));
            float arc=air?Sin(PI*t):0;
            float fan=e.mind==Mind.Check?35:e.mind==Mind.Listen?21:4;
            if(missed)
            {
                var spin=Quaternion.Euler(0,0,180*flip+back*Sin(t*36)*5);
                var center=Vector3.up*.184f;
                a.root.localPosition+=center-spin*center;
                a.root.localRotation*=spin;
            }
            float run=key || air || missed?0:e.pace;
            float distance=e.stride/settings.mouseStride_m;
            float beat=Sin(distance*2*PI),sway=Sin(clock*5.23f);
            float anticipation=.024f*prep;
            float hop=-settings.mouseJump_deg*arc*Cos(PI*t);
            float tilt=prep*4+hop+5*settle;
            var body=a["Back"];
            body.Move(Vector3.up*(Abs(beat)*.011f*run-anticipation+.003f*sway-.012f*settle));
            body.Rotate(tilt,2.6f*beat*run,-4*beat*run);
            float startle=8*Sin(clock*7.33f);
            a["Back.Ear0"].Rotate(startle+prep*27+arc*18,-fan+14*Sin(clock*9),8*sway+back*24);
            a["Back.Ear1"].Rotate(-7*sway+prep*27+arc*26,fan-10*Sin(clock*10.4f),-6*sway-back*24);
            float angle=key?720*Ease(0,1,t):e.mind==Mind.Prime?168*Ease(.03f,.32f,t)+192*Ease(.52f,.78f,t):0;
            a["Back.Key"].Rotate(4*sway+back*9,e.stride*12+angle,6*beat*run+4*turning);
            a["Back.Chin"].Rotate(arc*32+4*prep+back*11+settle*7);
            a["Back.Wire0"].Rotate(10*sway,9*Sin(clock*17)+arc*19);
            a["Back.Wire1"].Rotate(-8*sway,7*Cos(clock*17)-arc*19);
            // The first link rises as the chassis compresses. The tip follows later.
            var cable=a["Back.Tail"];
            var bend=Quaternion.Euler(6+10*prep+arc*23+4*sway,6*beat*run+4*sway,-3*sway);
            cable.Turn(bend);
            a["Back.Tail.B"].Rotate(4+3*Cos(clock*5.23f-.74f),8*Sin(clock*6-.52f),-4-4*sway);
            a["Back.Tail.B.C"].Rotate(-6+6*Sin(clock*5.23f-1.42f),11*Sin(clock*6-1.11f),5*Cos(clock*7));
            if(!missed && arc<.28f)
            {
                // Shorten the droop along the outer wire, without moving the feet or sliding the root.
                float dip=e.p.y+.003f-a.soles.Lowest(cable.bone);
                if(dip>0)cable.Turn(Quaternion.Euler(0,0,-Min(28,dip*310))*bend);
            }
            for(int i=0;i<4;i++)
            {
                var leg=a[legs[i]];
                var foot=a[ratSoles[i]];
                float phase=Repeat(distance+(i==0 || i==3?0:.5f),1);
                float support=.45f;
                float high=Clamp01((phase-support)/(1-support));
                float lift=Sin(high*PI)*settings.mouseStep_m*run;
                float length=settings.mouseStride_m*support;
                float fore=(phase<support?.5f-phase/support:V.Smooth(high)-.5f)*length*run;
                if(back>.02f || arc>.026f)
                {
                    float stretch=1+.64f*arc+.27f*back*Sin(clock*23+i*2);
                    leg.Rotate((i<2?-43:56)*arc+back*44*Sin(clock*21+i*1.73f));
                    leg.Scale(1,stretch,1);
                    var raised=foot.at-leg.at;
                    raised.y*=stretch;
                    foot.bone.position=leg.Offset(raised);
                    foot.Turn(Quaternion.Inverse(a.root.rotation)*leg.Rotation*
                        Quaternion.Euler((i<2?29:-31)*arc-22*back*Sin(clock*18+i),0,0));
                    continue;
                }
                var goal=foot.at+Vector3.forward*fore;
                goal.y=settings.mouseAnkle_m+lift;
                var diff=goal-a.root.InverseTransformPoint(leg.bone.position);
                var bind=foot.at-leg.at;
                float h=Sqrt(Max(0,diff.sqrMagnitude-bind.x*bind.x-bind.z*bind.z));
                float height=Clamp(h/Abs(bind.y),.46f,2.32f);
                bind.y*=height;
                leg.Scale(1,height,1);
                leg.Direct(a.root.rotation,bind,diff);
                // The boot is an independent rigid section. Inverse scaling a rotated
                // child of the telescopic spring would shear the pad during sprints.
                foot.Set(goal);
                foot.Rotate(10*Sin(2*PI*high)*run);
            }
            // Only the failed attack tumbles. The actual bite and the leap trajectory
            // remain on the host's fixed-step action, including the short recovery.
            if(!missed && (prep>0 || settle>0 || air))
            {
                float sink=e.p.y-a.soles.Lowest();
                if(sink>0)a.root.position+=Vector3.up*sink;
            }
            if(missed)
            {
                float floor=e.p.y+.038f*turning;
                a.root.position+=Vector3.up*(floor-a.soles.Lowest());
            }
        }
    }
}
