using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Analytic two-link IK, solved after the authored pose. The pole faces the
    // preferred knee or elbow bend. Lengths are measured once on the bind rig.
    sealed class ContactLimb
    {
        public readonly Transform start,joint,end;
        readonly float upper,lower;
        public float Length=>upper+lower;
        public ContactLimb(Transform root,Transform mid,Transform tip)
        {
            start=root;joint=mid;end=tip;
            upper=Vector3.Distance(start.position,joint.position);
            lower=Vector3.Distance(joint.position,end.position);
        }
        public void Place(Vector3 goal,Quaternion frame,Vector3 pole,float weight=1,float extra=.036f)
        {
            if(weight<=0)return;
            var a=start.position;
            var delta=Vector3.Lerp(end.position,goal,weight)-a;
            var forward=delta.normalized;
            float limit=Length;
            if(delta.sqrMagnitude<.000001f || limit<.001f)return;
            float length=Clamp(delta.magnitude,Abs(upper-lower)+.001f,limit+extra);
            var side=Vector3.ProjectOnPlane(pole,forward).normalized;
            if(side.sqrMagnitude<.01f)side=Vector3.ProjectOnPlane(joint.position-a,forward).normalized;
            if(side.sqrMagnitude<.01f)return;
            var aim=Quaternion.Slerp(end.rotation,frame,weight);
            float scale=Max(1,(length+.0001f)/limit);
            float u=upper*scale,l=lower*scale;
            float slide=(u*u-l*l+length*length)/(2*length);
            var elbow=a+forward*slide+side*Sqrt(Max(0,u*u-slide*slide));
            var wrist=a+forward*length;
            start.rotation=Quaternion.FromToRotation(joint.position-a,elbow-a)*start.rotation;
            joint.position=elbow;
            joint.rotation=Quaternion.FromToRotation(end.position-elbow,wrist-elbow)*joint.rotation;
            end.SetPositionAndRotation(wrist,aim);
        }
    }
}
