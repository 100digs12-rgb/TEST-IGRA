using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Bounded screen-space reflections. No additional lamps, render targets,
    // shadow maps or per-instance material changes. Depth comes from the world.
    sealed partial class LightingPass
    {
        static readonly int Sites=Shader.PropertyToID("_SpillSites");
        static readonly int Colours=Shader.PropertyToID("_SpillColors");
        static readonly int Amount=Shader.PropertyToID("_Spills");
        readonly Vector4[] anchors=new Vector4[3],tones=new Vector4[3];
        readonly float[] priority=new float[3];
        bool carriesMagic,hasDepth;
        int washes,limit;
        Vector3 viewer,direction;
        void SetDepth(bool required)
        {
            if(required==hasDepth && data.requiresDepthTexture==required)return;
            hasDepth=required;
            data.requiresDepthTexture=required;
            ConfigureInput(required?ScriptableRenderPassInput.Depth:ScriptableRenderPassInput.None);
        }
        public void BeginMagic(int quality)
        {
            viewer=camera.transform.position;direction=camera.transform.forward;
            washes=0;limit=Clamp(quality+1,1,anchors.Length);
        }
        public void Wash(Vector3 where,Color tint,float energy,float radius,float gain)
        {
            if(gain<.012f || energy<=0 || radius<=.002f)return;
            var delta=where-viewer;
            if(delta.sqrMagnitude>567 || Vector3.Dot(delta,direction)<-radius)return;
            float score=gain*energy*radius/(3+delta.sqrMagnitude);
            int k=washes;
            if(k==limit)
            {
                k=0;
                for(int j=1;j<limit;j++)if(priority[j]<priority[k])k=j;
                if(priority[k]>=score)return;
            }
            else ++washes;
            priority[k]=score;
            anchors[k]=new Vector4(where.x,where.y,where.z,1/(radius*radius));
            tones[k]=new Vector4(tint.r,tint.g,tint.b,energy*gain);
        }
        public void EndMagic()
        {
            bool now=washes>0;
            if(carriesMagic!=now)
            {
                carriesMagic=now;
                UpdateDepth();
            }
            material.SetInt(Amount,washes);
            if(!now)return;
            material.SetVectorArray(Sites,anchors);
            material.SetVectorArray(Colours,tones);
        }
    }
}
