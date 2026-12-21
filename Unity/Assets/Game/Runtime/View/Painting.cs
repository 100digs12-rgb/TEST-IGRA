using Abyss.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        Material dusk;
        Transform apparition;
        Puppet.Pivot earL,earR;
        float startleTime;
        int hidingPlace;
        bool startled;
        static readonly int backingID=Shader.PropertyToID("_Backing"),shadeID=Shader.PropertyToID("_Fade");

        void WallPrint(Cell c,Bay bay,int s,float x,float height,float size)
        {
            var print=art.Place("MerryRabbit",bay.root,c.Rim(s,x,height,.012f).U(),s*90+180);
            print.transform.localScale=Vector3.one*size;
            var mp=new MaterialPropertyBlock();
            var backing=art.Mat((c.design&1)==0?"Base.Workshop":"Base.WorkshopB");
            mp.SetTexture(backingID,backing.GetTexture("_BaseMap"));
            print.GetComponentInChildren<MeshRenderer>().SetPropertyBlock(mp);
        }

        void SetShade(Bay bay,Cell c,int s)
        {
            if(!dusk)dusk=new Material(Resources.Load<Shader>("Look/Shade")){name="Тень на штукатурке"};
            dusk.SetFloat(shadeID,1);
            var model=art.Place("RabbitShade",bay.root,c.Rim(s,house.shadeOffset_m,.383f,.033f).U(),s*90+180);
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.receiveShadows=false;
                r.sharedMaterial=dusk;
            }
            hidingPlace=c.index;
            apparition=model.transform;
            earL=new Puppet.Pivot(model.Part("RabbitShade.Ear0"),apparition);
            earR=new Puppet.Pivot(model.Part("RabbitShade.Ear1"),apparition);
            startleTime=0;
            startled=false;
        }

        void ShadowTrick(float dt)
        {
            if(!apparition || !apparition.gameObject.activeInHierarchy)return;
            Vector3 p=apparition.position;
            var viewer=PointOfView??me;
            Vector3 aim=eye.transform.position-(p+Vector3.up*1.41f);
            float facing=-Vector3.Dot(aim.normalized,eye.transform.forward);
            bool same=floor.Room(viewer.p)==hidingPlace;
            if(!startled)
            {
                if(!same || aim.sqrMagnitude>house.fright_m*house.fright_m || facing<.65f)return;
                if(!app.Sim.map.Visible(eye.transform.position.Sim(),(p+Vector3.up*1.39f).Sim()))return;
                startled=true;
            }
            startleTime+=dt;
            float age=startleTime;
            float pull=Ease(.015f,.277f,age);
            float twitch=Sin(PI*Ease(.087f,.432f,age));
            float drop=Ease(.303f,house.vanish_s,age);
            float q=1-drop;
            earL.Rotate(0,0,-12*pull-14*twitch);
            earR.Rotate(0,0,-16*twitch+25*drop);
            // Scale along the wall only. Even as the ears fold, the silhouette
            // stays on the plaster, with the feet as a fixed point.
            apparition.localScale=new Vector3(1+.02f*pull-.61f*drop,1+.07f*pull-.94f*drop,1);
            dusk.SetFloat(shadeID,q);
            if(age>house.vanish_s)
            {
                apparition.gameObject.SetActive(false);
                earL=earR=null;
                apparition=null;
            }
        }
        void ClearPaint()
        {
            earL=earR=null;apparition=null;startled=false;hidingPlace=-1;
            if(dusk)Object.Destroy(dusk);
            dusk=null;
        }
    }
}
