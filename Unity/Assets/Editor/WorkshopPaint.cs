using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        static readonly Dictionary<string,Material> costumes=new(),stencils=new();
        static Shader paintShader,enamelShader;
        static void SetPalette()
        {
            enamelShader=Get<Shader>("Assets/Resources/Look/Enamel.shader");
            paintShader=Get<Shader>("Assets/Resources/Look/Painted.shader");
            costumes.Clear();stencils.Clear();
            Directory.CreateDirectory(Output+"Costumes");
        }

        static bool PaintedObject(string id)
        {
            if(id is "Relics" or "Bench" or "ChairL" or "ChairR" or "Sofa" or "Hearth" or "Table" or "Lift" or "Gauge" or "ShaftBay" or "Arcade" or "Closet" or "Pot" or "Chest" or "Forge" or "Seeker" or
                "Chef" or "Medic" or "Radio" or "Cuff" or "Prize" or "Mouse" or "Drummer" or "Jester" or
                "Bear" or "Hare" or "Elephant" or "Stand" or "StarWell" or "Large" or "Small")return true;
            return id.StartsWith("Skin") || id.StartsWith("Staff") || id.StartsWith("Palm") ||
                id.StartsWith("Toy") || id.StartsWith("Calm") || id.StartsWith("Target") || char.IsLower(id[0]);
        }

        static Material Pigment(Material origin)
        {
            if(origin.renderQueue>2500 || !origin.HasProperty("_BaseMap"))return origin;
            string name=origin.name;
            if(costumes.TryGetValue(name,out var found))return found;
            var m=new Material(origin){shader=paintShader,name=name};
            string key=name.StartsWith("Base.")?name.Substring(5):name;
            bool cloth=key is "PortRed" or "PortCord" or "BearNap" or "RoseNap" or "MossNap" or "Bunny" or "Elephant" or "Teddy" or
                "ToyLight" or "Scar" or "Thread" or "Cord" or "Linen" or "RosePatch" or "Ochre" or "Jester" or
                "Chestnut" or "Heather" or "Lichen" or "Biscuit" or "Powder" or "Wheat" or "Hemp" or
                "Lilac" or "Saffron" or "PlushCord" or "Velveteen" or "Canvas" or "Pine" or "Denim" or "Cloth" or "Pocket" or "Hair" or "Strap";
            bool glass=key is "Circus" or "Horn" or "Cinder" or "Char" or "GlazeRed" or "Ruby" or "ColdGem" or "Night" or "Lens" or "Enamel" or "Porcelain";
            bool polished=key is "PortGold" or "PortAged" or "PortBlaze" or "PortRust" or "PortIron" or "PortSteel" or "InnBand" or "InnStrap" or "InnLatten" or "Brassy" or "Iron" or "Gilt" or "Bronze" or "Copper" or "Tarnish" or "Glaze";
            m.SetFloat("_Nap",cloth?.89f:glass || polished?0:.19f);
            m.SetFloat("_Vivid",cloth && key is not ("Chestnut" or "Heather" or "Lichen")?.27f:0);
            m.SetFloat("_Edge",cloth?1.32f:polished?1.09f:.89f);
            m.SetFloat("_Key",cloth?1.10f:1.04f);
            if(glass || polished)m.SetFloat("_Smoothness",glass?.59f:.47f);
            if(polished)m.SetFloat("_Metallic",Mathf.Max(.49f,m.GetFloat("_Metallic")));
            if(key.StartsWith("Cane") || key.StartsWith("Rod"))
            {
                bool plate=m.GetFloat("_Metallic")>.209f;
                m.SetFloat("_Key",plate?1.38f:1.174f);
                m.SetFloat("_Edge",plate?1.24f:1.08f);
                m.SetFloat("_Nap",key.Contains("Hide") || key.Contains("Cloth")?.43f:.037f);
                if(key is "RodVenin" or "RodVeninDark" or "RodVeninLight" or "RodCitron")
                {
                    m.SetFloat("_Smoothness",.72f);
                    m.SetFloat("_Edge",1.24f);
                    m.SetFloat("_Vivid",.47f);
                }
            }
            if(key.StartsWith("Smith"))
            {
                m.shader=Get<Shader>("Assets/Resources/Look/Smith.shader");
                bool gilt=key is "SmithGold" or "SmithBand" or "SmithGlow";
                bool metallic=m.GetFloat("_Metallic")>.2f;
                bool enamel=key is "SmithRuby" or "SmithJade" or "SmithLeaf" or "SmithDeep" or "SmithAzure" or "SmithSand";
                m.SetFloat("_Gold",gilt?1:0);
                m.SetFloat("_Edge",gilt?.867f:metallic?.923f:enamel?.84f:.32f);
                m.SetFloat("_Smoothness",gilt?.51f:enamel?.643f:metallic?.47f:.24f);
                m.SetFloat("_Key",gilt?1.071f:enamel || metallic?.943f:.779f);
                m.SetFloat("_Nap",0);
                m.SetFloat("_Vivid",gilt?.174f:.072f);
                m.SetFloat("_Turquoise",key.StartsWith("SmithOx")?1:0);
                if(key=="SmithPlasma")m.SetFloat("_Plasma",1);
                if(key=="SmithCoal")m.SetColor("_EmissionColor",new Color(2.23f,1.31f,.673f));
                if(key=="SmithSand")m.SetColor("_EmissionColor",new Color(.82f,1.27f,1.523f));
            }
            if(key.StartsWith("Port"))
            {
                m.shader=Get<Shader>("Assets/Resources/Look/Hotel.shader");
                m.SetFloat("_Key",cloth?.67f:polished?1.12f:.91f);
                m.SetFloat("_Edge",cloth?.43f:.82f);
                m.SetFloat("_Gold",key is "PortGold" or "PortBlaze" or "PortAged"?1:0);
                if(key=="PortGlass")m.SetColor("_EmissionColor",new Color(3.83f,1.88f,.47f));
                if(key=="PortBlue")m.SetColor("_EmissionColor",new Color(.72f,1.27f,1.983f));
                if(key=="PortPearl")m.SetColor("_EmissionColor",new Color(1.48f,1.43f,.93f));
                if(key=="PortFace"){m.SetFloat("_Key",.17f);m.SetFloat("_Edge",.095f);}
            }
            if(key=="InnRings" || key=="InnStave" || key=="InnCask")
            {
                m.SetFloat("_Key",1.24f);m.SetFloat("_Edge",.84f);
                if(key=="InnRings")m.SetColor("_EmissionColor",Color.black);
            }
            if(key.StartsWith("Snug"))
            {
                m.shader=Get<Shader>("Assets/Resources/Look/Fireside.shader");
                bool velvet=key is "SnugVelvet" or "SnugPiping" or "SnugCrease" or "SnugWelt";
                bool blaze=key is "SnugFlame" or "SnugLight" or "SnugWhite" or "SnugEmber";
                bool steel=key is "SnugEdge" or "SnugIron";
                m.SetFloat("_Key",velvet?1.12f:.77f);
                m.SetFloat("_Edge",velvet?.277f:steel?.291f:.104f);
                m.SetFloat("_Nap",velvet?.932f:.0f);
                m.SetFloat("_Vivid",velvet?.069f:.011f);
                m.SetFloat("_Fire",blaze?1:0);
                if(key is "SnugBlack" or "SnugSoot")m.SetFloat("_Edge",.012f);
                m.SetFloat("_Soot",key is "SnugBlack" or "SnugSoot"?1:key=="SnugAshes"?.61f:steel?.26f:0);
                m.SetFloat("_Wax",key is "SnugWax" or "SnugDrop"?1:0);
                if(key=="SnugFlame")m.SetColor("_EmissionColor",new Color(2.07f,.893f,.23f));
                if(key=="SnugLight")m.SetColor("_EmissionColor",new Color(3.13f,1.839f,.62f));
                if(key=="SnugWhite")m.SetColor("_EmissionColor",new Color(4.735f,3.98f,1.788f));
            }
            if(key=="Overall" || key=="Doeskin")
            {
                bool suede=key=="Doeskin";
                m.SetFloat("_Nap",suede?.24f:.67f);
                m.SetFloat("_Vivid",suede?.04f:.061f);
                m.SetFloat("_Edge",suede?1.31f:1.04f);
                m.SetFloat("_Key",suede?1.45f:1.18f);
            }
            if(key=="Char"){
                m.SetFloat("_Metallic",.67f);
                m.SetFloat("_Smoothness",.64f);
                m.SetFloat("_Edge",1.33f);
                m.SetFloat("_Key",1.42f);
            }
            if(key=="GlazeRed")m.SetColor("_EmissionColor",new Color(.83f,.24f,.16f));
            if(key=="EmbroideredX")m.SetColor("_EmissionColor",new Color(7.21f,5.17f,1.3f));
            if(key=="Ruby")m.SetColor("_EmissionColor",new Color(1.63f,.43f,.22f));
            if(key=="Hex")m.SetColor("_EmissionColor",new Color(6.7f,3.8f,1.93f));
            if(key=="RedHot")m.SetColor("_EmissionColor",new Color(2.36f,.56f,.33f));
            return costumes[name]=Write(Output+"Costumes/"+name+".mat",m);
        }

        static void PaintStencil(GameObject obj)
        {
            Material Printed(Material src)
            {
                if(stencils.TryGetValue(src.name,out var known))return known;
                string hue=src.name switch {
                    "Base.Stripe"=>"cc8b38","Base.Porcelain"=>"dfad73",
                    "Base.ToyLight"=>"f5d399","Base.Cherry"=>"962639","Base.RosePatch"=>"dc6858",
                    "Base.Tarnish"=>"673430",_=>"291b28"
                };
                var m=new Material(enamelShader){name="Ink."+src.name,enableInstancing=true};
                m.SetColor("_BaseColor",ConvertSpace.Hex(hue));
                m.SetFloat("_Fresco",1);
                m.EnableKeyword("FADED_INK");
                return stencils[src.name]=Write(Output+"Materials/"+m.name+".mat",m);
            }
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials=r.sharedMaterials.Select(Printed).ToArray();
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void DressFittings(GameObject obj)
        {
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials=r.sharedMaterials.Select(m=>m.shader==enamelShader?m:Pigment(m)).ToArray();
        }

        static void DressArt(GameObject obj)
        {
            foreach(var renderer in obj.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials=renderer.sharedMaterials.Select(Pigment).ToArray();
        }
    }
}
