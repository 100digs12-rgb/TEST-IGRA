using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        const int GlassLayer=26,BodyLayer=27;
        const float HalfWidth=.726f,HalfHeight=1.189f;
        readonly Plane[] glassPlanes=new Plane[6];
        readonly List<Renderer> wearing=new();
        Camera reflection;
        Mesh pane;
        Material silver;
        RenderTexture reflected;
        Bounds glass;
        internal bool Reflecting {get;private set;}
        internal int GlassFrame {get;private set;}=-1;

        // A RenderTexture-only camera may be skipped when the window is hidden.
        // Draw after the character's skin is current, before URP draws the cabin.
        // Only alter our own entry, preserving any other player-loop extensions.
        sealed class GlassPass {}
        bool GlassSchedule(bool attach)
        {
            var loop=PlayerLoop.GetCurrentPlayerLoop();
            for(int i=0;i<loop.subSystemList.Length;i++)
            {
                ref var phase=ref loop.subSystemList[i];
                if(phase.type!=typeof(PostLateUpdate))continue;
                var steps=new List<PlayerLoopSystem>(phase.subSystemList);
                steps.RemoveAll(s=>s.type==typeof(GlassPass) && (attach || s.updateDelegate==DrawGlass));
                if(attach)
                {
                    int before=steps.FindIndex(s=>s.type==typeof(PostLateUpdate.FinishFrameRendering));
                    if(before<0)return false;
                    steps.Insert(before,new PlayerLoopSystem{type=typeof(GlassPass),updateDelegate=DrawGlass});
                }
                phase.subSystemList=steps.ToArray();
                PlayerLoop.SetPlayerLoop(loop);
                return true;
            }
            return false;
        }
        bool glassScheduled;
        void DrawGlass()
        {
            if(!Reflecting || !reflection || !reflected || !cabin.activeInHierarchy || GlassFrame==Time.frameCount)return;
            reflection.Render();
            GlassFrame=Time.frameCount;
        }

        void MakeMirror()
        {
            var centre=layout.At("Lift",0,layout.lift[2]-.314f,1.42f).U();
            glass=new Bounds(centre,new Vector3(2*HalfWidth,2*HalfHeight,.02f));
            var frame=new GameObject("Латунное трюмо").transform;
            frame.SetParent(environment.transform,false);
            frame.position=centre;
            // The stepped brass surround, carved corners and plinth belong to Lift.fbx.
            var sheet=new GameObject("Амальгама",typeof(MeshFilter),typeof(MeshRenderer));
            sheet.layer=GlassLayer;
            sheet.transform.SetParent(frame,false);
            pane=new Mesh{name="Зеркало"};
            var h=Vector3.up*HalfHeight;
            var w=Vector3.right*HalfWidth;
            pane.vertices=new[]{-w-h,-w+h,w+h,w-h};
            pane.uv=new[]{Vector2.right,Vector2.one,Vector2.up,Vector2.zero};
            pane.triangles=new[]{0,1,2,0,2,3};
            sheet.GetComponent<MeshFilter>().sharedMesh=pane;
            var surface=sheet.GetComponent<MeshRenderer>();
            silver=new Material(Resources.Load<Shader>("Look/Silver"));
            surface.sharedMaterial=silver;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            reflection=new GameObject("Отражение").AddComponent<Camera>();
            reflection.enabled=false;
            reflection.transform.SetParent(frame,false);
            reflection.transform.rotation=Quaternion.Euler(0,180,0);
            reflection.depth=eye.depth-2;
            reflection.clearFlags=CameraClearFlags.SolidColor;
            reflection.backgroundColor=ConvertSpace.Hex("241619");
            reflection.useOcclusionCulling=false;
            reflection.allowMSAA=false;
            reflection.cullingMask=(1<<0)|(1<<BodyLayer);
            reflection.GetUniversalAdditionalCameraData().renderShadows=false;
            eye.cullingMask&=~(1<<BodyLayer);
            glassScheduled=GlassSchedule(true);
        }

        void MirrorFrame()
        {
            var c=glass.center;
            var delta=eye.transform.position-c;
            float d=-delta.z;
            bool inView=d>=.07f && delta.sqrMagnitude<40.96f && cabin.activeInHierarchy;
            if(inView)GeometryUtility.CalculateFrustumPlanes(eye,glassPlanes);
            if(!inView || !GeometryUtility.TestPlanesAABB(glassPlanes,glass))
            {
                if(Reflecting){reflection.enabled=false;silver.SetFloat("_Clarity",0);}
                Reflecting=false;
                return;
            }
            int width=app.Config.lighting>=2?448:app.Config.lighting==1?320:192;
            if(!reflected || reflected.width!=width)
            {
                DropGlass();
                reflected=new RenderTexture(width,Mathf.RoundToInt(width*HalfHeight/HalfWidth),24,
                    RenderTextureFormat.Default){name="Кабина",wrapMode=TextureWrapMode.Clamp};
                reflected.Create();
                reflection.targetTexture=reflected;
                silver.SetTexture("_Cabin",reflected);
            }
            // Looking back along -Z reverses X. Use the glass edges as the off-axis near plane.
            reflection.transform.position=c+new Vector3(delta.x,delta.y,d);
            reflection.nearClipPlane=d;
            reflection.farClipPlane=d+18;
            reflection.projectionMatrix=Matrix4x4.Frustum(delta.x-HalfWidth,delta.x+HalfWidth,
                -delta.y-HalfHeight,-delta.y+HalfHeight,d,d+18);
            float visible=Mathf.Clamp01((6.4f-delta.magnitude)*1.13f);
            silver.SetFloat("_Clarity",visible*visible*(3-2*visible));
            Reflecting=true;
        }

        void BodyVisibility(GameObject model,bool mirrorOnly)
        {
            if(!mirrorOnly && model.layer!=BodyLayer)return;
            int layer=mirrorOnly?BodyLayer:0;
            model.layer=layer;
            // Clothing, carried objects and attachments can change while looking into the mirror.
            model.GetComponentsInChildren(true,wearing);
            foreach(var r in wearing)r.gameObject.layer=layer;
            wearing.Clear();
        }
        void DropGlass()
        {
            if(!reflected)return;
            reflection.targetTexture=null;
            silver.SetTexture("_Cabin",null);
            reflected.Release();
            Object.Destroy(reflected);reflected=null;
        }
        void ReleaseGlass()
        {
            if(glassScheduled)GlassSchedule(false);
            Reflecting=false;
            reflection.enabled=false;
            DropGlass();
            Object.Destroy(pane);Object.Destroy(silver);
        }
    }
}
