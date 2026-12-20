using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public V Heart(PlayerState p) => p.p+V.Up*(Height(p)*.604f-(p.Seated?.39f:0));
        PlayerState Neediest(V point,int rarity,List<int> visited,bool initial)
        {
            var h=rules.staff.schools.heal;
            float radius=h.radius_m[rarity];
            PlayerState best=null;
            double health=10;
            foreach(var q in Players)
            {
                if(!q.Alive || !q.connected || V.Distance(point,initial?q.p:Heart(q))>radius+.0001f)continue;
                double predicted=q.record.hp/q.MaxHP(rules);
                foreach(var spirit in state.spirits)
                    if(spirit.target==q.Id)predicted+=h.spirit[spirit.rarity];
                if(predicted>1-1e-7)continue;
                if(visited.Contains(q.Id))predicted+=1;
                if(predicted<health){best=q;health=predicted;}
            }
            if(best!=null && !visited.Contains(best.Id))visited.Add(best.Id);
            return best;
        }
        void ReleaseSpirit(PlayerState p)
        {
            int rarity=p.visual.weapon.rarity;
            PlayerState q=Neediest(p.p,rarity,p.spiritTargets,true);
            p.spiritIndex++;
            V point=p.Eye(rules)+new V(.47f,.67f,.46f).Turn(p.yaw);
            Cue("spirit",point,p,q?.Id??0,q==null?point:Heart(q),rarity);
            if(q==null)return;
            state.spirits.Add(new Spirit {id=++state.nextSpirit,caster=p.Id,rarity=rarity,
                target=q.Id,p=point,toward=(Heart(q)-point).Unit,visited=p.spiritTargets,start=Now});
        }
        partial void Combat(float dt)
        {
            var spirits=state.spirits;
            var h=rules.staff.schools.heal;
            for(int i=0;i<spirits.Count;)
            {
                Spirit s=spirits[i];
                var q=state.Player(s.target);
                if(q==null || !q.Alive || !q.connected || q.record.hp+1e-6>=q.MaxHP(rules))
                {
                    q=Neediest(s.p,s.rarity,s.visited,false);
                    if(q==null)
                    {
                        Cue("fadeSpirit",s.p,state.Player(s.caster));spirits.RemoveAt(i);continue;
                    }
                    s.target=q.Id;
                }
                V goal=Heart(q);
                float elapsed=(Now-s.start)*dt;
                float speed=h.speed_m_s[0]+(h.speed_m_s[1]-h.speed_m_s[0])*V.Smooth(elapsed/h.accel_s);
                float dist=V.Distance(goal,s.p);
                float step=speed*dt*(.65f+.35f*V.Smooth(dist/h.brake_m));
                if(dist<=step)
                {
                    spirits.RemoveAt(i);
                    Heal(q,h.spirit[s.rarity]*q.MaxHP(rules),state.Player(s.caster));
                    continue;
                }
                s.toward=(goal-s.p).Unit;
                s.p+=s.toward*step;
                s.inside=map.Blocked(s.p-.071f*V.Up,.142f,.076f);
                i++;
            }
        }
    }
}
