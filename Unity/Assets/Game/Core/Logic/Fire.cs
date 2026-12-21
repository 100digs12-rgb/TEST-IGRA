using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        // Decisions are made at the host tick, independent of camera or audio updates.
        void FlameControl(PlayerState p)
        {
            bool held=p.input.Hold(Buttons.Fire);
            if(!held)p.releaseFire=false;
            if(p.CastingFlame && (!held || !p.Controlled || Lift.Locked || p.panel!=Panel.None ||
                p.Held?.id!=p.visual.id || p.input.Press(Buttons.Use|Buttons.Drop|Buttons.Slot1|Buttons.Slot2|Buttons.Slot3|Buttons.Interact)))
            {
                p.Begin(Pose.Idle,0);
                p.releaseFire=held;
            }
            if(!p.Streaming && Now>p.manaRest)
            {
                var tuning=rules.staff.stream;
                p.mana=Math.Min(tuning.capacity,p.mana+(double)tuning.regen_s/rules.player.step_hz);
            }
        }

        void FlameFrame(PlayerState p)
        {
            var tuning=rules.staff.stream;
            var spell=new Shot(rules,p.visual.weapon);
            Sight ray=Trace(p,spell.Range,false);
            p.aimTarget=ray.End;
            p.poseArg=ray.enemy!=null || ray.player!=null ? 2 : ray.range<spell.Range-.0001f ? 1 : 0;
            if(!p.committed)
            {
                p.committed=true;
                p.nextFlame=Now;
                Cue("flameStart",ray.from,p,spell.staff.rarity,ray.End);
            }
            if(Now>=p.nextFlame)
            {
                p.nextFlame=Now+Math.Max(1,Ticks(tuning.pulse_s));
                Noise(p.p,rules.test.hearing[2],p.Id);
                if(ray.enemy!=null)ImpactSpell(p,spell,ray,false);
            }
            p.manaRest=Now+Ticks(tuning.rest_s);
            if(!Limitless)p.mana-=(double)tuning.drain_s/rules.player.step_hz;
            if(p.mana>1e-7)return;
            p.mana=0;
            p.releaseFire=true;
            p.Begin(Pose.Idle,0);
        }

        // A released ultimate travels to the fixed point even after the caster changes weapon.
        readonly List<(long due,int level,PlayerState source,Shot spell,Sight ray)> fireFlights=new();
        void LaunchFire(PlayerState p,Shot spell,Sight ray)
        {
            var w=spell.staff;
            var copy=new WeaponInstance{school=w.school,level=w.level,rarity=w.rarity};
            float flight=rules.staff.stream.Flight(w.rarity,ray.range,spell.reach);
            long due=Now+Ticks(flight);
            // Stable for simultaneous impacts. A shorter flight can overtake a phoenix.
            int slot=fireFlights.Count;
            while(slot>0 && fireFlights[slot-1].due>due)slot--;
            fireFlights.Insert(slot,(due,state.levelSerial,p,new Shot(rules,copy),ray));
            Cue("fireCast",ray.from,p,w.rarity,ray.End,flight);
        }
        void LandFire()
        {
            while(fireFlights.Count>0 && fireFlights[0].due<=Now)
            {
                var f=fireFlights[0];
                fireFlights.RemoveAt(0);
                if(f.level!=state.levelSerial || !f.source.connected)continue;
                var ray=f.ray;
                var w=f.spell.staff;
                // Moving out of the inner radius or behind cover cancels the direct-hit privilege.
                if(ray.enemy!=null && (V.Distance(ray.enemy.Center,ray.End)>rules.staff.schools.fire.radius_m ||
                    !map.Visible(ray.End-ray.dir*.015f,ray.enemy.Center,"Target0","Target1")))ray.enemy=null;
                Cue("fireImpact",ray.End,f.source,w.rarity,ray.from,rules.staff.stream.duration_s[w.rarity]);
                ImpactSpell(f.source,f.spell,ray,true);
            }
        }
    }
}
