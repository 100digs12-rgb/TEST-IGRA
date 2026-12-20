using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        public const string CatalogPath="Assets/Resources/Collection.asset";
        const string Output="Assets/Prepared/";
        static readonly Dictionary<string, Material> palette=new Dictionary<string, Material>();
        static JObject map, slots;
        static T Get<T>(string file) where T:Object
        {
            var obj=AssetDatabase.LoadAssetAtPath<T>(file.Replace('\\','/'));
            if (!obj) throw new InvalidDataException("Нет ресурса " + file);
            return obj;
        }
        static T Write<T>(string path,T obj) where T:Object
        {
            var old=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!old) { AssetDatabase.CreateAsset(obj,path); return obj; }
            EditorUtility.CopySerialized(obj,old);
            Object.DestroyImmediate(obj);
            EditorUtility.SetDirty(old);
            return old;
        }

        static Material Surface(string name)
        {
            if (palette.TryGetValue(name,out var ready)) return ready;
            var slot=slots[name];
            string key=name.StartsWith("Base.")?name.Substring(5):"";
            var swatch=map[key];
            string tex=(string)slot?["textures"]?[0]??(string)swatch?["texture"];
            float metallic=(float?)swatch?["metallic"]??0;
            float smooth=(float?)swatch?["smoothness"]??.24f;
            float alpha=(float?)swatch?["opacity"]??1;
            float emission=(float?)swatch?["emission"]??0;
            Color c=Color.white;
            if (tex==null)
            {
                c=ConvertSpace.Hex(name switch {
                    "Deep"=>"0a418a","Team"=>"22eafa","Aqua"=>"0bc7ea","Tint"=>"8bffff",
                    _=>(string)swatch?["color"]??"f6bf66"});
                if (name=="Team" || name=="Aqua" || name=="Tint") emission=.55f;
            }
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name, enableInstancing=true};
            c.a=alpha;
            if (tex!=null) m.SetTexture("_BaseMap",Get<Texture2D>(Art+tex));
            m.SetColor("_BaseColor",c);
            m.SetFloat("_Metallic",metallic*.75f);
            m.SetFloat("_Smoothness",smooth);
            if (emission>0)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if(tex!=null) m.SetTexture("_EmissionMap",Get<Texture2D>(Art+tex));
                m.SetColor("_EmissionColor",c.linear*emission);
            }
            if (alpha<.99f)
            {
                m.SetOverrideTag("RenderType","Transparent");
                m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);
                m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_SrcBlendAlpha",(int)BlendMode.One);
                m.SetInt("_DstBlendAlpha",(int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite",0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetShaderPassEnabled("ShadowCaster",false);
                m.renderQueue=(int)RenderQueue.Transparent;
            }
            return palette[name]=Write(Output+"Materials/"+name+".mat",m);
        }

        static Material Translate(Renderer r,Material m)
        {
            string key=m?m.name:"Base.Dusk";
            if(key.EndsWith(".001") && !slots.ContainsKey(key)) key=key.Substring(0,key.Length-4);
            if(r.name=="Strap • woven" || r.name=="Hood trim • ribbon") key="Team";
            if(r.name.StartsWith("PalmR.") || r.name.StartsWith("PalmL.") || r.name=="Cuff.Geo")
                key=key switch {
                    "Base.Iron"=>"Leather","Base.Chain"=>"Strap","Base.Slate"=>"Trim","Base.Belt"=>"Plum",
                    "Base.Honey"=>"Amber","Base.Squash"=>"Canvas","Base.Oak"=>"Worn","Base.Jade"=>"Team",
                    "Base.Teal"=>"Deep", _=>key
                };
            return Surface(key);
        }
        static GameObject Transfer(string file)
        {
            string id=Path.GetFileNameWithoutExtension(file);
            var obj=Object.Instantiate(Get<GameObject>(file));
            obj.name=id;
            foreach(var a in obj.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                var old=r.sharedMaterials;
                r.sharedMaterials=old.Select(m=>Translate(r,m)).ToArray();
                if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen=false;
                if(r.name.EndsWith(".Price") || r.name.StartsWith("Stack.") || r.name.StartsWith("Shop.") ||
                    r.name.StartsWith("Forge.Odds.Title") || r.name.StartsWith("Forge.Odds.Odds") ||
                    r.name.StartsWith("Large.Board.D") || r.name=="Lift.Entrance.Indicator")
                    r.enabled=false;
            }
            if(id=="Seeker") CombineSeeker(obj);
            string prefab=Output+"Models/"+id+".prefab";
            PrefabUtility.SaveAsPrefabAsset(obj,prefab,out bool ok);
            Object.DestroyImmediate(obj);
            if(!ok) throw new InvalidDataException(prefab);
            return Get<GameObject>(prefab);
        }

        static void BuildArt()
        {
            Directory.CreateDirectory(Output+"Models");
            Directory.CreateDirectory(Output+"Materials");
            AssetDatabase.Refresh();
            slots=JObject.Parse(File.ReadAllText(Art+"Config/material_slots.json"));
            map=JObject.Parse(File.ReadAllText(Art+"Textures/mapping.json"));
            string foundry=Art+"Textures/Foundry/mapping.json";
            if(File.Exists(foundry))map.Merge(JObject.Parse(File.ReadAllText(foundry)));
            palette.Clear();
            var bank=ScriptableObject.CreateInstance<ArtBank>();
            bank.name="Collection";
            bank.pipeline=Get<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            bank.rendererData=Get<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            bank.lit=Shader.Find("Universal Render Pipeline/Lit");
            bank.unlit=Shader.Find("Universal Render Pipeline/Unlit");
            bank.insignia=Get<Texture2D>(Art+"Insignia.png");
            bank.icons=Get<Texture2D>(Art+"UI/Icons.png");
            bank.closetFrame=Get<Texture2D>(Art+"UI/Closet.png");
            bank.arsenalFrame=Get<Texture2D>(Art+"UI/Chest.png");
            bank.locked=Enumerable.Range(0,4).Select(i=>Get<Texture2D>(Art+"UI/Locked"+i+".png")).ToArray();
            bank.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bank.tables=Directory.GetFiles("Assets/Resources/Data","*.json").OrderBy(p=>p)
                .Select(p=>Get<TextAsset>(p)).ToArray();
            foreach(var prop in map.Properties()) Surface("Base."+prop.Name);
            var models=Directory.GetFiles(Art+"Models","*.fbx").OrderBy(p=>p)
                .Where(p=>!Path.GetFileName(p).StartsWith("Small",StringComparison.Ordinal) &&
                    !Path.GetFileName(p).StartsWith("gem",StringComparison.Ordinal) &&
                    !Path.GetFileName(p).StartsWith("blank",StringComparison.Ordinal))
                .Select(Transfer).ToList();
            AddFactoryArt(models);
            bank.modules=models.ToArray();
            var filenames=Directory.GetFiles(Art+"Animations","*.fbx").OrderBy(p=>p)
                .Where(p=>!Path.GetFileName(p).StartsWith("Small",StringComparison.Ordinal)).ToArray();
            bank.clips=filenames.Select(p=>AssetDatabase.LoadAllAssetsAtPath(p.Replace('\\','/'))
                .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"))).ToArray();
            bank.clipIds=filenames.Select(Path.GetFileNameWithoutExtension).ToArray();
            bank.materials=palette.Values.ToArray();
            Debug.Log($"ABYSS Bank: {bank.modules.Length} prefabs, {bank.materials.Length} materials, {bank.clips.Length} clips");
            Write(CatalogPath,bank);
            AssetDatabase.SaveAssets();
        }
        static partial void AddFactoryArt(List<GameObject> models);
    }
}
