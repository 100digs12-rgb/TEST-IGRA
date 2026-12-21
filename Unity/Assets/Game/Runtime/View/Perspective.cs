using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly Plane[] clipPlanes=new Plane[6];
        static readonly float[] ShadowRange={0,15,23,32};
        static readonly int[] ShadowAtlas={1024,1024,2048,4096};
        static readonly int[] LocalBudget={0,1,2,4};
        readonly Light[] nearestLamps=new Light[4];
        readonly float[] lampScores=new float[4];
        static LightShadows ShadowMode(int tier)=>tier==0?LightShadows.None:
            tier==1?LightShadows.Hard:LightShadows.Soft;

        void SelectLamps(Vector3 at)
        {
            int tier=app.Config.shadows,count=LocalBudget[tier];
            if(count==0)return;
            System.Array.Clear(nearestLamps,0,nearestLamps.Length);
            foreach(var lamp in lights)
            {
                if(!lamp || lamp.type!=LightType.Spot || !lamp.isActiveAndEnabled)continue;
                float d=(lamp.transform.position-at).sqrMagnitude;
                if(d>ShadowRange[tier]*ShadowRange[tier])continue;
                // Prefer a bright, already shadowed lamp when two pools overlap.
                float score=d/(lamp.intensity+5)*(lamp.shadows!=LightShadows.None?.78f:1);
                int k=count;
                while(k>0 && (!nearestLamps[k-1] || score<lampScores[k-1]))k--;
                if(k==count)continue;
                for(int i=count-1;i>k;i--)
                {
                    nearestLamps[i]=nearestLamps[i-1];lampScores[i]=lampScores[i-1];
                }
                nearestLamps[k]=lamp;lampScores[k]=score;
            }
        }
        void FadeShadows(float dt)
        {
            int tier=app.Config.shadows;
            if(tier==0)return;
            foreach(var lamp in lights)
            {
                if(!lamp || lamp.type!=LightType.Spot)continue;
                bool selected=System.Array.IndexOf(nearestLamps,lamp)>=0;
                if(!selected && lamp.shadows==LightShadows.None)continue;
                if(lamp.shadows==LightShadows.None)
                {
                    lamp.shadows=ShadowMode(tier);lamp.shadowStrength=0;
                    lamp.shadowBias=.18f;lamp.shadowNormalBias=.28f;
                    lamp.shadowCustomResolution=tier==3?1024:512;
                }
                lamp.shadowStrength=Mathf.MoveTowards(lamp.shadowStrength,selected?.78f:0,dt*4);
                if(!selected && lamp.shadowStrength==0)lamp.shadows=LightShadows.None;
            }
        }
        float lastView;
        Vector3 lastLocation,lastDirection;
        void Visibility()
        {
            Vector3 at=eye.transform.position;
            if(elapsed>0 && lastView>0 && elapsed>=lastView && elapsed-lastView<.134f &&
                (at-lastLocation).sqrMagnitude<.34f && Vector3.Dot(lastDirection,eye.transform.forward)>.987f)return;
            GeometryUtility.CalculateFrustumPlanes(eye,clipPlanes);
            lastLocation=at;lastDirection=eye.transform.forward;lastView=elapsed;
            float quality=app.Config.lighting;
            float far=quality==0?40:54;
            for(int j=0;j<bays.Length;j++)
            {
                var bay=bays[j];var root=bay.root.gameObject;
                float sqr=(bay.middle-at).sqrMagnitude;
                bool hall=j<floor.cells.Length;
                // Keep neighbouring portals, lighting and any room touching the expanded view volume.
                float breadth=hall?26:15;
                bool visible=sqr<21*21 || sqr<(far+breadth*.5f)*(far+breadth*.5f) &&
                    GeometryUtility.TestPlanesAABB(clipPlanes,new Bounds(bay.middle+Vector3.up*3,new Vector3(breadth,15,breadth)));
                if(visible!=root.activeSelf)root.SetActive(visible);
            }
            SelectLamps(at);
        }
    }
}
