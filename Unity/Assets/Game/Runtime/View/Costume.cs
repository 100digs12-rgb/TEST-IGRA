using System;
using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Geometry is modelled in a T pose. All costumes share one locomotion and contact rig.
    sealed class Costume
    {
        readonly GameObject costume;
        public readonly int type,team;
        readonly List<Transform> anchors=new List<Transform>();
        readonly Transform[] eyes=new Transform[2];
        readonly CostumeHand[] fingers=new CostumeHand[2];
        readonly List<Detail> movers=new();
        readonly Renderer screen;
        readonly MaterialPropertyBlock display;
        sealed class Detail
        {
            readonly Transform pivot;
            readonly Quaternion rest;
            readonly float swing,delay,side;
            readonly bool ear;
            Vector3 offset,velocity;
            public Detail(Transform tip,string name)
            {
                pivot=tip;rest=tip.localRotation;
                ear=name.Contains("Ear");
                side=name.EndsWith("R")?-1:1;
                (swing,delay)=name switch {
                    "Hip.Tail"=>(2.03f,.166f),"Hip.Pouch"=>(.62f,.099f),"Chest.Tie"=>(1.38f,.123f),
                    "Chest.Cape"=>(1.03f,.179f),"Head.Whip"=>(1.21f,.065f),"Head.Curl"=>(.98f,.125f),
                    _=>(1.28f,.086f)};
            }
            public void Step(float t,float bob,Vector2 force,float dt)
            {
                if(dt<=0)return;
                float slow=t*3-side*delay*11;
                var travel=new Vector3(Sin(slow)*2+bob*8+force.y*.88f,
                    Cos(1.34f*slow)*2+force.x*.56f,(Sin(slow*.86f)*4+bob*3+force.x*.65f));
                if(ear)travel=new Vector3(travel.x*.48f,side*(3.2f*Sin(slow*.61f)+travel.x),travel.z*.44f);
                offset=Vector3.SmoothDamp(offset,travel*swing,ref velocity,delay,440,dt);
                pivot.localRotation=rest*Quaternion.Euler(Vector3.ClampMagnitude(offset,31));
            }
        }
        readonly Vector3[] gaze=new Vector3[2];
        readonly Transform jaw;
        public readonly Transform pouch;
        readonly Vector3 smile,smileSize;
        readonly struct Sleeve
        {
            public readonly Transform part,from,to;
            public readonly float span;
            public Sleeve(Transform anchor,Transform baseJoint,Transform end,float distance)
            {part=anchor;from=baseJoint;to=end;span=distance;}
        }
        readonly List<Sleeve> segments=new List<Sleeve>();
        public Costume(WorldView view,ArtBank art,GameObject skeleton,int k,int colour)
        {
            type=k;team=colour;
            string name="Skin"+k;
            costume=art.Place(name,skeleton.transform,Vector3.zero);
            view.Trim(costume,colour);
            Transform Find(string pivot)=>costume.Part(name+"."+pivot);
            Transform[] bones=skeleton.GetComponentsInChildren<Transform>(true);
            Transform Bone(string id)=>Array.Find(bones,b=>b.name==id);
            Transform Link(string pivot,Quaternion local)
            {
                var joint=Bone(pivot);
                var part=Find(pivot);
                if(!part || !joint)throw new InvalidOperationException(name+" / "+pivot);
                part.SetParent(joint,false);
                part.localPosition=Vector3.zero;part.localRotation=local;
                anchors.Add(part);
                return part;
            }
            jaw=Find("Head.Smile");smile=jaw.localPosition;smileSize=jaw.localScale;
            pouch=Find("Hip.Pouch");
            foreach(string label in new[]{"Hip.Tail","Hip.Pouch","Chest.Tie","Chest.Cape","Head.Whip","Head.Curl","Head.EarL","Head.EarR"})
            {
                var tip=Find(label);
                if(tip)movers.Add(new Detail(tip,label));
            }
            if(k==2 && Find("Head.Panel") is Transform panel && panel && view.Terminal)
            {
                screen=panel.GetComponentInChildren<MeshRenderer>();
                screen.sharedMaterial=view.Terminal;
                display=new MaterialPropertyBlock();
                jaw.gameObject.SetActive(false);
            }
            for(int i=0;i<2;i++)
            {
                string suffix=i==0?"L":"R";
                eyes[i]=Find("Head.Eye"+suffix);gaze[i]=eyes[i].localPosition;
                if(screen)eyes[i].gameObject.SetActive(false);
                var turn=Quaternion.LookRotation(i==0?Vector3.left:Vector3.right,Vector3.forward);
                var upper="Arm"+suffix;var elbow="Sleeve"+suffix;var hand="Hand"+suffix;
                segments.Add(new Sleeve(Link(upper,turn),Bone(upper),Bone(elbow),.191f));
                segments.Add(new Sleeve(Link(elbow,turn),Bone(elbow),Bone(hand),.182f));
                fingers[i]=new CostumeHand(Link(hand,turn),name,suffix);
                var feet=Quaternion.LookRotation(Vector3.down,Vector3.forward);
                foreach(var joint in new[]{"Thigh","Shin","Boot"})Link(joint+suffix,feet);
            }
            Link("Chest",Quaternion.identity);
            Link("Hip",Quaternion.identity);
            Link("Head",Quaternion.identity);
        }
        public void Remove()
        {
            foreach(var part in anchors)if(part){part.gameObject.SetActive(false);Object.Destroy(part.gameObject);}
            if(costume)Object.Destroy(costume);
        }
        public void Step(Rig rig,HoldPose pose,PlayerState p,float t,float dt)
        {
            float blink=Sin(PI*rig.blink/.154f);
            float dx=Clamp(rig.look.x/21,-1,1),dy=Clamp(-rig.look.y/15,-1,1);
            float talk=Max(rig.speech.x,Max(rig.laugh,Max(rig.yawn,p.pose==Core.Pose.Drink?.72f:0)));
            if(screen)
            {
                display.SetVector("_Dial",new Vector4(talk,Max(rig.yawn,rig.speech.y),p.hurt*2,rig.laugh));
                display.SetVector("_Sight",new Vector4(-dx,dy,blink,t));
                screen.SetPropertyBlock(display);
            }
            for(int i=0;i<2;i++)
            {
                if(!screen)
                {
                    float follow=type==1?.013f:type==3?.016f:.021f;
                    eyes[i].localPosition=gaze[i]+new Vector3(dx*follow,0,dy*follow*.69f);
                    eyes[i].localScale=new Vector3(1,1,Max(.055f,1-.94f*blink-.47f*p.hurt-.32f*rig.laugh));
                }
                fingers[i].Close(i==0?pose.left:pose.right,.207f+.032f*Sin(t*2.7f+i*2));
            }
            foreach(var span in segments)
            {
                float extension=Vector3.Distance(span.from.position,span.to.position)/Max(.001f,span.from.lossyScale.x*span.span);
                span.part.localScale=new Vector3(Clamp(extension,.93f,1.269f),1,1);
            }
            float round=Max(rig.speech.y,rig.yawn)*talk;
            if(type==4)jaw.localRotation=Quaternion.Euler(17*talk+3*round,0,0);
            else if(type==1)
            {
                jaw.localPosition=smile-Vector3.forward*(talk*.029f);
                jaw.localScale=Vector3.Scale(smileSize,new Vector3(1-.18f*round,1,1+.32f*talk));
            }
            else if(!screen)
                jaw.localScale=Vector3.Scale(smileSize,new Vector3(1-.5f*round,1,1+1.42f*talk));
            float bob=Sin(p.stride*2*PI)*p.motion;
            foreach(var d in movers)d.Step(t,bob,rig.swing,dt);
        }
    }

    public sealed partial class WorldView
    {
        Material terminal;
        internal Material Terminal
        {
            get
            {
                if(!terminal && Resources.Load<Shader>("Look/Display") is Shader shader && shader.isSupported)
                    terminal=new Material(shader){name="Лицо • ЭЛТ"};
                return terminal;
            }
        }
        Material Band(int team)
        {
            var id=(team,"crew");
            if(dyes.TryGetValue(id,out var cached))return cached;
            var c=ConvertSpace.Hex(rules.player.teams[team]);
            var m=new Material(art.Painted("Base.Pine")){name="Crew"};
            m.SetTexture("_BaseMap",art.Painted("Base.Linen").GetTexture("_BaseMap"));
            m.SetColor("_BaseColor",c);
            if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",c.linear*.36f);
            m.EnableKeyword("_EMISSION");
            dyes[id]=m;
            return m;
        }
        public void Trim(GameObject suit,int team)
        {
            Material band=Band(team);
            foreach(var r in suit.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials=r.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                    if(materials[i].name=="Base.Pine")materials[i]=band;
                r.sharedMaterials=materials;
            }
        }
        public Material GloveColor(Material original,int team,int skin,bool sleeve)
        {
            string key=original.name;
            if(key=="Base.Jade" || key=="Base.Teal")return Band(team);
            if(skin==0)return original;
            string surface=null;
            bool cloth=key=="Base.Honey" || key=="Base.Squash";
            bool seam=key=="Base.Chain" || key=="Base.Belt" || key=="Base.Oak";
            if(sleeve)
            {
                if(cloth)surface=skin switch {1=>"Jade",2=>"Brew",3=>"VioletWood",_=>"Gilt"};
                if(seam && skin==3)surface="Gilt";
                if(!seam && !cloth && skin==4)surface="Burnish";
            }
            else surface=skin switch {
                1=>seam?"Teal":"Jade",2=>seam?"Gunmetal":key=="Base.Slate"?"Brew":"Chain",
                3=>seam?"Phantom":"Sky",4=>seam?"Burnish":"Gilt",_=>null};
            return surface==null?original:art.Painted("Base."+surface);
        }
        partial void DressPortrait(GameObject model,int skin,int team)
        {
            if(skin==0)DrawSmile(model.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            if(skin<=0 || !art.Contains("Skin"+skin))return;
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))r.enabled=false;
            new Costume(this,art,model,skin,team);
        }
        partial void Outfit(PlayerState p,Rig rig)
        {
            int k=p.record.skin;
            if(rig.skin==k && (k==0 || rig.suit?.team==p.record.team))return;
            rig.skin=k;
            rig.suit?.Remove();rig.suit=null;
            bool equipped=k!=0 && art.Contains("Skin"+k);
            foreach(var mesh in rig.original)if(mesh)mesh.enabled=!equipped;
            if(equipped)rig.suit=new Costume(this,art,rig.model,k,p.record.team);
        }
        void CostumeFrame(Rig rig,PlayerState body,HoldPose pose,float dt)
        {
            if(rig.suit==null)return;
            rig.suit.Step(rig,pose,body,elapsed,dt);
            if(body.record.skin==4 && Chance(app.Config.particles*.96f,dt))
            {
                var pos=rig.suit.pouch.position.Sim();
                ThrowShell("coin0",pos,new V(Random(-.237f,.237f),.27f,Random(-.297f,.297f)),.348f,.017f,false,false);
                sparks.Add("Glow",pos.U()+Scatter(.086f),Vector3.up*.103f,.013f,.62f,.9f);
            }
        }
    }
}
