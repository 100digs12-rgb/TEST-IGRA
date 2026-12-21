using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        const float stickRadius=.064f,tiltDrum=.314f;
        internal static Vector3 StickTip(float side)=>new Vector3(-.116f*side,-.038f,.336f);
        internal static readonly Vector3 DrumNormal=new Vector3(0,Cos(tiltDrum),Sin(tiltDrum));
        static readonly string[] mallets={"Kettle.Arm0.Elbow.Stick","Kettle.Arm1.Elbow.Stick"};

        void March(Puppet a,Enemy e)
        {
            float t=e.Phase,clock=a.clock;
            bool chase=e.mind==Mind.Chase && e.target!=0,roll=e.mind==Mind.Alarm;
            bool prime=e.mind==Mind.Prime,landing=e.mind==Mind.Recover;
            float swing=prime?Ease(.8f,1,t):landing?1-Ease(.12f,.9f,t):0;
            float raised=prime?Ease(.016f,.65f,t):0;
            float up=raised*(1-swing);
            float beat=roll || chase?1:e.mind==Mind.Listen?.33f:0;
            float tick=beat>0?Sin(e.age*PI*(roll?Enemy.AlarmBeats:Enemy.ChaseBeats)):Sin(clock*5.25f);
            float run=e.pace;
            float distance=e.stride/rules.toys.marchStride_m;
            float stride=Sin(distance*2*PI);
            float bob=Abs(stride)*run;
            var body=a["Kettle"];
            var kettle=Quaternion.Euler(-14*up+32*swing+beat*tick*2.7f,run*stride*5,-3*run*stride);
            var push=new Vector3(0,bob*.031f-.083f*swing+.023f*up,.204f*swing-.041f*up);
            body.Turn(kettle);body.Move(push);
            var hull=body.at+push;
            float nod=tick*4.2f*beat+2*Sin(clock*5.4f);
            float shake=chase?24*Sin(27*e.age)*Max(0,1-e.age*2.7f):Sin(clock*4.79f)*5;
            a["Kettle.Head"].Rotate(8*up-14*swing+nod,shake,4*tick*beat);
            a["Kettle.Head.Jaw"].Rotate(7+up*30+(tick+1)*9*beat+swing*13);
            a["Kettle.Head.Plume"].Rotate(8*Sin(clock*6-.52f)+12*up-16*swing-7*beat*Sin(PI*e.age*(roll?Enemy.AlarmBeats:Enemy.ChaseBeats)-1.2f),0,3*shake*.21f+5*stride*run);
            float drum=beat*(1-swing)*(1-up);
            for(int i=0;i<2;i++)
            {
                float side=i==0?1:-1;
                // Half a revolution in contact with the floor, followed by a high toy-soldier step.
                float phase=Repeat(distance+i*.5f,1);
                float carry=Max(0,(phase-.5f)*2);
                float heel=Sin(PI*carry)*run;
                float fore=(phase<.5f?.5f-phase*2:V.Smooth(carry)-.5f)*rules.toys.marchStride_m*.5f*run;
                float high=rules.toys.marchStep_m*heel;
                var boot=a[i==0?"Boot0":"Boot1"];
                var rod=a[i==0?"Rod0":"Rod1"];
                var ankle=Quaternion.Euler(heel*26*Cos(PI*carry),0,0);
                var hinge=new Vector3(0,-.209f,0);
                var sole=boot.at+new Vector3(0,high,fore)+hinge-ankle*hinge;
                boot.Set(sole);boot.Turn(ankle);
                rod.Segment(hull+kettle*(rod.at-body.at),sole+ankle*(Vector3.down*.12f),Vector3.down*.198f);
                Beat(a,i,side,kettle,hull,drum,tick,raised,swing,run*stride);
            }
        }

        static void Beat(Puppet a,int i,float side,Quaternion kettle,Vector3 hull,float drum,float tick,float up,float swing,float step)
        {
            var upper=a[i==0?"Kettle.Arm0":"Kettle.Arm1"];
            var lower=a[i==0?"Kettle.Arm0.Elbow":"Kettle.Arm1.Elbow"];
            var stick=a[mallets[i]];
            Vector3 start=hull+kettle*new Vector3(.298f*side,.091f,-.002f);
            var rest=StickTip(side);
            var held=start+kettle*new Vector3(.134f*side,-.292f,.084f+step*side*.051f);
            var aim=kettle*rest.normalized;
            // Tilted drumhead origin 203mm, mallet radius 64mm. Keep the centre on the
            // plane offset by one radius at the audible instant, then recoil outwards.
            float rebound=SmoothStep(0,1,(1+tick*side)*.5f);
            var hit=new Vector3(.096f*side,.203f,.158f);
            hit.y+=(stickRadius-hit.z*DrumNormal.z)/DrumNormal.y;
            var low=new Vector3(-.328f*side,-.13f,-.048f).normalized;
            var wrist=hit-low*rest.magnitude;
            wrist+=new Vector3(.022f*side,.014f,.006f)*rebound;
            var direction=Vector3.Slerp(low,new Vector3(-.61f*side,.68f,.41f).normalized,rebound);
            held=Vector3.Lerp(held,hull+kettle*wrist,drum);
            aim=Vector3.Slerp(aim,kettle*direction,drum);
            held=Vector3.Lerp(held,start+new Vector3(.136f*side,.239f,.188f),up);
            aim=Vector3.Slerp(aim,new Vector3(-.23f*side,.889f,.419f).normalized,up);
            var slam=start+new Vector3(.036f*side,-.257f,.23f);
            float y=Clamp((stickRadius-slam.y)/rest.magnitude,-.985f,.985f);
            held=Vector3.Lerp(held,slam,swing);
            aim=Vector3.Slerp(aim,new Vector3(0,y,Sqrt(1-y*y)),swing);
            // Rigid upper arm and forearm, independent wrist. Elbow points away from the shell.
            var line=(held-start).normalized;
            var u=lower.at-upper.at;
            var l=stick.at-lower.at;
            float len=Clamp(Vector3.Distance(held,start),.043f,u.magnitude+l.magnitude-.0001f);
            float mid=(len*len+u.sqrMagnitude-l.sqrMagnitude)/(2*len);
            var pole=Vector3.ProjectOnPlane(new Vector3(side,-.45f,-.43f),line).normalized;
            var bend=start+line*mid+pole*Sqrt(Max(0,u.sqrMagnitude-mid*mid));
            upper.Direct(a.root.rotation,u,bend-start);
            lower.Direct(a.root.rotation,l,start+line*len-bend);
            stick.Direct(a.root.rotation,rest,aim);
        }
    }
}
