using System;
using UnityEngine;
using UnityEngine.Rendering;
using Abyss.Core;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;
using static Abyss.HoldPose;

namespace Abyss
{
    // One stationary car. Only the scenery outside the grille travels.
    public sealed partial class WorldView
    {
        Episodes story;
        Rig seeker;
        Vector3 homeMark;
        PlayerState actor;
        readonly Item cane=new Item{id=-101,kind=Kind.Staff,variant=1,
            weapon=new WeaponInstance{school=School.Frost,rarity=1}};
        readonly Item stew=new Item{id=-102,kind=Kind.Soup,variant=0};
        Transform shade,spectre,screw;
        Puppet titleBeast;
        Light passing,backlight,softbox;
        Episode previousEpisode;
        float episodeAge;
        float motion;
        bool playingEpisode;
#if ABYSS_QA
        [NonSerialized] internal Episode? Example;
        [NonSerialized] internal float ExampleTime;
#endif
        partial void MakeTitle()
        {
            story=new Episodes(Guid.NewGuid().GetHashCode());
            previousEpisode=Episode.Rest;episodeAge=motion=0;
            Grille(1);ShaftMotion(0);Dial(.54f);
            hero.transform.position=homeMark=layout.At("Lift",-.826f,1.569f,.008f).U();
            hero.transform.rotation=Quaternion.Euler(0,20,0);
            seeker=new Rig(this,hero,art,101);
            Dress(hero,0,0);
            actor=new PlayerState{visual=cane};
            Contact(room.transform,homeMark,.635f,.334f);
            var parent=room.transform;
            shade=art.Place("Bear",parent,Vector3.zero).transform;
            shade.localScale=Vector3.one*.501f;
            foreach(var r in shade.GetComponentsInChildren<Renderer>(true))
            {
                var m=r.sharedMaterials;
                for(int i=0;i<m.Length;i++)if(m[i].name!="Base.Hex" && m[i].name!="Base.RedHot")m[i]=art.Mat("Base.Night");
                r.sharedMaterials=m;
                r.shadowCastingMode=ShadowCastingMode.Off;
            }
            titleBeast=new Puppet(shade.gameObject,6.2f);
            shade.gameObject.SetActive(false);
            spectre=art.Place("spirit0",parent,Vector3.zero,180).transform;
            spectre.localScale=Vector3.one*1.87f;
            spectre.gameObject.SetActive(false);
            screw=new GameObject("Болтик").transform;screw.SetParent(parent,false);
            var hardware=new HallMesh();
            hardware.Box("Gunmetal",new V(0,-.013f,0),new V(.034f,.096f,.034f),45);
            for(int i=0;i<3;i++)
            {
                hardware.Box("Brassy",new V(0,.039f,0),new V(.052f,.033f,.081f),60*i);
                hardware.Box("Bronze",new V(0,-.054f+i*.018f,0),new V(.046f,.008f,.046f),10*i);
            }
            hardware.Box("Soot",new V(0,.057f,0),new V(.011f,.006f,.079f));
            siteMeshes.Add(hardware.Finish(art,screw));screw.gameObject.SetActive(false);
            passing=Lamp(parent,layout.At("Lift",0,-.35f,1.87f).U(),"69c9ff",4,4.7f);
            backlight=Lamp(parent,layout.At("Lift",-.07f,.45f,1.96f).U(),"55b9ff",1.56f,3.54f);
            softbox=Lamp(parent,homeMark+new Vector3(.38f,1.68f,1.45f),"ffdaaf",1.42f,2.7f);
        }

        void StageCue(float at,string sound,float strength=1)
        {
            if(episodeAge<at && motion>=at)
                app.LocalSound(new Pulse{name=sound,origin=homeMark.Sim(),strength=strength});
        }
        partial void TitleFrame(float dt)
        {
            story.Advance(dt);
            var show=story.scene;motion=story.age;
#if ABYSS_QA
            if(app.IsQA && Example.HasValue){show=Example.Value;motion=ExampleTime;}
#endif
            if(show!=previousEpisode){episodeAge=-1;previousEpisode=show;}
            float t=motion;
            playingEpisode=show!=Episode.Rest;
            float scratch=show==Episode.Scratch?Arch(t,1.65f,2.14f,3.25f,3.81f):0;
            float yawn=show==Episode.Scratch?Arch(t,.071f,.59f,1.35f,2.27f):0;
            float broth=show==Episode.Broth?Arch(t,.08f,.728f,2.91f,3.49f):0;
            float dim=show==Episode.Shadow?Arch(t,.182f,.58f,1.84f,2.58f):0;
            float visit=show==Episode.Wisp?Arch(t,.03f,.59f,2.8f,3.31f):0;
            float slip=show==Episode.Bump?Arch(t,.18f,.483f,1.137f,1.94f):0;
            float wave=show==Episode.Greet?Arch(t,.374f,.871f,2.389f,2.953f):0;
            float surprise=show==Episode.Screw?Arch(t,.56f,.891f,2.592f,3.49f):0;
            if(show==Episode.Scratch)StageCue(.37f,"yawn",.41f);
            if(show==Episode.Bump)StageCue(.136f,"landLift",.36f);
            if(show==Episode.Wisp)StageCue(.42f,"ghost",.37f);
            if(show==Episode.Shadow)StageCue(.24f,"creak",.5f);
            if(show==Episode.Screw){StageCue(.06f,"tink",.4f);StageCue(.807f,"tink");StageCue(1.37f,"tink",.51f);}
            if(show==Episode.Broth){StageCue(.58f,"slosh",.52f);StageCue(1.57f,"swallow",.87f);}
            float jerk=show==Episode.Bump?Exp(-4.2f*Max(0,t-.17f))*Sin(30*Max(0,t-.17f)):0;
            float sway=Sin(elapsed*.89f);
            float tremble=app.Config.shake*(jerk+.006f*Sin(elapsed*19.141f));
            ShaftMotion(dt*(2.25f+.267f*Sin(elapsed*.425f)+.8f*jerk));
            Dial(.46f+.29f*Sin(elapsed*.337f)+jerk*.16f);
            passing.transform.position=layout.At("Lift",-.487f,-.351f,offset+.17f).U();
            float brightness=.83f+.087f*Cos(elapsed*2.35f);
            if(!app.Config.reduceFlash)
            {
                float v=Repeat(elapsed,16.42f);
                if(v>14.03f && v<14.17f || v>14.379f && v<14.448f)brightness*=.36f;
                if(show==Episode.Shadow && (t>.22f && t<.343f || t>2.066f && t<2.15f))brightness*=.12f;
            }
            Current(true,brightness*(1-.82f*dim));
            softbox.intensity=1.42f*(1-.81f*dim);
            passing.intensity=3.24f*(1+dim*.69f)*Sin(offset*PI/4.52f);
            backlight.intensity=1.94f*(1-.79f*dim);
            float lens=Max(61.5f,2*Atan(1.03f/eye.aspect)*Rad2Deg);
            eye.fieldOfView=lens;
            eye.transform.SetPositionAndRotation(layout.At("Lift",.121f+.024f*sway,3.769f,1.302f+.016f*Sin(elapsed*.655f)+.083f*tremble).U(),
                Quaternion.Euler(9+.208f*sway+2.35f*tremble,180+.37f*Sin(elapsed*.419f),tremble*1.948f));
            shade.gameObject.SetActive(dim>.01f);
            if(dim>0)
            {
                shade.position=layout.At("Lift",.114f,.582f,-.016f-.108f*(1-dim)).U();
                shade.rotation=Quaternion.Euler(-4,-7,3*Sin(t*2.6f));
                titleBeast.Shade(this,dim,0,0,1.42f*dim);
            }
            spectre.gameObject.SetActive(visit>0);
            if(visit>0)
            {
                float f=Clamp01(t/3.2f);
                spectre.position=layout.At("Lift",1.42f-3.21f*f,-.85f+2.37f*f,1.585f+.337f*Sin(7.5f*f)).U();
                spectre.rotation=Quaternion.Euler(-11,155-26*f,8*Cos(f*16));
                if(Chance(52*visit,dt))sparks.Add("Phantom",spectre.position+Scatter(.061f),new Vector3(.323f,.083f,-.1f),.034f,.61f,-.07f);
            }
            BoltFlight(show==Episode.Screw,t);
            float gulp=show==Episode.Broth?Arch(t,.92f,1.71f,2.11f,2.76f):0;
            float swing=slip*(Sin(4.036f*(t-.073f))*13.5f+6);
            var body=hero.transform;
            body.rotation=Quaternion.Euler(0,19.5f-3*wave+5*visit,0);
            void Bend(Transform bone,Vector3 rot)
            {
                bone.rotation=body.rotation*Quaternion.Euler(rot)*Quaternion.Inverse(body.rotation)*bone.rotation;
            }
            Bend(seeker.chest,new Vector3(8*slip-5*yawn+2*broth,5*slip,1.17f*sway+swing));
            Bend(seeker.head,new Vector3(-19*yawn-9*gulp-48*surprise+13*slip-4*dim,
                -18*Sin(elapsed*.716f)*(playingEpisode?0:1)+24*visit*Cos(3.42f*t/3.4f)-31*surprise+7*wave+9*scratch,
                12*scratch+6*wave-15*surprise-5.3f*slip));
            seeker.Expression(dt,0,slip,wave*.83f,yawn+.519f*surprise);
            seeker.frame.localPosition=Vector3.up*rules.player.body_m[3];
            seeker.frame.localRotation=Quaternion.identity;
            CupAndStaff(dt,t,broth,slip);
            FreeHand(t,scratch,yawn,wave,slip,visit);
            if(Chance(4+app.Config.particles,dt))
                sparks.Add("Glow",layout.At("Lift",Random(-1.83f,1.31f),Random(.02f,2.6f),Random(.21f,2.5f)).U(),
                    new Vector3(.021f,.037f,0),Random(.0012f,.0041f),2.18f,-.0002f);
            sparks.Tick(dt);
            episodeAge=t;
        }
        void CupAndStaff(float dt,float t,float broth,float slip)
        {
            var pose=seeker.gear.pose;
            bool eating=broth>.25f;
            actor.pose=eating?Pose.Drink:Pose.Idle;
            actor.visual=eating?stew:cane;
            actor.poseTime=eating?Arch(t,.906f,1.934f,2.153f,2.945f):0;
            pose.Build(actor,rules,false,0,0,1.77f,Vector3.zero,0);
            if(eating && t>1.92f)pose.fill=0;
            float stow=eating?1-Ease(.25f,.89f,broth):Ease(0,.25f,broth);
            Vector3 drift=new Vector3(.096f*slip,-.03f*slip+.012f*Sin(elapsed*2.51f),-.125f*slip);
            if(!eating)drift+=new Vector3(.062f,-.053f,-.038f);
            Vector3 hip=new Vector3(.286f,-.68f,.081f);
            Vector3 palm=Vector3.Lerp(pose.right.pos+drift,hip,stow);
            var start=seeker.frame.InverseTransformPoint(seeker.right.upper.position);
            var wrist=palm-pose.right.rot*Vector3.forward*.061f;
            palm+=Vector3.ClampMagnitude(wrist-start,.453f)-(wrist-start);
            float scale=1-stow*stow;
            pose.pos=palm+(pose.pos-pose.right.pos)*scale;
            pose.scale*=scale;pose.show=scale>.06f;
            pose.right.pos=palm;
            if(pose.left.visible)pose.left=default;
            seeker.gear.Display(dt);seeker.right.Solve(pose.right,seeker.frame);
        }
        void FreeHand(float t,float scratch,float yawn,float wave,float slip,float visit)
        {
            if(scratch+yawn+wave+slip+visit<=0)return;
            var l=seeker.left;
            var rest=seeker.frame.InverseTransformPoint(l.hand.position);
            var hand=new Palm(rest+new Vector3(0,0,.061f),Quaternion.identity,.2f);
            hand=Palm.Blend(hand,new Palm(new Vector3(-.052f,-.105f,.333f),Quaternion.Euler(-27,58,-17),.47f,.27f),yawn);
            hand=Palm.Blend(hand,new Palm(new Vector3(-.258f,.114f+.047f*Sin(19*t),.096f),
                Quaternion.Euler(-72,47,83+13*Sin(19*t)),.36f,.61f),scratch);
            hand=Palm.Blend(hand,new Palm(new Vector3(-.372f+.125f*Sin(11*t),.072f,.208f),
                Quaternion.Euler(-68,-16,Sin(t*11)*33+47),.09f,.19f),wave);
            hand=Palm.Blend(hand,new Palm(new Vector3(-.728f,-.086f+.22f*Sin(9*t),.136f),
                Quaternion.Euler(-11,-67,11),.18f,.17f),slip);
            hand=Palm.Blend(hand,new Palm(new Vector3(-.15f,-.326f,.25f),Quaternion.Euler(-21,48,32),.58f,.24f),visit);
            l.Solve(hand,seeker.frame);
        }
        void BoltFlight(bool visible,float t)
        {
            screw.gameObject.SetActive(visible && t<=2.19f);
            if(!visible)return;
            float y=t<=.807f?3.194f-4.9f*t*t:t<=1.37f?4.905f*(t-.807f)*(1.37f-t):
                t<=1.614f?4.905f*(t-1.37f)*(1.614f-t):0;
            screw.position=layout.At("Lift",-1.253f-.12f*t,1.791f+.043f*t,.057f+Max(0,y)).U();
            screw.rotation=Quaternion.Euler(58*t,131*t,28+706*t);
            screw.localScale=Vector3.one*(1-Ease(1.68f,2.19f,t));
        }
    }
}
