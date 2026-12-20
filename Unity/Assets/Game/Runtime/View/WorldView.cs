using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Abyss.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Abyss
{
    public sealed partial class WorldView : IDisposable
    {
        readonly GameApp app;
        ArtBank art=>app.Art;
        Rules rules=>app.Rules;
        Layout layout=>rules.layout;
        GameState world=>app.World;
        PlayerState me=>app.Me;
        public readonly Camera eye;
        readonly Light moon;
        readonly Volume volume;
        readonly Bloom bloom;
        readonly GameObject environment;
        public readonly GameObject cabin;
        public readonly Dictionary<string,GameObject> modules=new Dictionary<string,GameObject>();
        readonly List<Light> lights=new List<Light>();
        readonly List<Light> cabinLights=new List<Light>();
        readonly Dictionary<int,GameObject> bodies=new Dictionary<int,GameObject>();
        readonly UniversalRenderPipelineAsset pipeline;
        readonly ScriptableRendererFeature occlusion;
        readonly bool originalOcclusion;
        GameObject room,hero;
        public bool Loaded {get;private set;}
        public float Progress {get;private set;}
        public bool Title {get;private set;}
        public bool Factory {get;private set;}
        int request;
        bool loading;
        string loadedScene;
        float elapsed;
        public float TimeInScene => elapsed;
        public WorldView(GameApp app)
        {
            this.app=app;
            if(app.WithoutGraphics)return;
            environment=new GameObject("Кабина и камера");
            environment.transform.SetParent(app.transform,false);
            var view=new GameObject("Камера",typeof(Camera),typeof(AudioListener));
            view.transform.SetParent(environment.transform,false);
            eye=view.GetComponent<Camera>();
            eye.tag="MainCamera";eye.nearClipPlane=.014f;eye.farClipPlane=85;
            eye.allowHDR=true;eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=ConvertSpace.Hex("17132e");
            var data=eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=true;
            volume=environment.AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=5;
            volume.profile=ScriptableObject.CreateInstance<VolumeProfile>();
            bloom=volume.profile.Add<Bloom>(true); bloom.intensity.Override(.4f);bloom.threshold.Override(.92f);
            bloom.scatter.Override(.61f);bloom.highQualityFiltering.Override(false);
            var tone=volume.profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var color=volume.profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(.27f);color.saturation.Override(9);
            var vignette=volume.profile.Add<Vignette>(true);
            vignette.intensity.Override(.27f);vignette.smoothness.Override(.54f);
            pipeline=Object.Instantiate(art.pipeline);
            // These materials sample their own textures. No pass needs a separate colour copy.
            // Render features requesting depth will still declare their own depth input to URP.
            pipeline.supportsCameraOpaqueTexture=false;
            pipeline.supportsCameraDepthTexture=false;
            occlusion=art.rendererData.rendererFeatures.Find(f=>f && f.name=="ScreenSpaceAmbientOcclusion");
            originalOcclusion=occlusion && occlusion.isActive;
            QualitySettings.renderPipeline=pipeline;
            var key=new GameObject("Заполняющий свет");
            key.transform.SetParent(environment.transform,false);
            moon=key.AddComponent<Light>();
            moon.type=LightType.Directional;moon.color=ConvertSpace.Hex("e9deff");moon.intensity=.55f;
            moon.transform.rotation=Quaternion.Euler(53,38,0);
            RenderSettings.sun=moon;RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=ConvertSpace.Hex("8f80aa");
            RenderSettings.reflectionIntensity=.25f;
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            cabin=art.Place("Lift",environment.transform,layout.Gate.U(),180);
            modules.Add("Lift",cabin);
            cabinLights.Add(Lamp(environment.transform,layout.Cabin.U()+Vector3.up*2.7f,"ffae65",5.5f,5.5f));
            cabinLights.Add(Lamp(environment.transform,layout.At("Lift",0,-1.34f,3.2f).U(),"ffad49",3.9f,4.6f));
            InitVisuals();
        }
        public void Configure()
        {
            if(app.WithoutGraphics){Application.targetFrameRate=20;return;}
            var s=app.Config;
            QualitySettings.vSyncCount=s.vsync?1:0;
            Application.targetFrameRate=s.fpsLimit;
            QualitySettings.globalTextureMipmapLimit=s.textures;
            pipeline.renderScale=s.scale;
            pipeline.msaaSampleCount=1;
            pipeline.shadowDistance=s.shadows==0?0:s.shadows==1?13:s.shadows==2?21:30;
            if(occlusion)occlusion.SetActive(originalOcclusion && s.lighting>=2);
            moon.shadows=LightShadows.None;
            var data=eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=true;
            data.antialiasing=s.antialias==0?AntialiasingMode.None:s.antialias==1?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            bloom.active=s.bloom;
            ApplyLights();
        }
        void ApplyLights()
        {
            var tier=app.Config.shadows;
            foreach(var l in lights) if(l) l.shadows=LightShadows.None;
            for(int i=0;i<lights.Count;i++)
            {
                var l=lights[i]; if(!l) continue;
                if(l.name=="Fire" && tier>0 || l.name=="Chest" && tier>1) {
                    l.shadows=tier>=2?LightShadows.Soft:LightShadows.Hard;
                    l.shadowStrength=.64f;l.shadowNormalBias=.32f;l.shadowBias=.09f;
                }
            }
        }
        public void Load(bool factory,bool title)
        {
            request++;Title=title;Factory=factory;Loaded=false;Progress=0;
            if(!loading) app.StartCoroutine(Rebuild());
        }
        IEnumerator Rebuild()
        {
            loading=true;
            while(true)
            {
                int version=request;
                if(!app.WithoutGraphics && world?.lift.stage!=Passage.Travel)
                {
                    foreach(var body in bodies.Values) if(body)Object.Destroy(body);
                    bodies.Clear();ClearRig();
                }
                dropped.Clear();lights.Clear();
                if(!app.WithoutGraphics)ClearDynamic();
                if(hero)Object.Destroy(hero);
                modules.Clear();modules.Add("Lift",cabin);
                if(room)room.SetActive(false);
                if(loadedScene!=null)
                {
                    var unload=SceneManager.UnloadSceneAsync(loadedScene);
                    if(unload!=null)while(!unload.isDone)yield return null;
                }
                loadedScene=Title?"Shaft":Factory?"Factory":"Tavern";
                var loadingScene=SceneManager.LoadSceneAsync(loadedScene,LoadSceneMode.Additive);
                while(!loadingScene.isDone) {Progress=.1f*loadingScene.progress;yield return null;}
                // Headless QA still exercises additive scene load/unload, network snapshots and readiness.
                if(app.WithoutGraphics)
                {
                    if(version!=request)continue;
                    Progress=1;Loaded=true;loading=false;elapsed=0;
                    break;
                }
                room=new GameObject(loadedScene+" / 3D");
                SceneManager.MoveGameObjectToScene(room,SceneManager.GetSceneByName(loadedScene));
                RenderSettings.fogColor=ConvertSpace.Hex(Factory?"202339":"241328");
                RenderSettings.fogDensity=Factory?(app.Config.lighting==0?.049f:.04f):.015f;
                eye.farClipPlane=Factory?(app.Config.lighting==0?40:54):85;
                RenderSettings.ambientLight=ConvertSpace.Hex(Factory?"7784ad":"9384a3");
                if(Title)
                {
                    hero=art.Place("Seeker",room.transform,layout.Cabin.U()+new Vector3(-.72f,.02f,-.41f),22);
                    MakeTitle();
                }
                else if(Factory) yield return ConstructFactory();
                else
                {
                    var ids=new List<string>{"Hall","Vault","Stairs"};
                    foreach(var name in layout.zones.Keys) if(name!="Lift")ids.Add(name);
                    for(int i=0;i<ids.Count;i++)
                    {
                        var id=ids[i];
                        float[] a=layout.zones.TryGetValue(id,out var zone)?zone:new float[4];
                        modules.Add(id,art.Place(id,room.transform,V.FromBlender(a).U(),180-a[3]));
                        Progress=.1f+.7f*(i+1)/ids.Count;
                        if(i%5==4) yield return null;
                    }
                    Illuminate();
                    MakeHome();
                }
                Progress=.93f;
                ApplyLights();
                BindRoom();
                if(version!=request)continue;
                Progress=1;Loaded=true;loading=false;elapsed=0;
                break;
            }
        }
        IEnumerator ConstructFactory()
        {
            IEnumerator factory=null;
            MakeFactory(ref factory);
            if(factory!=null) yield return factory;
        }
        public static Light Lamp(Transform parent,Vector3 position,string hue,float intensity,float range)
        {
            var obj=new GameObject("Свет");obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
            var light=obj.AddComponent<Light>();light.type=LightType.Point;
            light.color=ConvertSpace.Hex(hue);light.range=range;light.intensity=intensity;
            return light;
        }
        void Illuminate()
        {
            var cfg=JObject.Parse(art.Table("Lighting"));
            foreach(string k in new[]{"points","areas"}) foreach(var row in cfg[k])
            {
                string id=(string)row[0];
                if(id=="Cabin" || id=="Gate" || id=="Brass") continue;
                bool area=k=="areas";
                float power=(float)row[4];
                var l=Lamp(room.transform,new Vector3((float)row[1],(float)row[3],(float)row[2]),
                    (string)row[5],area?power*.006f:Mathf.Pow(power,.61f)*.195f,
                    area?(float)row[6]:Mathf.Clamp(Mathf.Sqrt(power)*.34f,2.1f,6.1f));
                l.name=id;lights.Add(l);
            }
            foreach(float x in new[]{-9f,9f})foreach(float z in new[]{-4.1f,.2f,4.25f})
                lights.Add(Lamp(room.transform,new Vector3(x,2.75f,z),"ff8538",3.2f,3.8f));
            foreach(float x in new[]{-6f,0f,6f})foreach(float y in new[]{2.7f,-2.14f})
                lights.Add(Lamp(room.transform,new Vector3(x,y,-5.7f),"ff9035",3.5f,3.65f));
        }

        public void Update(float dt)
        {
            if(app.WithoutGraphics)return;
            if(!Loaded){WhileLoading(dt);return;}
            elapsed+=dt;
            if(Title)
            {
                eye.fieldOfView=57;eye.transform.SetPositionAndRotation(layout.Cabin.U()+new Vector3(.14f,1.3f,1.67f),
                    Quaternion.Euler(9,180,0));
                art.Pose(hero,"Seeker_Idle",elapsed,true);
                TitleFrame(dt);
                return;
            }
            if(world==null || me==null)return;
            Detail(0,true);
            if(!Factory) {
                art.Pose(modules["Hearth"],"Hearth_Burn",elapsed,true);
                art.Pose(modules["Chef"],"Chef_Idle",elapsed,true);
                art.Pose(modules["Closet"],"Closet_Blink",elapsed,true);
                UpdateHome(dt);
            }
            art.Pose(cabin,"Lift_Watch",elapsed,true);
            Detail(0,false);
            Detail(1,true);
            CameraFrame(dt);
            Detail(1,false);
            PersonFrame(dt);
            Detail(2,true);
            DropFrame();
            UpdateTravel(dt);
            UpdateFactory(dt);
            EffectsFrame(dt);
            Detail(2,false);
        }
        public void Cue(Pulse cue) { if(!app.WithoutGraphics)Effect(cue); }
        public void Dispose()
        {
            if(app.WithoutGraphics)return;
            ClearPortrait();DisposeDyes();Release();
            if(occlusion)occlusion.SetActive(originalOcclusion);
            if(volume && volume.profile)Object.Destroy(volume.profile);
            if(pipeline) Object.Destroy(pipeline);
        }
        partial void InitVisuals();
        partial void Detail(int label,bool begin);
        partial void ClearDynamic();
        partial void BindRoom();
        partial void MakeTitle();
        partial void TitleFrame(float dt);
        partial void MakeHome();
        partial void UpdateHome(float dt);
        partial void MakeFactory(ref IEnumerator build);
        partial void UpdateFactory(float dt);
        partial void UpdateTravel(float dt);
        partial void WhileLoading(float dt);
        partial void EffectsFrame(float dt);
        partial void Effect(Pulse cue);
        partial void Release();
    }
}
