using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Abyss.Core;
using Object=UnityEngine.Object;

namespace Abyss
{
    // Transparent thumbnails use the same material instances and models as the game.
    public sealed partial class WorldView
    {
        const int DisplayLayer=29;
        readonly Dictionary<int,RenderTexture> postcards=new Dictionary<int,RenderTexture>();
        Camera portrait;
        GameObject mannequin;
        RenderTexture spinner;
        int previousId=-1000;
        double portraitFrame;
        Transform showroom;
        void MakePortrait()
        {
            if(portrait)return;
            var set=new GameObject("Витрина");
            showroom=set.transform;
            showroom.SetParent(app.transform,false);
            showroom.position=new Vector3(400,-50,-400);
            var view=new GameObject("Предметная съёмка",typeof(Camera));
            view.transform.SetParent(showroom,false);
            portrait=view.GetComponent<Camera>();
            portrait.enabled=false;portrait.orthographic=true;
            portrait.nearClipPlane=.1f;portrait.farClipPlane=7;
            portrait.clearFlags=CameraClearFlags.SolidColor;
            portrait.backgroundColor=Color.clear;
            portrait.allowHDR=false;
            portrait.allowMSAA=false;
            portrait.cullingMask=1<<DisplayLayer;
            var data=portrait.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=false;
            data.renderShadows=false;
            Lamp(showroom,new Vector3(-1,1.9f,-1.7f),"ffdfa1",7.86f,6).cullingMask=1<<DisplayLayer;
            Lamp(showroom,new Vector3(1,.87f,.73f),"65cfff",3.3f,4).cullingMask=1<<DisplayLayer;
        }
        RenderTexture TargetTexture(int size)
        {
            var rt=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32){name="Портрет"};
            rt.Create();
            return rt;
        }
        GameObject Asset(Item item,int skin,int team)
        {
            GameObject model;
            if(item!=null)model=Item(item,showroom).root;
            else if(skin<0)model=art.Place("Seal",showroom,Vector3.zero,180);
            else
            {
                model=art.Place("Seeker",showroom,Vector3.zero,180);
                art.Pose(model,"Seeker_Idle",.25f);
                Dress(model,team,skin);
                DressPortrait(model,skin,team);
            }
            foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=DisplayLayer;
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))
            {r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
            return model;
        }
        partial void DressPortrait(GameObject model,int skin,int team);
        public static int CardKey(Item it) => it.Staff?(it.Cursed?0:(1+(int)it.weapon.school*4+it.weapon.rarity)):100+(int)it.kind*128+it.variant;
        public Texture Thumbnail(Item it=null,int skin=-1,int team=0)
        {
            if(it==null && skin<0 && !art.Contains("Seal"))return null;
            int id=it!=null?CardKey(it):skin<0?-1:-(skin*10+team+2);
            if(postcards.TryGetValue(id,out var postcard))return postcard;
            MakePortrait();
            var model=Asset(it,skin,team);
            var rt=TargetTexture(184);
            Draw(model,rt,it,skin,0,true);
            model.SetActive(false);Object.Destroy(model);
            postcards[id]=rt;
            return rt;
        }
        public RenderTexture Exhibit(Item it,int skin,int team,float turn)
        {
            int id=it!=null?CardKey(it):-(skin*10+team+2);
            MakePortrait();
            if(!spinner)spinner=TargetTexture(420);
            if(previousId!=id || !mannequin)
            {
                if(mannequin){mannequin.SetActive(false);Object.Destroy(mannequin);}
                mannequin=Asset(it,skin,team);
                previousId=id;portraitFrame=0;
            }
            if(app.Now<portraitFrame)return spinner;
            portraitFrame=app.Now+1.0/32;
            mannequin.SetActive(true);
            if(it==null)art.Pose(mannequin,"Seeker_Idle",(float)app.Now,true);
            Draw(mannequin,spinner,it,skin,turn,false);
            mannequin.SetActive(false);
            return spinner;
        }
        void Draw(GameObject obj,RenderTexture rt,Item it,int skin,float turn,bool still)
        {
            bool weapon=it?.Staff==true;
            bool person=it==null && skin>=0;
            obj.transform.localRotation=Quaternion.Euler(0,turn+(it!=null?0:180)+(person?-17:0),0);
            var cam=portrait.transform;
            Bounds bounds=default;bool initial=true;
            foreach(var renderer in obj.GetComponentsInChildren<Renderer>())
            {
                if(!renderer.enabled || renderer.forceRenderingOff)continue;
                if(weapon && renderer.sharedMaterial==embers)continue;
                if(initial){bounds=renderer.bounds;initial=false;}
                else bounds.Encapsulate(renderer.bounds);
            }
            var center=person?showroom.position+Vector3.up*(skin!=0?1.004f:.929f):bounds.center;
            var r=bounds.extents;
            float radius=person?(skin!=0?1.124f:1.04f):
                weapon?(still?.857f:1.04f)*r.y:1.13f*Mathf.Max(r.x,r.y,r.z);
            portrait.orthographicSize=Mathf.Max(.08f,radius);
            cam.rotation=Quaternion.Euler(person?4:weapon?0:it==null?7:15,0,weapon?(still?43:28):0);
            cam.position=center-cam.forward*3;
            portrait.targetTexture=rt;portrait.aspect=1;
            portrait.Render();
            portrait.targetTexture=null;
        }
        void ClearPortrait()
        {
            foreach(var t in postcards.Values)if(t){t.Release();Object.Destroy(t);}
            if(spinner){spinner.Release();Object.Destroy(spinner);}
            postcards.Clear();
        }
    }
}
