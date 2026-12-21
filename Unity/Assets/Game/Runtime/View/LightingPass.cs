using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Abyss
{
    // Linear HDR before bloom, with an optional second pass for camera effects.
    // The title, UI thumbnails and overlays never inherit the factory fog.
    sealed partial class LightingPass : ScriptableRenderPass, IDisposable
    {
        readonly Material material;
        readonly Camera camera;
        readonly UniversalAdditionalCameraData data;
        bool factory,shafts,filters,motion,contacts;
        Matrix4x4 lastVP;
        Vector3 lastPosition;
        Quaternion lastRotation;
        int lastFrame=-1;
        public void SetFilters(Core.PlayerSettings s,Vector3 towardLight)
        {
            contacts=s.contactShadows;
            material.SetVector("_ContactRay",new Vector4(towardLight.x,towardLight.y,towardLight.z,contacts?1:0));
            material.SetFloat("_HeightFog",s.heightFog?1:0);
            shafts=s.shafts;
            motion=s.motionBlur;
            filters=s.pixelation>0 || s.grain>0 || s.dither || s.posterize || s.aberration ||
                s.lens || s.interference || motion;
            material.SetVector("_Print",new Vector4(s.pixelation,s.grain,s.dither?1:0,s.posterize?1:0));
            material.SetVector("_Optics",new Vector4(s.aberration?1:0,s.lens?1:0,
                s.interference?(s.reduceFlash?.46f:1):0,0));
            if(!shafts)material.SetInt(Tufts,0);
            lastFrame=-1;
            UpdateDepth();
        }
        void UpdateDepth()=>SetDepth(factory || carriesMagic || shafts || motion || contacts);
        void CameraMotion(bool depth)
        {
            var view=camera.transform;
            var vp=GL.GetGPUProjectionMatrix(camera.projectionMatrix,true)*camera.worldToCameraMatrix;
            // Discard cuts, teleports, scene changes and the first frame after enabling.
            bool continuous=depth && lastFrame==Time.frameCount-1 && lastFrame>=0 &&
                (view.position-lastPosition).sqrMagnitude<2.25f && Quaternion.Angle(view.rotation,lastRotation)<32;
            material.SetFloat("_Shutter",continuous?Mathf.Min(.9f,.009f/Mathf.Max(.001f,Time.unscaledDeltaTime)):0);
            material.SetMatrix("_LastVP",lastVP);
            lastFrame=Time.frameCount;lastVP=vp;lastPosition=view.position;lastRotation=view.rotation;
        }
#if ABYSS_QA
        int captured,queued,submitted;
        public string Probe=>$"queued {queued}, passes {submitted}, spots {_beamCount}, rays {_beamPower:F3}, depth {data.requiresDepthTexture}";
        int _beamCount;
        float _beamPower;
#endif
        const int Capacity=3;
        readonly Light[] lamps=new Light[Capacity];
        readonly Vector4[] tips=new Vector4[Capacity],axes=new Vector4[Capacity];
        readonly float[] intensity=new float[Capacity];
        static readonly int Tufts=Shader.PropertyToID("_Tufts"),Start=Shader.PropertyToID("_GlowStart"),End=Shader.PropertyToID("_GlowEnd");
        // Scattering belongs to existing visible shades. A slot fades out before
        // a different lamp can inherit it, including turns at a room boundary.
        public void Shafts(System.Collections.Generic.List<Light> lights,float scatter,int quality,float dt)
        {
            if(!shafts)return;
            int amount=quality<=0?1:quality==1?2:Capacity;
            var at=camera.transform.position;
            var fwd=camera.transform.forward;
            for(int j=0;j<amount;j++)
            {
                Light best=null;float score=1e6f;
                foreach(var l in lights)
                {
                    if(!l || l.type!=LightType.Spot || !l.isActiveAndEnabled || l.intensity<1.6f)continue;
                    var d=l.transform.position+l.transform.forward*1.72f-at;
                    if(d.sqrMagnitude>20*20 || Vector3.Dot(d,fwd)<-2.5f)continue;
                    if(l!=lamps[j] && Array.IndexOf(lamps,l)>=0)continue;
                    float weight=d.sqrMagnitude*(l==lamps[j]?.73f:1)/Mathf.Max(6,l.intensity);
                    if(weight<score){score=weight;best=l;}
                }
                if(best!=lamps[j] && intensity[j]<=.0001f)lamps[j]=best;
                var lamp=lamps[j];
                if(!lamp){intensity[j]=0;tips[j]=axes[j]=Vector4.zero;continue;}
                var position=lamp.transform.position-lamp.transform.forward*.23f;
                float gain=Mathf.Clamp01(1.48f-(position-at).magnitude*.081f);
                intensity[j]=Mathf.MoveTowards(intensity[j],lamp==best?gain:0,dt>0?dt*3.1f:1);
                tips[j]=position;
                tips[j].w=scatter*intensity[j]*Mathf.Clamp(lamp.intensity/21,.36f,1.3f);
                axes[j]=lamp.transform.forward;
                axes[j].w=Mathf.Clamp(position.y+(position.y<0?4.4f:0),.5f,5.1f);
            }
            for(int j=amount;j<Capacity;j++){lamps[j]=null;intensity[j]=0;}
            #if ABYSS_QA
            _beamCount=amount;_beamPower=tips[0].w;
#endif
            material.SetInt(Tufts,amount);
            material.SetVectorArray(Start,tips);
            material.SetVectorArray(End,axes);
        }
        sealed class Draw
        {
            public Material material;
            public TextureHandle source;
            public int pass;
        }
        public LightingPass(Camera camera)
        {
            this.camera=camera;
            data=camera.GetUniversalAdditionalCameraData();
            material=new Material(Resources.Load<Shader>("Look/Atmosphere")){name="Свет вылазки"};
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture=true;
            RenderPipelineManager.beginCameraRendering+=Enqueue;
        }
        public void SetFactory(bool value)
        {
            factory=value;
            lastFrame=-1;
            Array.Clear(lamps,0,Capacity);Array.Clear(intensity,0,Capacity);material.SetInt(Tufts,0);
            UpdateDepth();
        }
#if ABYSS_QA
        internal int Submitted {get;private set;}=-1;
#endif
        void Enqueue(ScriptableRenderContext _,Camera active)
        {
            if(camera!=active)return;
#if ABYSS_QA
            Submitted=Time.frameCount;
            queued++;
#endif
            data.scriptableRenderer.EnqueuePass(this);
        }
        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
        {
            var resources=frame.Get<UniversalResourceData>();
#if ABYSS_QA
            submitted++;
            if(factory && (captured++==0 || captured==185))
                Debug.Log($"ABYSS lighting {Probe}, backbuffer {resources.isActiveTargetBackBuffer}, readable depth {resources.cameraDepthTexture.IsValid()}, color {graph.GetTextureDesc(resources.activeColorTexture).format}");
#endif
            if(resources.isActiveTargetBackBuffer)return;
            bool depth=resources.cameraDepthTexture.IsValid();
            int pass=depth?(factory?1:carriesMagic || shafts || contacts?2:0):0;
            DrawPass(graph,resources,pass,pass!=0,"Abyss • atmosphere");
            if(filters)
            {
                if(motion)CameraMotion(depth);
                else material.SetFloat("_Shutter",0);
                DrawPass(graph,resources,3,depth && motion,"Abyss • camera");
            }
        }
        void DrawPass(RenderGraph graph,UniversalResourceData resources,int pass,bool depth,string label)
        {
            var source=resources.activeColorTexture;
            var descriptor=graph.GetTextureDesc(source);
            descriptor.name=label;descriptor.clearBuffer=false;
            var color=graph.CreateTexture(descriptor);
            using(var builder=graph.AddRasterRenderPass<Draw>(label,out var draw))
            {
                draw.source=source;
                draw.material=material;
                draw.pass=pass;
                builder.UseTexture(source);
                if(depth)builder.UseTexture(resources.cameraDepthTexture);
                builder.SetRenderAttachment(color,0,AccessFlags.WriteAll);
                builder.SetRenderFunc(static (Draw args,RasterGraphContext ctx)=>
                    Blitter.BlitTexture(ctx.cmd,args.source,new Vector4(1,1,0,0),args.material,args.pass));
            }
            resources.cameraColor=color;
        }
        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering-=Enqueue;
            if(material)Object.Destroy(material);
        }
    }
}
