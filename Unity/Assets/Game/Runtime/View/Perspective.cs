using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly Plane[] clipPlanes=new Plane[6];
        Light shadowFocus;
        float lastView;
        Vector3 lastLocation,lastDirection;
        void Visibility()
        {
            Vector3 at=eye.transform.position;
            if(elapsed>0 && lastView>0 && elapsed>=lastView && elapsed-lastView<.134f &&
                (at-lastLocation).sqrMagnitude<.34f && Vector3.Dot(lastDirection,eye.transform.forward)>.987f)return;
            GeometryUtility.CalculateFrustumPlanes(eye,clipPlanes);
            lastLocation=at;lastDirection=eye.transform.forward;lastView=elapsed;
            int focus=floor.Room(at.Sim());
            if(focus<0 && layout.InCabin(at.Sim().WithY(0)))focus=floor.entrance;
            float quality=app.Config.lighting;
            float far=quality==0?40:54;
            Light next=null;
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
                if(!visible)continue;
                if(j==focus && app.Config.shadows>0)next=bay.overhead;
            }
            if(next!=shadowFocus)
            {
                if(shadowFocus)shadowFocus.shadows=LightShadows.None;
                shadowFocus=next;
            }
            if(next)
            {
                next.shadows=app.Config.shadows>1?LightShadows.Soft:LightShadows.Hard;
                next.shadowStrength=.6f;next.shadowBias=.08f;next.shadowNormalBias=.21f;
            }
        }
    }
}
