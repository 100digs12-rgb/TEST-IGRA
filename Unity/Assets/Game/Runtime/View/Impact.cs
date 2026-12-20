using Abyss.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        ChromaticAberration fringe;
        Vignette dim;
        float Down(PlayerState p)
        {
            if(p.prone<=0 || p.stun<=0 || !p.Alive || p.toppled<=0)return 0;
            float t=(world.tick-p.toppled)*rules.Dt/p.prone;
            return HoldPose.Arch(t,0,.222f,.651f,1);
        }
        void ResetDaze()
        {
            if(fringe)fringe.intensity.Override(0);
            if(dim)dim.intensity.Override(.27f);
        }
        partial void FieldCamera(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov)
        {
            float down=Down(p);
            if(down<=0)
            {
                if(fringe && fringe.intensity.value>0)ResetDaze();
                return;
            }
            float t=(world.tick-p.toppled)*rules.Dt;
            bool hurled=p.prone>1.5f;
            float softness=(hurled?.94f:.46f)*down*(1-Ease(.34f,1.71f,t));
            if(!fringe)
            {
                fringe=volume.profile.Add<ChromaticAberration>(true);
                volume.profile.TryGet(out dim);
            }
            fringe.intensity.Override(softness);
            if(dim)dim.intensity.Override(.27f+softness*.185f);
            float motion=app.Config.shake;
            float back=down*(hurled?.89f:.59f)*motion;
            if(FirstPerson)
            {
                var place=p.p.U()+Vector3.up*.414f;
                pos=Vector3.Lerp(pos,place,down);
                float rise=Ease(.46f,.81f,t/p.prone);
                var target=Quaternion.Euler(-53+rise*24,(-p.thrown).Heading,14*Cos(t*5));
                rot=Quaternion.Slerp(rot,target,back);
            }
            else
            {
                Vector3 center=p.p.U()+Vector3.up*.43f;
                Vector3 destination=pos-Vector3.up*(.354f*down);
                var direction=(destination-center).Sim();
                float free=app.Sim.map.Ray(center.Sim(),direction.Unit,direction.Length,null,null,rules.test.cameraRadius);
                pos=center+direction.Unit.U()*Max(.1f,free-.026f);
                pos.y=Max(.31f,pos.y);
                rot=Quaternion.Slerp(rot,Quaternion.LookRotation(center-pos),.73f*down);
            }
            fov+=back*5;
        }
        partial void EncounterBody(PlayerState p,Rig rig,HoldPose pose,float dt)
        {
            float k=Down(p);
            if(k<=0)return;
            var body=rig.model.transform;
            var direction=p.thrown.Flat.Unit;
            float room=app.Sim.map.Ray(p.p+.54f*V.Up,direction,1.06f,null,null,.21f);
            body.position+=k*(Vector3.up*.4f-direction.U()*(1.93f-room));
            var end=Quaternion.Euler(-85,(-direction).Heading,3*Cos(13*elapsed));
            body.rotation=Quaternion.Slerp(body.rotation,end,k);
            for(int i=0;i<rig.legs.Length;i++)
                if(rig.legs[i])
                {
                    float angle=i<2?-35+12*Sin(i+elapsed*11):49+8*Sin(i+elapsed*11);
                    var joint=rig.legs[i];
                    joint.rotation=Quaternion.AngleAxis(k*angle,body.right)*joint.rotation;
                }
        }
        partial void EncounterHands(PlayerState p,HoldPose pose,Transform basis,float dt)
        {
            float k=Down(p);
            if(k<=0)return;
            float t=(world.tick-p.toppled)*rules.Dt;
            float flick=Sin(PI*Clamp01(t/.53f));
            var fall=new Vector3(.031f,-.163f+.197f*flick,-.069f)*k;
            pose.pos+=fall;
            pose.right.pos+=fall;
            if(pose.item?.Special==true)pose.left.pos+=fall;
            else
            {
                var grasp=new Palm(new Vector3(-.351f,-.292f+.368f*flick,.391f),Quaternion.Euler(-26-26*flick,18,-32*flick),.25f,.37f);
                var relaxed=pose.left.visible?pose.left:HoldPose.Rest(-1,0,-.243f);
                pose.left=Palm.Blend(relaxed,grasp,k);
            }
        }

        // Retain the actual monsters for the first second of the ascent, across unload of the factory scene.
        readonly List<Puppet> stowaways=new List<Puppet>();
        void EmptyCabin()
        {
            foreach(var a in stowaways)if(a.go)Object.Destroy(a.go);
            stowaways.Clear();
        }
        void KeepInCabin()
        {
            EmptyCabin();
            if(world?.lift.stage!=Passage.Travel || world.Away || world.lift.failure || world.disintegrated==0)return;
            foreach(var puppet in machines.Values)
            {
                if(stowaways.Count==world.disintegrated)break;
                if(!puppet.go.activeSelf || !layout.InCabin(puppet.root.position.Sim()))continue;
                puppet.root.SetParent(environment.transform,true);
                stowaways.Add(puppet);
            }
        }
        void CabinDust(float dt)
        {
            if(stowaways.Count==0)return;
            if(world.lift.stage!=Passage.Travel || world.lift.time>=1.15f){EmptyCabin();return;}
            float fade=Ease(.03f,1.03f,world.lift.time);
            foreach(var a in stowaways)
            {
                a.Shade(this,1-fade,0,0,0);
                if(Chance(43,dt))
                    sparks.Add(dustColors[effects.Roll(4)],a.root.position+Vector3.up*Random(.19f,1.05f)+Scatter(.17f),
                        Scatter(.199f)+Vector3.up*.264f,.022f,.98f,-.071f);
            }
        }
    }
}
