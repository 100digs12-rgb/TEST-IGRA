using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // One bind pose for a small wisp in the kettle, in a serving or in flight.
    // Bones in the imported FBX inherit a different basis from the prefab root.
    sealed class Wisp
    {
        public readonly Transform root;
        readonly Joint tail,tip,cap,mouth;
        readonly Joint[] wing=new Joint[2],palm=new Joint[2],eye=new Joint[2];
        public readonly Quaternion Facing;
        readonly Vector3 forward;
        public float ForwardSign=>forward.z;
        public Vector3 Tail=>tip.bone.position;
        public Vector3 Palm(int i)=>palm[i].bone.position;
        readonly struct Joint
        {
            public readonly Transform bone;
            readonly Quaternion bind,basis;
            readonly Vector3 scale,vertical;
            public Joint(GameObject obj,string name)
            {
                bone=obj.Part("J."+name);
                bind=bone.localRotation;
                basis=Quaternion.Inverse(bone.parent.rotation)*obj.transform.rotation;
                scale=bone.localScale;
                var up=bone.InverseTransformDirection(obj.transform.up);
                vertical=new Vector3(Abs(up.x),Abs(up.y),Abs(up.z));
            }
            public void Rotate(float x,float y,float z)
            {
                bone.localRotation=basis*Quaternion.Euler(x,y,z)*Quaternion.Inverse(basis)*bind;
            }
            public void Squeeze(float factor)
            {
                bone.localScale=scale+Vector3.Scale(scale,vertical)*(factor-1);
            }
        }
        public Wisp(GameObject obj,bool medic=false)
        {
            root=obj.transform;
            tail=new Joint(obj,"Tail");tip=new Joint(obj,"Tail.Tip");
            if(medic)cap=new Joint(obj,"Cap");
            mouth=new Joint(obj,"Smile");
            for(int i=0;i<2;i++)
            {
                string s=i==0?"L":"R";
                wing[i]=new Joint(obj,"Wing"+s);
                palm[i]=new Joint(obj,"Wing"+s+".Palm");
                eye[i]=new Joint(obj,"Eye"+s);
            }
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var center=root.InverseTransformPoint((eye[0].bone.position+eye[1].bone.position)*.5f);
            forward=Sign(center.z)*Vector3.forward;
            Facing=Quaternion.LookRotation(forward);
        }
        public void Pose(float phase,float reach,float bank)
        {
            float wave=Sin(phase);
            tail.Rotate(-forward.z*(13+10*reach+7*wave),bank*.48f,11*Cos(phase*.72f));
            tip.Rotate(-forward.z*11*Sin(phase-.85f),bank*.72f,19*Cos(phase*.72f-.94f));
            if(cap.bone)cap.Rotate(4*Cos(phase*.73f),3*wave,bank*.19f);
            float blink=Clamp01(1-Abs(Repeat(phase,25.9f)-8.63f)*2);
            mouth.Squeeze(.79f+.21f*wave+.23f*reach);
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                float flap=Sin(phase*1.9f+.45f*s);
                wing[i].Rotate(0,-s*forward.z*(12+53*reach),s*(12*flap+7*(1-reach)));
                palm[i].Rotate(14*wave,s*forward.z*(8-14*reach),s*(13+14*flap));
                eye[i].Squeeze(1-.91f*blink);
            }
        }
        public void Steam(float time,Vector3 start,float size,float facing)
        {
            float t=Repeat(time,4.76f);
            float amount=HoldPose.Arch(t,.04f,.46f,2.4f,3.43f)*size;
            if(root.gameObject.activeSelf!=(amount>.001f))root.gameObject.SetActive(amount>.001f);
            if(amount<=.001f)return;
            root.localPosition=start+new Vector3(.048f*Sin(t*2.7f),.048f+t*.078f,.02f*Cos(t*2.1f))*size;
            root.localScale=Vector3.one*amount;
            root.localRotation=Quaternion.Euler(-6,facing+17*Sin(t*3),-13+9*Sin(t*4.2f))*Facing;
            Pose(t*6,0,9*Cos(t*5));
        }
    }
}
