using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        float radioTime;
        GameObject radioClose;
        void RadioHands(PlayerState p,Rig rig,HoldPose pose,Transform frame,float dt)
        {
            bool near=rig==null;
            var obj=near?radioClose:rig.radio;
            if(!world.Run.radio || !p.Alive)
            {
                if(obj && obj.activeSelf)obj.SetActive(false);
                if(near)radioTime=0;
                return;
            }
            float t=near?radioTime:rig.radioTime;
            bool available=p.pose!=Pose.Dress && p.pose!=Pose.Press && p.pose!=Pose.Hammer && p.pose!=Pose.Pull;
            t=Mathf.MoveTowards(t,p.radio && available?1:0,dt/.248f);
            if(near)radioTime=t;else rig.radioTime=t;
            if(near && t<=0)
            {
                if(obj)obj.SetActive(false);
                return;
            }
            if(!obj)
            {
                obj=art.Place("Radio",frame,Vector3.zero);
                if(near)
                {
                    radioClose=obj;
                    foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
                    {r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
                }
                else rig.radio=obj;
            }
            if(!obj.activeSelf)obj.SetActive(true);
            float lift=V.Smooth(t);
            var grip=near?new Vector3(-.278f,-.175f,.423f):new Vector3(-.126f,-.126f,.347f);
            Vector3 attached;
            if(near)attached=new Vector3(-.397f,-.43f,.181f);
            else attached=frame.InverseTransformPoint(rig.chest.TransformPoint(new Vector3(.144f,-.196f,.262f)));
            var target=Vector3.Lerp(attached,grip,lift)+new Vector3(-.053f,-.013f,.073f)*Mathf.Sin(Mathf.PI*lift);
            var tr=obj.transform;
            tr.localPosition=target;
            tr.localScale=Vector3.one*(near?1.14f:1);
            tr.localRotation=near?Quaternion.Euler(-14,154,-9):
                Quaternion.Slerp(Quaternion.Euler(-13,7,-11),Quaternion.Euler(13,-113,-14),lift);
            if(t<=0)return;
            var hand=new Palm(target+new Vector3(-.059f,-.013f,-.043f),Quaternion.Euler(-2,24,9),.779f,.91f);
            var from=pose.left.visible?pose.left:HoldPose.Rest(-1,0,-.196f);
            pose.left=Palm.Blend(from,hand,V.Smooth(t/.37f));
        }
    }
}
