using System;
using System.Collections.Generic;
using Abyss.Core;

namespace Abyss
{
    // Only the guest's view moves between received samples. The authority always advances fixed steps.
    public sealed partial class GameApp
    {
        readonly List<(PlayerState p,V from,V to,float yaw,float turn,float pitch,float tilt)> walk=new();
        readonly List<(Enemy e,V from,V to,V facing,float turn)> march=new();
        readonly List<(Drop d,V from,V to,UnityEngine.Quaternion a,UnityEngine.Quaternion b)> throws=new();
        readonly List<(Spirit s,V from,V to)> flock=new();
        float fractionShown=1;
        void ResetBlend()
        {
            walk.Clear();march.Clear();throws.Clear();flock.Clear();fractionShown=1;
        }
        void TrackPositions(GameState sample)
        {
            ResetBlend();
            if(World.lift.stage!=sample.lift.stage)return;
            fractionShown=0;
            foreach(var p in sample.players)
            {
                var old=World.Player(p.Id);
                if(old==null || old.Alive!=p.Alive || old.seat!=p.seat || (old.p-p.p).Sqr>4)continue;
                bool look=p.Id!=LocalId && p.seat<0;
                walk.Add((p,old.p,p.p,look?old.yaw:p.yaw,look?V.Wrap(p.yaw-old.yaw):0,
                    look?old.pitch:p.pitch,look?p.pitch-old.pitch:0));
            }
            foreach(var e in sample.enemies)
            {
                if(e.Dummy)continue;
                var old=Sim.FindEnemy(e.id);
                if(old==null || old.Alive!=e.Alive || (old.p-e.p).Sqr>6)continue;
                march.Add((e,old.p,e.p,old.facing,V.Wrap(e.facing.Heading-old.facing.Heading)));
            }
            foreach(var d in sample.Away?sample.loose:sample.Run.store.floor)
            {
                var old=Sim.FindDrop(d.item.id);
                if(old==null || d.resting && old.resting || (old.p-d.p).Sqr>4 || old.axis.Sqr<.9f || d.axis.Sqr<.9f)continue;
                throws.Add((d,old.p,d.p,UnityEngine.Quaternion.LookRotation(old.ahead.U(),old.axis.U()),
                    UnityEngine.Quaternion.LookRotation(d.ahead.U(),d.axis.U())));
            }
            foreach(var s in sample.spirits)
            {
                foreach(var old in World.spirits)if(old.id==s.id)
                {
                    if((old.p-s.p).Sqr<=9)flock.Add((s,old.p,s.p));
                    break;
                }
            }
        }
        void BlendPositions(float dt)
        {
            if(fractionShown>=1)return;
            float t=fractionShown=Math.Min(1,fractionShown+dt/(float)Step);
            foreach(var (p,from,to,yaw,turn,pitch,tilt) in walk)
            {
                p.p=V.Lerp(from,to,t);p.yaw=V.Wrap(yaw+turn*t);p.pitch=pitch+tilt*t;
            }
            foreach(var (e,from,to,facing,turn) in march)
            {
                e.p=V.Lerp(from,to,t);e.facing=facing.Turn(turn*t);
            }
            foreach(var (d,from,to,a,b) in throws)
            {
                d.p=V.Lerp(from,to,t);
                var rotation=UnityEngine.Quaternion.Slerp(a,b,t);
                d.ahead=(rotation*UnityEngine.Vector3.forward).Sim();
                d.axis=(rotation*UnityEngine.Vector3.up).Sim();
            }
            foreach(var (s,from,to) in flock)s.p=V.Lerp(from,to,t);
        }
    }
}
