#if ABYSS_QA
using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Debug=UnityEngine.Debug;

namespace Abyss
{
    // Automated playback is exclusive to control builds. The developer profile uses the normal UI.
    public sealed partial class GameApp
    {
        string suite, output;
        int n, frame;
        double began;
        readonly List<double> samples=new List<double>();
        int faults;
        RenderTexture reviewTarget,landscape;
        double previous;
        double interval;
        string Cli(string key,string fallback)
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,key);
            return i<0 || i>=args.Length-1?fallback:args[i+1];
        }
        partial void InitialiseQA()
        {
            suite=Cli("-qa","");
            if(string.IsNullOrEmpty(suite)) return;
            IsQA=true;
            output=Path.GetFullPath(Cli("-review","Review"));
            Directory.CreateDirectory(output);
            Application.logMessageReceived+=(s,trace,type)=>{
                if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert)
                {
                    if(++faults==1) Application.Quit(3);
                }
            };
            if(int.TryParse(Cli("-tier","1"),out int tier)) Config.Preset(tier);
            Config.master=0;Config.fpsLimit=suite=="gallery" || suite=="bench"?120:60;Config.micEnabled=false;
            if(int.TryParse(Cli("-qaFps",""),out int cap) && cap is 30 or 60 or 120)
            {
                Config.vsync=false;Config.fpsLimit=cap;
                Debug.Log($"ABYSS QA limit {cap} fps");
            }
            if(!Application.isBatchMode)AudioListener.volume=0;
            began=previous=Now;
            if(!Application.isBatchMode && int.TryParse(Cli("-film",""),out var rate) && rate>0)
                strips=new Strips(output,rate);
        }

        readonly (float x,float z,float y,float yaw,float pitch,string id)[] views={
            (.05f,-3.08f,0,12,-5,"Hall"),
            (1.25f,8.08f,0,128,-9,"Lift"),
            (4.22f,1.98f,0,90,-10,"Chef"),
            (-2.97f,3.15f,0,0,0,"Closet"),
            (-1.65f,-1.4f,-4.4f,4,-4,"Vault"),
            (-5.77f,3.1f,-4.4f,0,-12,"Forge"),
            (0,7.88f,-4.4f,-12,-9,"Range"),
            (-6.2f,1.5f,0,0,0,"Fire"),
            (.05f,-2,0,8,-2,"Seeker"),
            (.05f,-2,0,8,-2,"Back")
        };
        void Shot(string name)
        {
            if(!reviewTarget || strips!=null) return;
            var old=RenderTexture.active;
            RenderTexture.active=reviewTarget;
            var shot=new Texture2D(reviewTarget.width,reviewTarget.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,shot.width,shot.height),0,0,false);
            shot.Apply(false,false);
            RenderTexture.active=old;
            var pixels=shot.GetRawTextureData<byte>();
            int range=0;
            for(int i=0;i<pixels.Length;i+=173)range=Math.Max(range,pixels[i]);
            if(range<28)Debug.LogError("ABYSS Empty view "+name);
            File.WriteAllBytes(Path.Combine(output,name+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }
        void Done()
        {
            SilenceOutput();
            ReportGlare();
            strips?.Finish();
            Debug.Log($"ABYSS QA complete {suite}, errors={faults}");
            File.WriteAllText(Path.Combine(output,"finished.txt"),$"{suite} errors={faults}");
            Application.Quit(faults==0?0:3);
        }
        readonly WaitForEndOfFrame skinnedFrame=new();
        System.Collections.IEnumerator RecordPose(float dt)
        {
            yield return skinnedFrame;
            RecordFrame(dt);
        }
        partial void TickQA(float dt)
        {
            if(!IsQA)return;
            // Rendering a close view in Update can pair a newly moved weapon
            // with the previous frame of the skinned hand.
            if(!Application.isBatchMode && suite is "grips" or "canes" or "magic" or "fire" or "sun" or "lift" or "trials" or "mirror" or "carauto" or "pose" or "lodge" or "seats" or "skins" or "stations" or "observer" or "smith" or "press")
            {
                StartCoroutine(RecordPose(dt));return;
            }
            RecordFrame(dt);
        }
        void RecordFrame(float dt)
        {
            bool crossing=(suite=="lift" || suite=="memory") && World?.lift.stage==Passage.Travel;
            if(!Application.isBatchMode && (Ready || crossing) && Stage!=null)
            {
                if(!reviewTarget)
                {
                    // QA renders at the requested size even when Windows clamps the hidden window to its monitor.
                    int w=int.TryParse(Cli("-screen-width",""),out var rw)?Math.Clamp(rw,960,3840):Screen.width;
                    int h=int.TryParse(Cli("-screen-height",""),out var rh)?Math.Clamp(rh,540,2160):Screen.height;
                    Debug.Log($"ABYSS Image {w}x{h}");
                    reviewTarget=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);
                    reviewTarget.Create();
                    // The camera target selects the intermediate colour format in URP.
                    // Keep the game HDR until tone mapping; only the final UI copy is LDR.
                    var hdr=RenderTextureFormat.RGB111110Float;
                    landscape=new RenderTexture(w,h,24,SystemInfo.SupportsRenderTextureFormat(hdr)
                        ?hdr:RenderTextureFormat.DefaultHDR);
                    landscape.Create();
                    Stage.eye.targetTexture=landscape;
                    Stage.eye.aspect=w/(float)h;
                    Stage.eye.enabled=suite=="carauto";
                }
                if(suite=="gait" && chapter>=4 && Me!=null)
                {
                    var center=Me.p.U()+Vector3.up*.71f;
                    var side=chapter<=5?new Vector3(.42f,.31f,1.04f):new Vector3(-1.04f,.31f,.42f);
                    Stage.eye.transform.position=center+side;
                    Stage.eye.transform.LookAt(center);Stage.eye.fieldOfView=76;
                }
                if(suite=="body" && Me!=null && chapter>=1 && chapter<=3)
                {
                    var center=Me.p.U()+Vector3.up*1.41f;
                    if(chapter==3 && n==1)center+=V.Look(Me.yaw).U()*.58f;
                    Vector3 side=chapter==3?new Vector3(1.95f,.08f,.75f):new Vector3(1.21f,-.05f,1.56f);
                    Stage.eye.transform.position=center+Quaternion.Euler(0,Me.yaw,0)*side;
                    Stage.eye.transform.LookAt(center);Stage.eye.fieldOfView=45;
                }
                if(suite=="skins" && Me!=null && chapter==1 && n<5)
                {
                    var center=Me.p.U()+Vector3.up*1.034f;
                    float angle=age<.6f?0:age<1.6f?47:age<2.1f?160:age<2.65f?-78:13;
                    Vector3 side=Quaternion.Euler(0,Me.yaw+angle,0)*new Vector3(0,.24f,2.63f);
                    Stage.eye.transform.position=center+side;
                    Stage.eye.transform.LookAt(center);Stage.eye.fieldOfView=46;
                }
                if(suite=="eyes" && Me!=null && chapter>=1 && chapter<=6)
                    Stage.PhotographEyes(chapter==1 && n==6?frame+1:0);
                if(suite=="canes" && Me!=null)PoseCanes();
                if(suite=="grips" && Me!=null)PoseGloves();
                if(suite=="sun" && Me!=null)PoseSun();
                Canvas.ForceUpdateCanvases();
                SampleFrame(6,ref dt);
                // In a hidden process even an enabled display camera can be
                // skipped. Check the pipeline submission before taking a copy.
                if(!Stage.eye.enabled || !Stage.ViewSubmitted)Stage.eye.Render();
                if(suite=="grips" && Me!=null)RestoreGloves();
                if(suite=="lodge" || suite=="press" && n is 3 or 5 or 6 || suite=="smith" && n%4>=2 || suite=="sun" || suite=="grips" || suite=="canes" && chapter<=2)Graphics.Blit(landscape,reviewTarget);
                else ink.TraceImage(reviewTarget);
                CheckGlare();
                SampleFrame(7,ref dt);
                strips?.Observe(reviewTarget,Now,chapter,n,age);
                if(crossing && suite=="lift" && !Ready && Stage.Progress>.02f && Stage.Progress>fraction+.274f)
                {
                    fraction=Stage.Progress;
                    Shot($"Transit-{World.levelSerial}-{fraction*100:00}");
                }
            }
            double stamp=Now;
            interval=(stamp-previous)*1000;
            previous=stamp;
            if(suite=="memory")CrossingInterval();
            if(faults>0 || Now-began>(suite is "tour" or "cycle" or "smith"?810:240)) { if(faults==0)faults++;Done();return; }
            if(suite!="gallery"){Scenario(dt);return;}
            if(!Ready)return;
            frame++;
            if(IsMenu)
            {
                if(frame==38) Shot("Title");
                if(frame==62)
                {
                    var s=new Simulation(Rules);
                    s.New("Осмотр",1,43,Profile);
                    Enter(s,s.Players[0].Id);
                    frame=0;
                }
                return;
            }
            if (n>=views.Length) { if(frame>=10)Done();return; }
            var v=views[n];
            if(frame==1)
            {
                Me.Warp(new V(v.x,v.y,v.z),v.yaw,v.pitch);Input.Sync(Me);
                Input.view.Reset(v.id=="Back");
                if(v.id=="Seeker") Input.view.Press(Now-1);
                samples.Clear();
            }
            if(frame>=22 && frame<64) samples.Add(interval);
            if(frame==65)
            {
                Shot(v.id);
                Config.matteMaterials=false;Stage.ApplyFinish();
            }
            if(frame==66)
            {
                Shot(v.id+"-Gloss");
                Config.matteMaterials=true;Stage.ApplyFinish();
            }
            if(frame==73)
            {
                samples.Sort();
                Debug.Log($"ABYSS PERF {v.id} {Screen.width}x{Screen.height} median={samples[samples.Count/2]:F2}ms p95={samples[(int)(samples.Count*.95)]:F2}ms");
                frame=0;n++;
            }
        }
        partial void Scenario(float dt);
    }
}
#endif
