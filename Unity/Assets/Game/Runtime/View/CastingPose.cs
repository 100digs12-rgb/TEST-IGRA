using System;
using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Baked local displacements. The five vectors correspond to the fifteen
    // animated channels in Blender, shared by the body, the mirror and the eye rig.
    struct Delivery
    {
        public Vector3 angle,grip,torso,weight,guide;
        public float Twist=>torso.x;
        public float Bend=>torso.y;
        public float Bank=>torso.z;
        public float Aim=>guide.z;
        public static Delivery Rest=>new(){angle=new Vector3(17,-7,-8)};
        public static Delivery Mix(Delivery a,Delivery b,float k)=>new()
        {
            angle=Vector3.Lerp(a.angle,b.angle,k),grip=Vector3.Lerp(a.grip,b.grip,k),
            torso=Vector3.Lerp(a.torso,b.torso,k),weight=Vector3.Lerp(a.weight,b.weight,k),
            guide=Vector3.Lerp(a.guide,b.guide,k)
        };
    }

    [Serializable] sealed class Incantations
    {
        [Serializable] public sealed class Clip
        {
            public string name;
            public int release,end;
            public float[] data;
            Delivery Read(int frame)
            {
                int i=frame*15;
                Vector3 Read3(int k)=>new(data[i+k],data[i+k+1],data[i+k+2]);
                var offset=Read3(9)*.001f;offset.y=-offset.y;
                return new Delivery
                {
                    angle=Read3(0),grip=Read3(3)*.001f,torso=Read3(6),
                    weight=offset,guide=Read3(12)*.01f
                };
            }
            public Delivery Sample(float time)
            {
                float frame=Clamp(time,0,end);
                int i=(int)frame;
                return i>=end?Read(end):Delivery.Mix(Read(i),Read(i+1),frame-i);
            }
        }
        public int fps;
        public string[] channels;
        public Clip[] clips;
        public static Incantations Load(string json)
        {
            var a=JsonUtility.FromJson<Incantations>(json);
            if(a.fps!=60 || a.channels?.Length!=15 || a.clips?.Length!=14 ||
               !Array.TrueForAll(a.clips,k=>k.release>0 && k.end>k.release && k.data.Length==15*(k.end+1)))
                throw new FormatException("Не совпадают каналы движений оружия");
            return a;
        }
        public Clip Select(WeaponInstance w,bool strong)
        {
            if(w.Cursed)return clips[5];
            if(!strong)return clips[(int)w.school];
            return clips[w.FireStaff?6+w.rarity:9+(int)w.school];
        }
    }

    // One instance per player. Never run this timer inside a renderer: both
    // perspectives can be present at once, either can also be culled.
    sealed class CastingPose
    {
        public Delivery sample=Delivery.Rest;
        public Vector2 recoil;
        Incantations.Clip active,release;
        float frame,tail=-1,blend;
        int previousId=-1;
        Delivery start=Delivery.Rest;
        bool atHold;

        public void Land(Incantations library,WeaponInstance weapon,bool great)
        {
            if(weapon==null)return;
            release=library.Select(weapon,great);
        }

        public void Advance(PlayerState p,Incantations library,float dt)
        {
            var held=p.visual??p.Held;
            var weapon=held?.weapon;
            if(weapon==null || !p.Alive || !p.connected || held.id!=previousId)
            {
                active=null;tail=-1;frame=0;atHold=false;
                sample=start=Delivery.Rest;recoil=Vector2.zero;
                previousId=held?.id??-1;
                if(weapon==null || !p.Alive || !p.connected){release=null;return;}
            }
            Delivery previous=sample;
            bool casting=p.pose is Pose.Shoot or Pose.Summon or Pose.Ultimate;
            if(casting)
            {
                var clip=library.Select(weapon,p.pose!=Pose.Shoot);
                float next=p.Phase*clip.release;
                if(active!=clip || tail>=0 || next+.3f<frame)
                {
                    start=previous;
                    blend=Min(clip.release*.35f,clip.release*.105f/Max(.01f,p.duration));
                }
                active=clip;tail=-1;frame=next;atHold=p.Streaming;
                sample=Delivery.Mix(start,active.Sample(next),SmoothStep(0,1,next/Max(1,blend)));
                if(atHold)
                {
                    float t=(p.poseTime-p.duration)*12;
                    sample.angle.x+=1.17f*Sin(t);
                    sample.grip+=new Vector3(.003f*Sin(t*.69f),.004f*Sin(t),.007f*Sin(t*2));
                    sample.torso.x+=.591f*Sin(t*.59f);
                }
            }
            else if(release!=null || atHold)
            {
                // A spell cue starts exactly on the release key. A sustained
                // jet enters follow-through just once when its input stops.
                active=release??active;
                sample=active.Sample(frame=active.release);tail=0;atHold=false;
            }
            else if(active!=null)
            {
                if(tail<0)
                {
                    // The last summon can end without a separate burst cue.
                    // A cancelled channel blends from its current elevation.
                    start=previous;tail=0;
                    if(frame>=active.release*.879f)frame=active.release;
                }
                tail+=dt*library.fps;
                if(frame<active.release)
                {
                    sample=Delivery.Mix(start,Delivery.Rest,SmoothStep(0,1,tail/11));
                    if(tail>=11)active=null;
                }
                else
                {
                    sample=active.Sample(frame+tail);
                    if(frame+tail>=active.end)active=null;
                }
            }
            else sample=Delivery.Rest;
            release=null;
            var lag=(sample.torso-previous.torso)/Max(.001f,dt);
            recoil=Vector2.Lerp(recoil,Vector2.ClampMagnitude(new Vector2(lag.x,lag.y)*.038f,12),
                1-Exp(-dt*12.7f));
        }
    }
    public sealed partial class WorldView
    {
        readonly Dictionary<int,CastingPose> casts=new();
        readonly Incantations scores;
        CastingPose Performance(int id)
        {
            if(!casts.TryGetValue(id,out var value))casts[id]=value=new CastingPose();
            return value;
        }
        void ReleaseGrip(int id,bool great)
        {
            var actor=world.Player(id);
            if(actor==null)return;
            Performance(id).Land(scores,(actor.visual??actor.Held)?.weapon,great);
        }
    }
}
