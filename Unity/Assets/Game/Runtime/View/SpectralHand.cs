using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // One mirrored rig per side. Determine the bend axes from the imported
    // metacarpals so a reflected thumb still opposes the other four fingers.
    sealed class SpectralHand
    {
        readonly struct Link
        {
            public readonly Transform bone;
            readonly Vector3 bend,turn;
            readonly Quaternion rest;
            public Link(Transform t,Vector3 flex,Vector3 swivel)
            {
                bone=t;rest=t.localRotation;
                bend=t.InverseTransformDirection(flex);
                turn=t.InverseTransformDirection(swivel);
            }
            public void Rotate(float curl,float splay=0)
            {
                bone.localRotation=rest*Quaternion.AngleAxis(splay,turn)*Quaternion.AngleAxis(curl,bend);
            }
        }
        readonly Link[,] joints=new Link[4,3],trail=new Link[3,2];
        readonly Link thumb,tip;
        readonly Quaternion basis;
        readonly Transform root;
        readonly float sign;
        public float Contact{get;private set;}
        public Vector3 Wrist=>root.position;
        public SpectralHand(GameObject obj)
        {
            root=obj.transform;
            var index=obj.Part("J.Finger0");
            var little=obj.Part("J.Finger3");
            var baseThumb=obj.Part("J.Thumb");
            var thumbTip=obj.Part("J.Thumb.B");
            var outwards=(index.position-little.position).normalized;
            var length=((index.position+little.position)*.5f-root.position).normalized;
            var normal=Vector3.Cross(outwards,length).normalized;
            if(Vector3.Dot(baseThumb.position-root.position,normal)<0)normal=-normal;
            var bend=Vector3.Cross(length,normal).normalized;
            basis=Quaternion.Inverse(Quaternion.LookRotation(length,normal))*root.rotation;
            sign=Sign(Vector3.Dot(outwards,bend));
            for(int i=0;i<4;i++)
            {
                string name="J.Finger"+i;
                for(int j=0;j<3;j++)
                {
                    joints[i,j]=new Link(obj.Part(name),bend,normal);
                    name+=j==0?".B":".C";
                }
            }
            var aim=thumbTip.position-baseThumb.position;
            var oppose=Vector3.Cross(aim,normal-outwards*.3f).normalized;
            thumb=new Link(baseThumb,oppose,normal);
            tip=new Link(thumbTip,oppose,normal);
            for(int i=0;i<3;i++)
            {
                string name="J.Trail"+i;
                trail[i,0]=new Link(obj.Part(name),bend,normal);
                trail[i,1]=new Link(obj.Part(name+".Tip"),bend,normal);
            }
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void Close(Vector3 point,Quaternion frame,float amount,float span,float clock,float tension)
        {
            var offset=new Vector3(0,Lerp(.17f,.134f,amount),Lerp(.235f,.169f,amount));
            root.localScale=Vector3.one*Max(span,.0001f);
            root.SetPositionAndRotation(point-frame*(offset*span),frame*basis);
            for(int i=0;i<4;i++)
            {
                float c=Clamp01(amount*(1.066f-i*.021f));
                float lace=Sin(clock+i*.51f)*(1-c);
                joints[i,0].Rotate(6+52*c+lace*6,sign*(i-1.6f)*Lerp(6,-6.5f,c));
                joints[i,1].Rotate(5+64*c+lace*3);
                joints[i,2].Rotate(4+33*c);
            }
            thumb.Rotate(38*amount,-14*amount*sign);
            tip.Rotate(39*amount);
            for(int i=0;i<3;i++)
            {
                float f=clock+i*.9f;
                trail[i,0].Rotate(9*Sin(f)-9*tension,12*Cos(1.34f*f));
                trail[i,1].Rotate(17*Sin(f-1.1f),17*Cos(1.34f*f-.7f));
            }
            Contact=Vector3.Distance(point,joints[1,2].bone.position)/Max(span,.001f);
        }
    }
}
