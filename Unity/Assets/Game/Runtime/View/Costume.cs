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
        readonly Transform[] eyes=new Transform[2],movers=new Transform[5];
        readonly Transform[,] fingers=new Transform[2,5];
        readonly Quaternion[] rest=new Quaternion[5];
        readonly Vector3[] gaze=new Vector3[2];
        readonly Transform jaw;
        public readonly Transform pouch;
        readonly Vector3 smile;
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
            jaw=Find("Head.Smile");smile=jaw.localPosition;
            pouch=Find("Hip.Pouch");
            int m=0;
            foreach(string label in new[]{"Hip.Tail","Hip.Pouch","Chest.Tie","Chest.Cape","Head.Whip","Head.Curl"})
            {
                var tip=Find(label);
                if(!tip)continue;
                movers[m]=tip;rest[m++]=tip.localRotation;
            }
            for(int i=0;i<2;i++)
            {
                string suffix=i==0?"L":"R";
                eyes[i]=Find("Head.Eye"+suffix);gaze[i]=eyes[i].localPosition;
                for(int j=0;j<5;j++)fingers[i,j]=Find("Hand"+suffix+".Digit"+j);
                var turn=Quaternion.LookRotation(i==0?Vector3.left:Vector3.right,Vector3.forward);
                var upper="Arm"+suffix;var elbow="Sleeve"+suffix;var hand="Hand"+suffix;
                segments.Add(new Sleeve(Link(upper,turn),Bone(upper),Bone(elbow),.191f));
                segments.Add(new Sleeve(Link(elbow,turn),Bone(elbow),Bone(hand),.182f));
                Link(hand,turn);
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
        public void Step(Rig rig,HoldPose pose,PlayerState p,float t)
        {
            float blink=Sin(PI*rig.blink/.154f);
            float dx=Clamp(rig.look.x/21,-1,1)*.025f,dy=Clamp(-rig.look.y/15,-1,1)*.016f;
            for(int i=0;i<2;i++)
            {
                eyes[i].localPosition=gaze[i]+new Vector3(dx,0,dy);
                eyes[i].localScale=new Vector3(1,1,1-.94f*blink);
                float close=((i==0?pose.left:pose.right).visible?(i==0?pose.left:pose.right).flex:.29f);
                for(int j=0;j<5;j++)
                    fingers[i,j].localRotation=Quaternion.Euler(0,(i==0?-1:1)*((j==4?31:65)*close+6+j),0);
            }
            foreach(var span in segments)
            {
                float extension=Vector3.Distance(span.from.position,span.to.position)/Max(.001f,span.from.lossyScale.x*span.span);
                span.part.localScale=new Vector3(Clamp(extension,.93f,1.269f),1,1);
            }
            float talk=p.speaking?.52f+.41f*Sin(t*27):p.Emoting?.59f+.38f*Sin(t*15):p.pose==Core.Pose.Drink?.83f:0;
            jaw.localPosition=smile-Vector3.forward*(talk*(type==4?.036f:.018f));
            float bob=Sin(p.stride*2*PI)*p.motion;
            for(int j=0;j<movers.Length && movers[j];j++)
            {
                bool tail=movers[j].name.EndsWith("Tail");
                float mag=tail?2.36f:.91f;
                movers[j].localRotation=rest[j]*Quaternion.Euler((Sin(t*3+j)*3+bob*9+rig.swing.y*.27f)*mag,
                    (Cos(t*4+j)*3+rig.swing.x*.33f)*mag,(Sin(t*2.7f+j)*6+bob*3+rig.swing.x*.46f)*mag);
            }
        }
    }

    public sealed partial class WorldView
    {
        Material Band(int team)
        {
            var id=(team,"crew");
            if(dyes.TryGetValue(id,out var cached))return cached;
            var c=ConvertSpace.Hex(rules.player.teams[team]);
            var m=new Material(art.Mat("Base.Pine")){name="Crew"};
            m.SetTexture("_BaseMap",art.Mat("Base.Linen").GetTexture("_BaseMap"));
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
            return surface==null?original:art.Mat("Base."+surface);
        }
        partial void DressPortrait(GameObject model,int skin,int team)
        {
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
            rig.suit.Step(rig,pose,body,elapsed);
            if(body.record.skin==4 && Chance(app.Config.particles*.96f,dt))
            {
                var pos=rig.suit.pouch.position.Sim();
                ThrowShell("coin0",pos,new V(Random(-.237f,.237f),.27f,Random(-.297f,.297f)),.348f,.017f,false,false);
                sparks.Add("Glow",pos.U()+Scatter(.086f),Vector3.up*.103f,.013f,.62f,.9f);
            }
        }
    }
}
