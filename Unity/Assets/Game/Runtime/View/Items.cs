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
        public readonly Transform liquid,cork,crystal,tip,bowl,venom;
        readonly float radius;
        readonly Wisp steam;
        readonly SoulLight essence;
        float serving=1;
        readonly Transform tie,ember;
        readonly Quaternion tieRest;
        readonly Transform[] chains,beads;
        readonly Vector3[] bubbleFoot,bubbleSize;
        readonly Quaternion[] chainRest;
        Vector3 liquidUp;
        readonly Vector3 emberSize;
        Vector3 drape;
        float lastFlow=-1f;
        readonly Quaternion fluidRest;
        readonly Vector3 vesselCenter;
        public static string Key(Item it) => it.kind switch {
            Kind.Staff=>it.Cursed?"StaffStarter":"Staff"+it.weapon.school.ToString()+
                (it.weapon.school==School.Heal || it.weapon.FireStaff || it.weapon.rarity>0?it.weapon.rarity.ToString():""),
            Kind.Soup=>"bowl"+it.variant, Kind.Potion=>"empty0", Kind.Soul=>"soul0",
            Kind.Relic=>"relic"+it.variant, _=>"Toy"+it.variant};
        public ItemView(ArtBank art,Rules rules,Item it,Transform parent)
        {
            item=it;
            string key=Key(it);
            root=new GameObject(key+"-"+it.id);
            T.SetParent(parent,false);
            if(!art.Contains(key))key="soul0";
            shape=art.Place(key,T,Vector3.zero,it.weapon?.FireStaff==true?0:180);
            if(it.Staff)
            {
                crystal=shape.Part(key+".Core");
                tip=shape.Part(key+".Cast");
                if(it.Cursed)
                {
                    tie=shape.Part(key+".Tie");
                    ember=shape.Part(key+".Ember");
                    if(tie)tieRest=tie.localRotation;
                    if(ember)emberSize=ember.localScale;
                }
                bool icicles=it.weapon.school==School.Frost && it.weapon.rarity==2;
                bool pendant=it.weapon.school==School.Poison;
                if(icicles || pendant || it.weapon.school==School.Heal && it.weapon.rarity==3)
                {
                    chains=new Transform[icicles?4:pendant?1:2];chainRest=new Quaternion[chains.Length];
                    for(int i=0;i<chains.Length;i++)
                    {
                        var drop=shape.Part(key+(icicles?".Icicle":".Pendant")+i);
                        if(drop){chains[i]=drop;chainRest[i]=drop.localRotation;}
                    }
                }
                if(it.weapon.school==School.Poison)
                {
                    venom=shape.Part(key+".Venom");
                    if(venom)
                    {
                        fluidRest=venom.localRotation;vesselCenter=venom.localPosition;
                        beads=new Transform[4];bubbleFoot=new Vector3[4];bubbleSize=new Vector3[4];
                        for(int i=0;i<beads.Length;i++)
                        {
                            var bubble=shape.Part(key+".Bead"+i);
                            if(!bubble)continue;
                            beads[i]=bubble;
                            bubbleFoot[i]=bubble.localPosition-vesselCenter;
                            bubbleSize[i]=bubble.localScale;
                        }
                    }
                }
                if(it.weapon.FireStaff)bowl=shape.Part(key+".Bowl");
                else if(!it.Cursed)Rarity(art,shape,it.weapon.rarity);
            }
            if(it.kind==Kind.Soul)essence=new SoulLight(shape);
            if(it.kind==Kind.Soup)
            {
                radius=rules.layout.radii[it.variant];
                liquid=art.Place("meal"+it.variant,T,Vector3.up*(radius*.801f),180).transform;
                if(it.variant==2)
                {
                    steam=new Wisp(art.Place("spirit0",T,Vector3.zero));
                    steam.root.gameObject.SetActive(false);
                }
            }
            if(it.kind==Kind.Potion)
            {
                liquid=art.Place("juice"+it.variant,T,Vector3.zero,180).transform;
                cork=art.Place("cork0",T,Vector3.up*.389f,180).transform;
            }
        }
        public void Swirl(float time)
        {
            essence?.Pulse(time);
            steam?.Steam(time+.827f*item.id,Vector3.up*(radius*.974f),.68f*serving,180);
            if(!tie&&!venom&&chains==null)return;
            float phase=time*4.3f+item.id;
            if(chains!=null)
            {
                float step=time-lastFlow;
                var gravity=Quaternion.RotateTowards(Quaternion.identity,
                    Quaternion.FromToRotation(-T.up,Vector3.down),venom?9:34);
                for(int i=0;i<chains.Length;i++)
                {
                    var drop=chains[i];
                    if(!drop)continue;
                    float side=(i==0 || i==3)?1.05f:.89f;
                    var sway=Quaternion.AngleAxis(2.4f*Mathf.Sin(phase*side+i*1.76f),T.forward)*
                        Quaternion.AngleAxis(3.2f*Mathf.Cos(phase*side*.885f+i),T.right);
                    Quaternion rest=drop.parent.rotation*chainRest[i];
                    var goal=gravity*sway*rest;
                    drop.rotation=step<0 || step>.16f?goal:Quaternion.RotateTowards(rest,
                        Quaternion.Slerp(drop.rotation,goal,1-Mathf.Exp(-step*17f)),39);
                }
                if(!venom){lastFlow=time;return;}
            }
            if(tie)
            {
                // A short strip of cloth follows the outside of the binding under rotation.
                float dt=time-lastFlow;
                var down=-T.up;
                var hang=(down+Vector3.down*.25f).normalized;
                drape=lastFlow<0||dt<0||dt>.2f?hang:Vector3.Slerp(drape,hang,1-Mathf.Exp(-16*dt));
                lastFlow=time;
                var swing=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(down,drape),19);
                var flutter=Quaternion.AngleAxis(3f*Mathf.Sin(phase*.82f),T.right);
                tie.rotation=swing*flutter*tie.parent.rotation*tieRest;
                if(ember)
                {
                    float flicker=Mathf.Sin(phase*3.1f)*.024f+Mathf.Sin(phase*1.6f)*.032f;
                    ember.localScale=emberSize*(.975f+flicker-.27f*Mathf.Pow(.5f+.5f*Mathf.Cos(phase*.58f),19));
                }
                return;
            }
            // The liquid is concentric with the bulb. Its free surface lags
            // the rod under acceleration and slowly finds the horizontal.
            float elapsed=time-lastFlow;
            lastFlow=time;
            var up=venom.parent.InverseTransformDirection(T.up);
            var tilt=venom.parent.InverseTransformDirection(Vector3.up);
            liquidUp=elapsed<0 || elapsed>.16f || liquidUp.sqrMagnitude<.0001f
                ?tilt:Vector3.Slerp(liquidUp,tilt,1-Mathf.Exp(-elapsed*9));
            var balance=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(up,liquidUp),39);
            var ripple=Quaternion.AngleAxis(1.28f*Mathf.Sin(phase),venom.parent.InverseTransformDirection(T.right))*
                Quaternion.AngleAxis(1.48f*Mathf.Cos(phase*.74f),venom.parent.InverseTransformDirection(T.forward));
            venom.localRotation=balance*ripple*fluidRest;
            var meter=venom.parent.InverseTransformVector(T.TransformVector(Vector3.up));
            venom.localPosition=vesselCenter+meter*(.0013f*Mathf.Sin(phase*.9f));
            var slosh=balance*ripple;
            for(int i=0;i<beads.Length;i++)
            {
                if(!beads[i])continue;
                float age=Mathf.Repeat(time*(.638f+.134f*i)+.252f*i+item.id*.52f,1);
                var radius=bubbleFoot[i]*(1+.076f*Mathf.Sin(phase+.85f*i));
                beads[i].localPosition=venom.localPosition+slosh*(radius+meter*(.012f+.069f*age));
                float pop=Mathf.SmoothStep(0,1,7*age)*Mathf.SmoothStep(0,1,6*(1-age));
                beads[i].localScale=bubbleSize[i]*(.005f+.98f*pop);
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
                serving=full;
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
                    if(m[i].name.StartsWith("Base.Gem"))m[i]=art.Painted("Base.Gem"+rarity);
                    if(m[i].name.StartsWith("Base.Rim"))m[i]=art.Painted("Base.Rim"+rarity);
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
        public ItemView Item(Item item,Transform anchor) => WithFire(new ItemView(art,rules,item,anchor));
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
                var rot=d.axis.Sqr>.9f && d.ahead.Sqr>.9f ? Quaternion.LookRotation(d.ahead.U(),d.axis.U()) :
                    it.Staff?LieFlat(Quaternion.Euler(0,d.yaw,0)):Quaternion.Euler(0,d.yaw,0);
                Vector3 shift=rot*Vector3.up*Simulation.ItemPivot(it);
                piece.T.SetPositionAndRotation(d.p.U()-shift,rot);
                if(piece.bowl)piece.bowl.rotation=Quaternion.FromToRotation(Vector3.up,Vector3.up-d.velocity.U()*.053f);
                piece.Swirl(elapsed);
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
            if(cloth && skin==0)return art.Painted(key);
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
                mat.SetTexture("_BaseMap",art.Painted(skin switch {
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
