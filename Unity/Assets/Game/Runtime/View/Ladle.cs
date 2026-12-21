using UnityEngine;
using static UnityEngine.Mathf;
using static Abyss.HoldPose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        void ServeFrame(CookRig c,float t,Vector3 along,Vector3 front,float radius,Vector3 bowl)
        {
            var k=rules.kitchen;
            float fill=rules.player.events_s.fill;
            float grab=Arch(t,k.reach_s-.323f,k.reach_s,k.leave_s+.026f,k.leave_s+.242f);
            float lift=Arch(t,k.reach_s+.01f,k.scoop_s+.152f,fill+.137f,k.leave_s);
            float pour=Arch(t,fill-.187f,fill-.035f,fill+.133f,fill+.238f);
            float volume=1-HoldPose.Ease(t,fill-.075f,fill+.106f)+HoldPose.Ease(t,k.leave_s,k.leave_s+.1f);
            var tilt=(-along*(.85f+.14f*pour)-front*.097f+Vector3.up*(.038f-.137f*pour)).normalized;
            var edge=Vector3.ProjectOnPlane(Vector3.down,tilt);
            var q=Quaternion.LookRotation(edge,tilt)*c.ladleAxes;
            var spout=bowl-along*(radius*.21f)+Vector3.up*(radius*.912f+.063f+.01f*(1-pour));
            // Interpolate the handle, not the bowl of the ladle. The bent elbow
            // clears the face while the dipper swings up out of the cauldron.
            var rotation=Quaternion.Slerp(c.ladlePose,q,lift);
            var grip=Vector3.Lerp(c.gripRest,spout+q*(c.localHandle-c.localLip),lift);
            grip+=(-along*.219f-front*.042f+Vector3.up*.068f)*Sin(PI*lift);
            c.ladle.SetPositionAndRotation(grip-rotation*c.localHandle,rotation);
            c.portion.localScale=Vector3.one*Max(.004f,volume);
            float flow=Arch(t,fill-.077f,fill-.02f,fill+.091f,fill+.164f);
            if(flow>.016f)
            {
                c.stream.enabled=true;
                var start=c.edge.position;
                var end=bowl+Vector3.up*(radius*Lerp(.21f,.82f,1-volume));
                c.stream.startWidth=.044f*flow;c.stream.endWidth=.027f*flow;
                for(int j=0;j<=6;j++)
                {
                    float f=j/6f;
                    c.stream.SetPosition(j,Vector3.Lerp(start,end,f)+Vector3.up*(f*(1-f)*.138f));
                }
            }

            var cup=bowl+Vector3.up*(radius*.454f)-front*.018f;
            float left=Arch(t,.369f,k.pick_s-.039f,k.throw_s,k.throw_s+.205f);
            float right=Arch(t,.412f,k.pick_s-.027f,k.carry_s+.093f,k.reach_s-.329f)+
                        Arch(t,k.leave_s+.251f,k.throw_s-.184f,k.throw_s,k.throw_s+.185f);
            float outward=.173f*Sin(PI*left);
            if(t>k.throw_s)
            {
                cup-=front*(.135f*(t-k.throw_s));
                cup.y=Max(1.448f,cup.y);
            }
            c.left.Place(cup+along*(radius*.897f+outward),Vector3.up,along,front,left,false);
            if(grab>0)
                c.right.Place(c.handle.position,(c.cap.position-c.handle.position).normalized,along,front,grab,true);
            else
                c.right.Place(cup-along*(radius*.897f+.181f*Sin(PI*right)),Vector3.up,along,front,right,false);
        }

#if ABYSS_QA
        internal (float left,float right,int steps,Vector3 body,Vector3 lip,Vector3 bowl,bool stream) Serving()
        {
            var c=seller;
            return (c.left.Error,c.right.Error,c.feet.Steps,c.cook.position,c.edge.position,
                cooking?.T?cooking.T.position:Vector3.zero,c.stream.enabled);
        }
#endif
    }
}
