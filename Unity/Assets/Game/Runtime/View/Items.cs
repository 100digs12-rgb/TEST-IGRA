using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Abyss.Core;
using Object=UnityEngine.Object;

namespace Abyss
{
    // One instance per displayed item. Visuals are keyed by identity and can be rebuilt from a snapshot.
    public sealed class ItemView
    {
        public readonly GameObject root;
        public Transform T=>root.transform;
        public readonly GameObject shape;
        public readonly Item item;
        public readonly Transform liquid,cork,crystal,tip;
        readonly float radius;
        public static string Key(Item it) => it.kind switch {
            Kind.Staff=>it.Cursed?"StaffStarter":"Staff"+it.weapon.school.ToString()+
                (it.weapon.school==School.Heal?it.weapon.rarity.ToString():""),
            Kind.Soup=>"bowl"+it.variant, Kind.Potion=>"empty0", Kind.Soul=>"soul0",
            Kind.Relic=>"relic"+it.variant, _=>"Toy"+it.variant};
        public ItemView(ArtBank art,Rules rules,Item it,Transform parent)
        {
            item=it;
            string key=Key(it);
            root=new GameObject(key+"-"+it.id);
            T.SetParent(parent,false);
            if(!art.Contains(key))key="soul0";
            shape=art.Place(key,T,Vector3.zero,180);
            if(it.Staff)
            {
                crystal=shape.Part(key+".Core");
                tip=shape.Part(key+".Cast");
                if(!it.Cursed)Rarity(art,shape,it.weapon.rarity);
            }
            if(it.kind==Kind.Soup)
            {
                radius=rules.layout.radii[it.variant];
                liquid=art.Place("meal"+it.variant,T,Vector3.up*(radius*.801f),180).transform;
            }
            if(it.kind==Kind.Potion)
            {
                liquid=art.Place("juice"+it.variant,T,Vector3.zero,180).transform;
                cork=art.Place("cork0",T,Vector3.up*.389f,180).transform;
            }
        }
        public void SetLayer(int layer,bool shadow=true)
        {
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;
            if(!shadow) foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            {r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
        }
        public void Fill(float full,Vector3 up)
        {
            if(!liquid)return;
            full=Mathf.Clamp01(full);
            liquid.gameObject.SetActive(full>.018f);
            if(item.kind==Kind.Soup)
            {
                liquid.localPosition=new Vector3(0,(.232f+.569f*full)*radius,0);
                float w=.66f+.34f*full;
                liquid.localScale=new Vector3(w,1,w);
            }
            else
            {
                float w=.43f+.57f*Mathf.Sqrt(full);
                // 'up' and the pose of the glass both use the same parent space.
                var vertical=Quaternion.Inverse(T.localRotation)*up.normalized;
                liquid.localRotation=Quaternion.FromToRotation(Vector3.up,vertical)*Quaternion.Euler(0,180,0);
                liquid.localScale=new Vector3(w,full,w);
                liquid.localPosition=Vector3.up*.13f-vertical*(.112f+.018f*full);
            }
        }
        public static void Rarity(ArtBank art,GameObject shape,int rarity)
        {
            foreach(var r in shape.GetComponentsInChildren<Renderer>(true))
            {
                var m=r.sharedMaterials;
                for(int i=0;i<m.Length;i++)
                {
                    if(m[i].name.StartsWith("Base.Gem"))m[i]=art.Mat("Base.Gem"+rarity);
                    if(m[i].name.StartsWith("Base.Rim"))m[i]=art.Mat("Base.Rim"+rarity);
                }
                r.sharedMaterials=m;
            }
        }
        public void Remove(){if(root)Object.Destroy(root);}
    }

    public sealed partial class WorldView
    {
        readonly Dictionary<int,ItemView> dropped=new Dictionary<int, ItemView>();
        readonly List<int> obsolete=new List<int>();
        public ItemView Item(Item item,Transform anchor) => new ItemView(art,rules,item,anchor);
        public static Quaternion LieFlat(Quaternion around) => around*Quaternion.Euler(0,0,-90);
        void DropFrame()
        {
            if(!app.Ready)return;
            obsolete.Clear();
            foreach(var id in dropped.Keys)if(app.Sim.FindDrop(id)==null)obsolete.Add(id);
            foreach(var id in obsolete) {dropped[id].Remove();dropped.Remove(id);}
            foreach(var d in app.Sim.Drops)
            {
                Item it=d.item;
                if(!dropped.TryGetValue(it.id,out var piece)) dropped[it.id]=piece=Item(it,room.transform);
                Quaternion rot=Quaternion.Euler(0,d.yaw,0);
                Vector3 shift=Vector3.up*(it.kind==Kind.Soul?0:app.Sim.ItemHeight(it));
                if(it.Staff)
                {
                    rot=LieFlat(rot);
                    shift=rot*(Vector3.up*.48f)+Vector3.up*(it.weapon.school==School.Poison?-.04f:.012f);
                }
                if(!d.resting)rot*=Quaternion.Euler(0,0,Mathf.Sin(d.yaw*Mathf.Deg2Rad)*43);
                if(it.kind==Kind.Soul)shift.y-=.11f+.045f*Mathf.Sin(elapsed*3.1f);
                piece.T.SetPositionAndRotation(d.p.U()-shift,rot);
                DropGlow(d,piece);
            }
        }
        partial void DropGlow(Drop drop,ItemView piece);

        readonly Dictionary<(int,string),Material> dyes=new Dictionary<(int,string), Material>();
        Material Dye(Material source,int team,int skin)
        {
            string key=source.name;
            bool cloth=key=="Amber" || key=="Canvas" || key.EndsWith("_Amber") || key.EndsWith("_Canvas");
            bool accent=key=="Team" || key=="Aqua" || key=="Tint" || key=="Deep";
            if(!accent && !cloth)return source;
            if(cloth && skin==0)return art.Mat(key);
            var id=(team*10+skin,key);
            if(dyes.TryGetValue(id,out var old))return old;
            var mat=new Material(source){name=source.name};
            if(accent)
            {
                Color c=ConvertSpace.Hex(rules.player.teams[team]);
                if(key=="Deep")c*=.46f;
                if(key=="Tint")c=Color.Lerp(c,Color.white,.52f);
                c.a=1;
                mat.SetColor("_BaseColor",c);
                if(mat.HasProperty("_EmissionColor"))mat.SetColor("_EmissionColor",c.linear*(key=="Deep"?.13f:.59f));
            }
            else
            {
                mat.SetTexture("_BaseMap",art.Mat(skin switch {
                    1=>"Base.Jade",2=>"Base.SteelBlue",3=>"Base.Purple",_=>"Base.Velvet" }).GetTexture("_BaseMap"));
                if(key.Contains("Canvas"))mat.SetColor("_BaseColor",new Color(.82f,.81f,.81f));
            }
            dyes[id]=mat;
            return mat;
        }
        public void Dress(GameObject obj,int team,int skin)
        {
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                if(r is LineRenderer || r is TrailRenderer) continue;
                var list=r.sharedMaterials;
                for(int i=0;i<list.Length;i++)if(list[i])list[i]=Dye(list[i],team,skin);
                r.sharedMaterials=list;
            }
        }
        void DisposeDyes()
        {
            foreach(var mat in dyes.Values)if(mat)Object.Destroy(mat);
            dyes.Clear();
        }
    }
}
