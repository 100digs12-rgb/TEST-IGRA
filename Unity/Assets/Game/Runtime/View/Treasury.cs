using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class Casket
        {
            public Puppet actor;
            public Transform contact;
            public Light luster;
            public int type=-1;
        }
        readonly List<Casket> hoard=new List<Casket>();
        partial void CreatePrizes()
        {
            foreach(var c in app.Sim.Raid.boxes)
            {
                var obj=art.Place("Prize",room.transform,c.p.U(),c.yaw);
                var a=new Puppet(obj,2.4f);
                var light=Lamp(room.transform,c.Clasp.U(),rules.player.gems[c.rarity],.332f,1.715f);
                var contact=Contact(room.transform,c.p.U(),1.017f,.775f);
                contact.localRotation=Quaternion.Euler(0,c.yaw,0);
                hoard.Add(new Casket{actor=a,luster=light,contact=contact});
            }
            FramePrizes(0);
        }
        partial void ClearPrizes()=>hoard.Clear();
        partial void FramePrizes(float dt)
        {
            foreach(var c in app.Sim.Raid.boxes)
            {
                if(c.id>=hoard.Count)continue;
                Casket prop=hoard[c.id];
                var a=prop.actor;
                var r=rules.test;
                float age=c.Open?(world.tick-c.opened)*rules.Dt:0;
                bool trick=c.result==Prize.Trick;
                bool hidden=age>=(trick?r.biteSeconds+.53f:r.vortexSeconds);
                float distance=(c.p-(PointOfView??me).p).Sqr;
                bool active=!hidden && distance<26*26;
                if(active!=a.go.activeSelf){a.go.SetActive(active);prop.contact.gameObject.SetActive(active);}
                prop.luster.enabled=active && distance<13*13;
                if(!active)continue;
                if(prop.type!=c.rarity)
                {
                    a.Replace("Base.Rim"+(prop.type<0?1:prop.type),art.Painted("Base."+jewelNames[c.rarity]));
                    prop.luster.color=ConvertSpace.Hex(rules.player.gems[c.rarity]);
                    prop.type=c.rarity;
                }
                float jump=Sin(PI*Clamp01(age/r.lidSeconds));
                float shut=trick?Ease(r.biteSeconds-.145f,r.biteSeconds,age):Ease(1.47f,1.85f,age);
                float latch=Ease(0,.29f*r.lidSeconds,age)*(1-shut);
                float lid=Ease(.165f*r.lidSeconds,r.lidSeconds,age)*(1-shut);
                float shine=Ease(r.lidSeconds-.047f,r.prizeSeconds,age)*(1-shut);
                float spin=trick?0:Clamp01((age-1.81f)/(r.vortexSeconds-1.81f));
                float vanish=trick?Ease(r.biteSeconds+.097f,r.biteSeconds+.53f,age):Ease(.13f,1,spin);
                float scale=Max(.001f,1-vanish);
                var center=c.p.U();
                if(trick)
                {
                    float strike=Ease(r.biteSeconds-.203f,r.biteSeconds,age)*(1-Ease(r.biteSeconds,r.biteSeconds+.29f,age));
                    var player=world.Player(c.opener);
                    if(player!=null)center+=Vector3.ClampMagnitude(player.p.U()-center,1.5f)*(.61f*strike);
                    center+=Vector3.up*(.397f*strike+.611f*Sin(PI*Clamp01((age-r.biteSeconds)/.53f)));
                }
                float jolt=c.miss<=0?0:1-Ease(0,.27f,(world.tick-c.miss)*rules.Dt);
                float stone=c.press<=0?0:1-Ease(0,.23f,(world.tick-c.press)*rules.Dt);
                float tumble=1440*spin*spin;
                var roll=Quaternion.Euler(trick?shut*16:spin*24,c.yaw+tumble,Sin(age*22)*spin*20+jolt*Sin(elapsed*62)*5);
                center+=Vector3.up*(jump*.115f+.2f*Sin(PI*spin));
                a.root.SetPositionAndRotation(center,roll);
                a.root.localScale=Vector3.one*scale;
                a["Cover"].Rotate(-lid*106-jump*7);
                // The lock rotates around its brass pin. The lid starts after the catch has cleared.
                a["Clasp"].Rotate(-112*latch-12*stone,0,2.1f*stone*Sin(elapsed*48));
                a["Shine"].Size(.001f+shine*.938f);
                a["Shine"].Move(Vector3.up*((.262f+.037f*Sin(7*age))*shine));
                a["Shine"].Rotate(8*Sin(age*7),age*221,5*Cos(age*11));
                // Revolve on the lower corner when a failed input rocks the chest.
                if(jolt>0 || spin>0 || trick)
                {
                    float depth=c.p.y-a.soles.Lowest();
                    if(depth>0)
                    {
                        center+=Vector3.up*depth;
                        a.root.position=center;
                    }
                }
                prop.contact.position=new Vector3(center.x,c.p.y+.013f,center.z);
                prop.contact.localScale=new Vector3(1.051f,1,.834f)*scale;
                prop.luster.transform.position=center+Vector3.up*(.726f+shine*.51f)+c.Front.U()*(1-shine)*.667f;
                prop.luster.intensity=(.135f+.022f*Sin(elapsed*4)+1.12f*shine+.62f*stone)*scale;
                if(shine>0 && Chance(42*shine,dt))
                    sparks.Add(jewelNames[c.rarity],center+Vector3.up*.801f+Scatter(.239f),Vector3.up*Random(.28f,1.154f),
                        Random(.01f,.041f),.534f,-.21f);
                if(spin>0)
                {
                    int count=FloorToInt((age-1.81f)*120)-FloorToInt((age-dt-1.81f)*120);
                    for(int i=0;i<Min(10,count);i++)
                    {
                        var dir=Quaternion.Euler(0,tumble+(i+FloorToInt(age*120))*90,0)*Vector3.forward;
                        var pos=center+dir*scale*.72f+Vector3.up*Random(.09f,.58f);
                        sparks.Add((i&1)==1?"Star":jewelNames[c.rarity],pos,
                            Vector3.Cross(Vector3.up,dir)*1.47f-dir*1.05f,.018f,.274f,1.63f,2);
                    }
                }
            }
        }

        partial void EncounterEffect(Pulse cue)
        {
            if(!Factory)return;
            var at=cue.origin.U();
            bool near=(cue.origin-me.p).Sqr<64;
            switch(cue.name)
            {
                case "unlatch":Burst("Star",at,6,.45f,.017f,.4f,1,.6f);break;
                case "clang":Burst("Ember",at,12,.76f,.021f,.34f,1.56f,.6f);break;
                case "coffer":Burst("Smoke",at,13,.83f,.038f,.44f,-.64f,.45f);break;
                case "prize":case "outfit":
                    Burst("Star",at,16,.91f,.025f,.883f,1.4f,1.27f);
                    Burst("Neon",at,9,.84f,.021f,.853f,-.41f,1.06f);break;
                case "lottery":case "doubloons":
                    if(!near)break;
                    int count=cue.name=="lottery"?41:9;
                    for(int i=0;i<count;i++)
                        ThrowShell("coin0",cue.origin+Scatter(.148f).Sim(),new V(Random(-1.35f,1.35f),Random(2,5.51f),Random(-1.35f,1.35f)),.97f,.046f);
                    Burst("Star",at,count+9,1.714f,.02f,1.53f,6,2.67f);break;
                case "confetti":
                    for(int k=0;k<5;k++)Burst(auraNames[k],at,19,1.894f,.03f,1.38f,4,2.17f);
                    break;
                case "snap":
                    Burst("Smoke",at+Vector3.up*.5f,18,1.76f,.067f,.54f,-.15f,.64f);
                    if(cue.actor==me.Id)Shake(.4f);break;
                case "drumHit":case "clap":
                    if(near)Shake(cue.strength>.9f?.24f:.12f);
                    Burst("Smoke",at+Vector3.up*(cue.name=="clap"?1.24f:.11f),12,1.21f,.064f,.444f,-.46f,.28f);
                    break;
                case "skid":case "jester":case "pounce":
                    Burst("Smoke",at+Vector3.up*.07f,7,.54f,.043f,.35f,-.34f,.23f);break;
                case "release":Burst("Star",at,14,1.412f,.024f,.372f,4,.86f);break;
                case "rewind":Burst("Frost",at+Vector3.up*.24f,10,.5f,.024f,.96f,-.56f,.87f);break;
            }
            BeastEffect(cue);
        }
        partial void BeastEffect(Pulse cue);
    }
}
