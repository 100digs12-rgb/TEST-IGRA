using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        GameObject spiral;
        Transform originalFunnel;
        int outsideLayers;
        bool inside;
        const int wellLayer=28;
        Vector3 throat;
        void LivingCloset()
        {
            throat=layout.At("Closet",0,-.478f,1.351f).U();
            originalFunnel=modules["Closet"].Part("Closet.Carcass.Funnel");
            if(!art.Contains("StarWell"))return;
            spiral=art.Place("StarWell",room.transform,throat,180);
            foreach(var t in spiral.GetComponentsInChildren<Transform>(true))t.gameObject.layer=wellLayer;
            for(int i=0;i<4;i++)
            {
                var lamp=Lamp(spiral.transform,new Vector3(.1f,0,-.7f-1.855f*i),i%2==1?"3333ff":"ae1bc6",3.9f,2.25f);
                lamp.cullingMask=1<<wellLayer;
            }
            spiral.SetActive(false);
            outsideLayers=eye.cullingMask;
        }
        void ReturnFromCloset()
        {
            if(!inside)return;
            inside=false;
            eye.cullingMask=outsideLayers;
            if(spiral)spiral.SetActive(false);
            if(originalFunnel)originalFunnel.gameObject.SetActive(true);
        }
        void Tumble(PlayerState player,ref Vector3 pos,ref Quaternion view,ref float fov)
        {
            float t=player.poseTime;
            if(!spiral)return;
            if(!inside)
            {
                inside=true;spiral.SetActive(true);
                if(originalFunnel)originalFunnel.gameObject.SetActive(false);
            }
            float alignment=HoldPose.Arch(t,.04f,.608f,2.541f,3);
            float lean=HoldPose.Arch(t,.382f,1.142f,2.058f,2.67f);
            float entry=HoldPose.Arch(t,.41f,1.012f,2.212f,2.656f);
            float travel=HoldPose.Arch(t,.882f,1.914f,2.002f,2.394f);
            var begin=player.from.U()+Vector3.up*rules.player.body_m[3];
            Vector3 from=Vector3.Lerp(begin,throat,entry);
            var coil=new Vector3(.057f*Sin(t*8),.065f*Cos(t*9),4.782f)*travel;
            pos=from+coil;
            view=Quaternion.Slerp(view,Quaternion.Euler(4*Sin(t*5)*lean,5*Sin(t*4)*lean,
                -14*Sin(t*5)*lean*(.45f+app.Config.shake)),alignment);
            fov=Lerp(fov,Max(fov,92),lean);
            spiral.transform.rotation=Quaternion.Euler(0,180,-121*t);
            spiral.transform.localScale=new Vector3(1,.988f,1);
            // Once the rim surrounds the whole view, the tavern may safely leave the frustum.
            eye.cullingMask=pos.z>throat.z-.256f ? 1<<wellLayer:outsideLayers;
        }
    }
}
