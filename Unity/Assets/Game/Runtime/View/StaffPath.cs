using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Actor coordinates in metres, relative to the eyes. Smoothly pronate the
    // right wrist as the heel swings past the elbow. Both ends are one rigid rod.
    static class StaffPath
    {
        public const float Center=.264f;
        const float Reach=.453f;
        const float Heel=1.006f;
        static readonly Quaternion Fist=Quaternion.Euler(-1,-6,1);
        static readonly Vector3 Offset=new(.063f,0,-.045f);
        static readonly Vector3 Wrist=Offset-Fist*Vector3.forward*.061f;

        public static float Lead(Vector3 axis,float aim)=>
            SmoothStep(0,1,Max(aim,InverseLerp(.21f,.873f,axis.z)));

        public static void Set(HoldPose pose,Vector3 grip,Quaternion rot,float roll)
        {
            pose.rot=rot;
            pose.pos=grip-rot*Vector3.up*(Center*pose.scale);
            var held=rot*Quaternion.AngleAxis(roll,Vector3.up);
            pose.right=new Palm(grip+held*(Offset*pose.scale),held*Fist,1,.97f){shaft=true};
        }

        // The bind-pose fingers are straight. Reset them after sampling a
        // worn glove's locomotion clip. Re-applying curl to the baked fist
        // would drive the distal joints into the shaft on a bent arm.
        public static void Wrap(Transform joint,Quaternion rest,Quaternion facing,int digit,int segment,int side)
        {
            joint.localRotation=rest;
            float bend=digit switch {
                0=>segment==0?10:segment==1?23:27,
                1=>segment==0?9:segment==1?27:27,
                2=>segment==0?11:segment==1?21:27,
                3=>segment==0?13:segment==1?12:19,
                _=>segment==0?47:-9
            };
            var flex=Quaternion.AngleAxis(-side*bend,facing*Vector3.up);
            if(digit==4 && segment==0)
            {
                // Place the pad across the near side and below the index.
                flex*=Quaternion.AngleAxis(20,facing*Vector3.right);
            }
            joint.rotation=flex*joint.rotation;
        }

        // Add the smallest sideways deflection which takes the long lower
        // lever around a padded shoulder, the hood, or the bent knee.
        static void Outside(ref float shift,Vector3 grip,Vector3 axis,Vector3 joint,float radius)
        {
            Vector3 offset=joint-grip;
            float t=Clamp(-Vector3.Dot(offset,axis),.125f,Heel);
            Vector3 gap=offset+t*axis;
            float room=radius*radius-gap.z*gap.z-gap.y*gap.y;
            if(room<=0)return;
            float clear=gap.x+Sqrt(room);
            if(clear>0)shift=Max(shift,clear/Max(.174f,t));
        }
        static Quaternion LimitVertical(Quaternion q,float low,float high)
        {
            var axis=q*Vector3.up;
            float y=Clamp(axis.y,low,high);
            if(Abs(y-axis.y)<.00001f)return q;
            // Keep the side of the sweep even across the vertical. Restrain
            // the azimuth near a straight lift to avoid a sudden half-turn.
            Vector3 planar=new Vector3(axis.x,0,axis.z);
            if(planar.sqrMagnitude<.015f)planar.z+=.145f;
            Vector3 goal=planar.normalized*Sqrt(Max(0,1-y*y))+y*Vector3.up;
            return Quaternion.FromToRotation(axis,goal)*q;
        }

        public static void Fit(Rig rig,HoldPose pose,Vector3 shoulder,float floor,float aim)
        {
            var frame=rig.frame;
            var hood=frame.InverseTransformPoint(rig.head.position)+Vector3.up*.123f;
            var ribs=frame.InverseTransformPoint(rig.chest.position);
            var knee=frame.InverseTransformPoint(rig.legs[3].position);
            var hip=frame.InverseTransformPoint(rig.legs[1].position);
            Quaternion rot=pose.rot;
            Vector3 desired=pose.pos+rot*Vector3.up*Center;
            var grip=desired;
            float lead=Lead(rot*Vector3.up,aim);
            float roll=10+lead*84;
            for(int pass=0;pass<4;pass++)
            {
                var joint=desired+rot*Quaternion.AngleAxis(roll,Vector3.up)*Wrist;
                var reach=joint-shoulder;
                grip=desired+Vector3.ClampMagnitude(reach,Reach)-reach;
                if(pass==3)break;
                var axis=rot*Vector3.up;
                float down=grip.y-floor;
                float top=Clamp((down-.097f)/Heel,.21f,1);
                float bottom=-Clamp((down-.161f)/1.083f,.097f,1);
                rot=LimitVertical(rot,bottom,top);
                axis=rot*Vector3.up;
                float sweep=0;
                Outside(ref sweep,grip,axis,shoulder,.162f);
                Outside(ref sweep,grip,axis,ribs,.233f);
                Outside(ref sweep,grip,axis,hood,.353f);
                Outside(ref sweep,grip,axis,hip,.194f);
                Outside(ref sweep,grip,axis,knee,.171f);
                if(sweep>.001f)
                {
                    float right=Max(-.839f,axis.x-Min(sweep*.94f,.49f));
                    var direction=new Vector3(0,axis.y,axis.z).normalized*Sqrt(Max(0,1-right*right));
                    direction.x=right;
                    rot=Quaternion.FromToRotation(axis,direction)*rot;
                }
            }
            Set(pose,grip,rot,roll);
        }
    }
}
