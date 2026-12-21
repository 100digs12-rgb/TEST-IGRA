using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly SkinnedMeshRenderer[] cushions=new SkinnedMeshRenderer[5];
        readonly int[] cushionKeys=new int[5];
        readonly float[] recovery=new float[5];
        readonly float[] weightOnSeat=new float[5];
        readonly Transform[] flames=new Transform[13];
        readonly Quaternion[] flameTurn=new Quaternion[13];
        readonly Vector3[] flameSize=new Vector3[13];
        readonly Vector3[] flameBase=new Vector3[13];
        static readonly int hearthID=Shader.PropertyToID("_Fireside");
        static readonly int hearthClockID=Shader.PropertyToID("_Clock");
        Vector3 hearthPosition;

        void Upholster()
        {
            for(int j=0;j<cushions.Length;j++)
            {
                string key=layout.SeatId(j);
                var t=modules[key].Part(key+".Seat"+j+".Geo");
                var pad=cushions[j]=t?t.GetComponent<SkinnedMeshRenderer>():null;
                recovery[j]=weightOnSeat[j]=0;
                cushionKeys[j]=-1;
                if(!pad)continue;
                for(int k=0;k<pad.sharedMesh.blendShapeCount;k++)
                    if(pad.sharedMesh.GetBlendShapeName(k).EndsWith("Weight"))cushionKeys[j]=k;
            }
            hearthPosition=layout.At("Hearth",0,0).U();
            var grate=modules["Hearth"];
            for(int j=0;j<flames.Length;j++)
            {
                string key=j<11?"Fire"+j:j==11?"Wick-1":"Wick1";
                var t=flames[j]=grate.Part("Hearth."+key);
                if(!t)continue;
                flameBase[j]=t.localPosition;
                flameTurn[j]=t.localRotation;
                flameSize[j]=t.localScale;
            }
        }

        // Preserve the artist's movement while damping the last-to-first cut
        // of the old looping clip. Let the forward licks break through between logs.
        void Fuel(float dt)
        {
            float gain=1+.169f*Glow(elapsed*1.72f,-1);
            Shader.SetGlobalVector(hearthID,new Vector4(hearthPosition.x,hearthPosition.y,hearthPosition.z,gain));
            Shader.SetGlobalFloat(hearthClockID,elapsed);
            float a=1-Exp(-Max(0,dt)*22);
            for(int j=0;j<flames.Length;j++)
            {
                var t=flames[j];
                if(!t)continue;
                bool wax=j>=11;
                float crest=Sin(elapsed*(5.17f+j*.14f)+j*2.206f);
                float rise=.913f+.117f*crest+.067f*Sin(elapsed*8.01f-j);
                var stretch=t.localScale;
                stretch.y=Clamp(stretch.y,wax?.78f:j<6?.783f:.69f,wax?1.31f:j==3?1.039f:1.134f)*(wax?rise:rise+.061f);
                stretch.x*=wax?.93f:.887f-.071f*crest;
                var angle=t.localRotation*Quaternion.Euler(0,11*crest,wax?1.5f*crest:3.71f*crest);
                flameTurn[j]=Quaternion.Slerp(flameTurn[j],angle,a);
                flameSize[j]=Vector3.Lerp(flameSize[j],stretch,a);
                t.localRotation=flameTurn[j];
                t.localScale=flameSize[j];
                if(!wax)t.localPosition=flameBase[j]+new Vector3(.027f*crest,.017f*rise,.019f*crest);
            }
        }

        void SettleSeats(float dt)
        {
            for(int j=0;j<cushions.Length;j++)
            {
                var pad=cushions[j];
                if(!pad || cushionKeys[j]<0)continue;
                float pressure=0;
                foreach(var p in world.players)
                {
                    if(!p.connected || !p.Alive || p.seat!=j)continue;
                    float t=p.Phase;
                    pressure=p.pose==Pose.Sit?SmoothStep(0,1,InverseLerp(.391f,.834f,t)):
                        p.pose==Pose.Stand?1-SmoothStep(0,1,InverseLerp(.054f,.592f,t)):1;
                    break;
                }
                float previous=weightOnSeat[j];
                if(Abs(pressure-previous)<.00015f && Abs(recovery[j])<.0005f)continue;
                float next=SmoothDamp(previous,pressure,ref recovery[j],pressure>previous?.052f:.133f,20,dt);
                weightOnSeat[j]=next;
                pad.SetBlendShapeWeight(cushionKeys[j],next*100);
            }
        }
    }
}
