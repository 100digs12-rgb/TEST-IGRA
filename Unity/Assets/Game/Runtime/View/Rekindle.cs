using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Geometry belongs to the sphere. Animate the inset spiral independently.
    sealed class SoulLight
    {
        readonly Transform heart;
        readonly Quaternion rest;
        public readonly Transform root;
        public SoulLight(GameObject soul)
        {
            root=soul.transform;
            heart=soul.Part("soul0.Heart");
            rest=heart.localRotation;
        }
        public void Pulse(float clock,float tide=0)
        {
            float pulse=Sin(clock*5.611f);
            heart.localScale=Vector3.one*(.893f+.068f*pulse+.039f*tide);
            heart.localRotation=rest*Quaternion.Euler(12*Cos(3*clock),15*Sin(2.4f*clock)+20*tide,18*Sin(clock*2.7f));
        }
    }

    sealed class RevivalPanel
    {
        readonly Transform[] pixels=new Transform[3];
        readonly Vector3[] source=new Vector3[3];
        public readonly Transform socket,pin;
        public RevivalPanel(GameObject model)
        {
            socket=model.Part("Arcade.Drawer.Seat");
            pin=model.Part("Arcade.Needle.Contact");
            for(int i=0;i<3;i++)
            {
                pixels[i]=model.Part("Arcade.Pixel"+i);
                source[i]=pixels[i].localPosition;
            }
        }
        public void Step(float clock,bool waiting,bool revive)
        {
            float t=Repeat(clock*(revive?1.56f:waiting?.94f:.61f),1);
            for(int i=0;i<3;i++)
            {
                bool end=i==2;
                float age=Clamp01((t-(end?.56f:0))/(end?.355f:.49f));
                float glow=Sin(age*PI)*(revive?1.44f:waiting&&i==1?1.23f:.761f);
                pixels[i].localPosition=source[i]+new Vector3(i==0?.112f:i==1?-.112f:0,-.013f,-.092f)*age;
                pixels[i].localScale=Vector3.one*Max(.001f,glow);
            }
        }
    }
}
