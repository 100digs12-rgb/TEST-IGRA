using System;
using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Abyss
{
    [CreateAssetMenu(menuName="Первая вылазка/Библиотека")]
    public sealed class ArtBank : ScriptableObject
    {
        public GameObject[] modules;
        public AnimationClip[] clips;
        public string[] clipIds;
        public Material[] materials,pigments;
        public Texture2D insignia, icons, closetFrame, arsenalFrame;
        public Texture2D[] locked;
        public UniversalRenderPipelineAsset pipeline;
        public UniversalRendererData rendererData;
        public Shader lit, unlit;
        public Font font;
        public TextAsset[] tables;

        readonly Dictionary<string,GameObject> byName=new Dictionary<string, GameObject>();
        readonly Dictionary<string,AnimationClip> motions=new Dictionary<string, AnimationClip>();
        readonly Dictionary<string,Material> palette=new Dictionary<string, Material>();
        readonly Dictionary<string,Material> stagePaint=new();
        readonly Dictionary<string,MaterialPropertyBlock> staffPaint=new();
        readonly Dictionary<string,string> data=new Dictionary<string, string>();
        readonly HashSet<string> animated=new HashSet<string>();

        public void Initialise()
        {
            byName.Clear(); motions.Clear(); palette.Clear(); data.Clear();staffPaint.Clear();
            foreach (var m in modules) if(m) byName[m.name]=m;
            for(int tier=0;tier<4;tier++)
            {
                string key="StaffFire"+tier;
                var parts=Resources.LoadAll("Fire/"+key);
                var staff=Array.Find(parts,x=>x is GameObject) as GameObject;
                var array=Array.Find(parts,x=>x is Texture2DArray) as Texture2DArray;
                if(!staff || !array)throw new InvalidOperationException("Не все части посоха загружены "+key);
                byName[key]=staff;
                // Bind to the instance, so asset refreshes cannot reset the palette on the imported material.
                var paint=new MaterialPropertyBlock();
                paint.SetTexture("_Paint",array);
                staffPaint.Add(key,paint);
            }
            animated.Clear();
            for (int i=0;i<clips.Length;i++) if (clips[i]) {
                motions[clipIds[i]]=clips[i];
                animated.Add(clipIds[i].Split('_')[0]);
            }
            foreach(var m in materials) if(m) palette[m.name]=m;
            stagePaint.Clear();
            if(pigments!=null)foreach(var m in pigments)if(m)stagePaint[m.name]=m;
            foreach(var t in tables) if(t) data[t.name]=t.text;
        }
        public string Table(string key) => data[key];
        public bool Contains(string key) => byName.ContainsKey(key);
        public GameObject Place(string key,Transform parent,Vector3 position,float yaw=0)
        {
            var obj=Instantiate(byName[key],parent,false);
            obj.name=key;
            obj.transform.localPosition=position;
            obj.transform.localRotation=Quaternion.Euler(0,yaw,0);
            if(staffPaint.TryGetValue(key,out var paint))obj.GetComponent<MeshRenderer>().SetPropertyBlock(paint);
            // Standalone builds require an Animator on the root for generic clip sampling.
            if(animated.Contains(key)) {
                var animator=obj.GetComponent<Animator>();
                if(!animator) animator=obj.AddComponent<Animator>();
                animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            }
            return obj;
        }
        public AnimationClip Clip(string name) => motions.TryGetValue(name,out var c)?c:null;
        public Material Painted(string key)=>stagePaint.TryGetValue(key,out var m)?m:Mat(key);
        public Material Mat(string key) => palette.TryGetValue(key,out var m) ? m : palette["Base.Gilt"];
        public void Pose(GameObject obj,string name,float time,bool loop=false)
        {
            if(!obj || !motions.TryGetValue(name,out var clip)) return;
            clip.SampleAnimation(obj,loop?Mathf.Repeat(time,clip.length):Mathf.Clamp(time,0,clip.length));
        }
    }

    public static class ConvertSpace
    {
        public static Vector3 U(this V v) => new Vector3(v.x,v.y,v.z);
        public static V Sim(this Vector3 v) => new V(v.x,v.y,v.z);
        public static Color Hex(string code)
        {
            if (!ColorUtility.TryParseHtmlString("#"+code, out var c)) return Color.white;
            return c;
        }
        public static Transform Part(this GameObject obj,string name)
        {
            if(!obj) return null;
            foreach (var t in obj.GetComponentsInChildren<Transform>(true)) if (t.name==name) return t;
            return null;
        }
    }
}
