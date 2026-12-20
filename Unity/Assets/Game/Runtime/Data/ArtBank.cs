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
        public Material[] materials;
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
        readonly Dictionary<string,string> data=new Dictionary<string, string>();
        readonly HashSet<string> animated=new HashSet<string>();

        public void Initialise()
        {
            byName.Clear(); motions.Clear(); palette.Clear(); data.Clear();
            foreach (var m in modules) if(m) byName[m.name]=m;
            animated.Clear();
            for (int i=0;i<clips.Length;i++) if (clips[i]) {
                motions[clipIds[i]]=clips[i];
                animated.Add(clipIds[i].Split('_')[0]);
            }
            foreach(var m in materials) if(m) palette[m.name]=m;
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
