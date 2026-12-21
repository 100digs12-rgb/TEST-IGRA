using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Abyss.Core;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class Debris
        {
            public GameObject go;
            public V position,velocity;
            public Quaternion rot;
            public float remaining,gravity;
            public bool glass,collides;
            public float radius;
        }

        Flecks sparks;
        readonly List<Debris> debris=new List<Debris>();
        readonly Dictionary<int,Transform> contacts=new Dictionary<int, Transform>();
        Dice effects=new Dice(41278);
        Material contactMat;
        Texture2D penumbra;
        Mesh footPlane;
        float chamberDust,hearthTimer;
        float motionShake;
        float Random(float low,float high) => effects.Range(low,high);
        Vector3 Scatter(float radius) => new Vector3(Random(-radius,radius),Random(-radius,radius),Random(-radius,radius));
        bool Chance(float rate,float dt)=>dt>0 && effects.Unit()<dt*rate;
        public void Shake(float v){motionShake=Max(motionShake,v);}
        public void Burst(string surface,Vector3 where,int count,float speed=1,float size=.022f,float lifetime=.56f,float gravity=2,float height=.6f)
        {
            int amount=Max(1,RoundToInt(count*(.44f+.34f*app.Config.particles)));
            for(int j=0;j<amount;j++)
                sparks.Add(surface,where+Scatter(size),Scatter(speed)+Vector3.up*height,
                    size*Random(.52f,1.3f),Random(.62f,1.17f)*lifetime,gravity,Random(.76f,2.4f));
        }

        Brushwork stroke;
        Plumes dust;
        Figures cameos;
        partial void InitVisuals()
        {
            LoadFire();
            sparks=new Flecks(environment.transform,art);
            stroke=new Brushwork(environment.transform);
            dust=new Plumes(environment.transform);
            cameos=new Figures(environment.transform);
            InitThreads();
            footPlane=new Mesh{name="Пятно опоры",
                vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)},
                uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)},
                triangles=new[]{0,1,2,2,3,0}};
            footPlane.RecalculateNormals();
            penumbra=new Texture2D(64,64,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[64*64];
            for(int i=0;i<colors.Length;i++)
            {
                float dx=(i%64-31.5f)/31.5f,dz=(i/64-31.5f)/31.5f;
                float a=Clamp01(1-dx*dx-dz*dz);
                colors[i]=new Color32(9,4,19,(byte)(185*a*a));
            }
            penumbra.SetPixels32(colors);penumbra.Apply(true,true);
            contactMat=new Material(art.Mat("Base.Smoke"));
            contactMat.SetTexture("_BaseMap",penumbra);
            contactMat.SetColor("_BaseColor",Color.white);
            contactMat.SetFloat("_Smoothness",0);
            contactMat.SetFloat("_SpecularHighlights",0);
            InitExtras();
        }
        partial void InitExtras();
        Transform Contact(Transform parent,Vector3 ground,float w,float d)
        {
            var obj=new GameObject("Опора");
            obj.transform.SetParent(parent,false);obj.transform.position=ground+Vector3.up*.013f;
            obj.transform.localScale=new Vector3(w,1,d);
            obj.AddComponent<MeshFilter>().sharedMesh=footPlane;
            var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=contactMat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            return obj.transform;
        }
        void Footing(int id,V p,float w,float d,bool visible)
        {
            if(!contacts.TryGetValue(id,out var t))
                contacts[id]=t=Contact(room.transform,p.U(),w,d);
            if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
            if(!visible)return;
            var h=app.Sim.map.FloorAt(p,.04f);
            var position=p.WithY(h+.027f);
            t.position=position.U();
            float k=1/(1+Max(0,p.y-h)*.66f);
            t.localScale=new Vector3(w*k,1,d*k);
        }
        void ThrowShell(string id,V at,V speed,float lifespan,float radius,bool glass=false,bool collides=true)
        {
            if(!room || debris.Count>60)return;
            var go=art.Place(id,room.transform,at.U());
            var d=new Debris{go=go,position=at,velocity=speed,gravity=Simulation.ShellGravity,remaining=lifespan,radius=radius,glass=glass,collides=collides};
            d.rot=Quaternion.Euler(14,Random(-130,130),-42);
            debris.Add(d);
        }
        void DebrisFrame(float dt)
        {
            for(int i=debris.Count-1;i>=0;i--)
            {
                var d=debris[i];
                d.remaining-=dt;
                V delta=(d.velocity-V.Up*(.5f*d.gravity*dt))*dt;
                d.velocity.y-=dt*d.gravity;
                var old=d.position;d.position+=delta;
                float hit=d.collides?app.Sim.map.Ray(old,delta.Unit,delta.Length,null,null,d.radius):delta.Length;
                if(hit<delta.Length)d.position=old+delta.Unit*hit;
                if(d.remaining<=0 || d.collides && (hit<delta.Length || d.position.y<=app.Sim.map.FloorAt(d.position,d.radius)+d.radius))
                {
                    Object.Destroy(d.go);debris.RemoveAt(i);continue;
                }
                d.rot*=Quaternion.Euler(550*dt,89*dt,-187*dt);
                d.go.transform.SetPositionAndRotation(d.position.U()-d.rot*Vector3.up*(d.glass?.156f:0),d.rot);
            }
        }
        partial void Effect(Pulse cue)
        {
            if(!Loaded)return;
            var p=world?.Player(cue.actor);
            Vector3 at=cue.origin.U();
            switch(cue.name)
            {
                case "cork":
                    ThrowShell("cork0",cue.origin,cue.end,.82f,.027f);
                    break;
                case "discard":
                    ThrowShell("empty0",cue.origin,cue.end,1.91f,Simulation.ShellWidth,true);
                    break;
                case "glass":
                    Burst("Glass",at,16,1.76f,.032f,.53f,6,1.25f);
                    Burst("Sky",at,7,1.21f,.014f,.4f,4,1.1f);
                    break;
                case "upgrade":
                    Burst("Liquid"+cue.number,at,23,1.14f,.02f,.55f,7,1);
                    Burst("Star",at,5,.45f,.012f,.51f,-.1f,.15f);
                    break;
                case "heal":
                    Burst("Leaf",at,11,.33f,.027f,.74f,-.45f,.76f);break;
                case "death":
                    Burst("Phantom",at+Vector3.up,32,.84f,.041f,1.13f,-.6f,.46f);break;
                case "hurt":
                    if(p==me)Shake(.41f);break;
                case "land":
                    if(p==me)Shake(.117f);
                    if(p!=me||!FirstPerson)Burst("Smoke",at,4,.27f,.04f,.32f,-.56f,.22f);
                    break;
            }
            HomeEffect(cue);
            AdditionalEffect(cue);
        }
        partial void AdditionalEffect(Pulse cue);
        partial void DropGlow(Drop drop,ItemView piece)
        {
            var it=drop.item;
            if(it.kind==Kind.Toy)ToySmoke(drop.p.U(),app.Frame);
            if(it.Staff && !it.Cursed && piece.crystal && Chance(1.7f+it.weapon.rarity*3,app.Frame))
                sparks.Add("Rim"+it.weapon.rarity,piece.crystal.position+Scatter(.061f),Vector3.up*Random(.16f,.372f),.009f,.61f,-.34f,1.52f);
        }
        void Aura(Equipment gear,float dt,float scale)
        {
            if(gear?.piece==null || !gear.piece.root || !gear.piece.root.activeInHierarchy)return;
            var it=gear.piece.item;
            if(it.kind==Kind.Toy)ToySmoke(gear.piece.T.TransformPoint(0,.35f,0),dt,scale);
            if(it.Staff)
            {
                if(it.Cursed||!gear.piece.crystal || it.weapon.rarity==0) return;
                int rarity=it.weapon.rarity;
                if(Chance(rarity*(.65f+.45f*app.Config.particles)*3.1f,dt))
                {
                    var c=effects.Roll(3)>0?gear.piece.crystal:gear.piece.tip;
                    var location=c.position+Scatter(.067f)*scale;
                    sparks.Add("Rim"+rarity,location,Vector3.up*Random(.131f,.247f)*scale,.008f*scale,.52f,-.16f*scale,2.1f);
                }
            }
            else if(it.kind==Kind.Soup && gear.pose.fill>.78f && Chance(4,dt))
            {
                sparks.Add("Mist",gear.piece.liquid.position+Scatter(.059f)*scale,Vector3.up*.108f*scale,.013f*scale,.48f,-.23f*scale,2);
            }
            else if(gear.pose.stream && Chance(31,dt))
            {
                var from=gear.piece.T.parent.TransformPoint(gear.pose.aim);
                sparks.Add("Liquid"+it.variant,from,Scatter(.44f)*scale,.009f*scale,.31f,1.72f*scale);
            }
        }
        partial void EffectsFrame(float dt)
        {
            DebrisFrame(dt);
            motionShake=Max(0,motionShake-dt*1.72f);
            Aura(hands,dt,CameraScale);
            foreach(var pair in rigs)Aura(pair.Value.gear,dt,1);
            foreach(var p in world.players)
                Footing(p.Id,p.p,.62f,.44f,p.connected&&p.Alive&&!p.Seated && (p!=PointOfView||!FirstPerson));
            foreach(var pair in contacts)
                if(pair.Key>0 && world.Player(pair.Key)==null && pair.Value.gameObject.activeSelf)pair.Value.gameObject.SetActive(false);
            if(!Factory)
            {
                chamberDust-=dt;hearthTimer-=dt;
                if(chamberDust<=0 && app.Config.particles>0)
                {
                    chamberDust=.12f/app.Config.particles;
                    var around=eye.transform.position+eye.transform.forward*Random(1.9f,5.3f)+Scatter(2.2f);
                    sparks.Add("Mist",around,new Vector3(.026f,-.115f,.035f),.006f,Random(2,5),0);
                }
                if(hearthTimer<=0 && app.Config.particles>0 && (eye.transform.position-hearthPosition).sqrMagnitude<114)
                {
                    hearthTimer=Random(.039f,.114f)/app.Config.particles;
                    float x=Random(-.691f,.691f);
                    var c=layout.At("Hearth",x,Random(-.549f,-.239f),Random(.531f,.844f)).U();
                    float lift=Random(.572f,1.094f);
                    var wind=new Vector3(.143f*Mathf.Sin(3.21f*elapsed)-.136f*x,lift,-.137f);
                    sparks.Add(effects.Roll(3)==1?"Flame":"Glow",c,wind,Random(.009f,.023f),
                        Random(.541f,.897f)-.184f*Mathf.Abs(x),-.183f,2.1f);
                }
            }
            DrawBeams();
            grading.BeginMagic(app.Config.lighting);
            if(!Factory)HomeGlow();
            MoreEffects(dt);
            grading.EndMagic();
            cameos.Draw();
            stroke.Draw();
            dust.Draw(eye,dt);
            sparks.Tick(dt,eye.transform.position);
        }
        partial void MoreEffects(float dt);
        partial void ClearDynamic()
        {
            dust.Clear();stroke.Hide();cameos.Hide();sparks.Clear();debris.Clear();contacts.Clear();
            threads?.Hide();BeamCount=0;
            motionShake=0;
            ReturnFromCloset();
            grading.BeginMagic(0);grading.EndMagic();
            ClearRoomEffects();
        }
        partial void ClearRoomEffects();
        partial void Release()
        {
            DisposeFire();
            threads?.Release();
            left?.Release();right?.Release();
            sparks?.Dispose();
            dust?.Dispose();stroke?.Dispose();cameos?.Dispose();
            if(contactMat)Object.Destroy(contactMat);
            if(penumbra)Object.Destroy(penumbra);
            if(footPlane)Object.Destroy(footPlane);
            ReleaseOther();
        }
        partial void ReleaseOther();
    }
}
