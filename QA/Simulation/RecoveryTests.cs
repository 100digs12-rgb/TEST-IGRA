using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static void InsertSoul(Simulation s,PlayerState p,PlayerState q)
    {
        s.Die(q);
        var soul=s.Drops.Single(d=>d.item.kind==Kind.Soul && d.item.variant==q.Id);
        s.Drops.Remove(soul);
        Check(p.Bag.Add(soul.item,5),"Take soul");
        p.Warp(s.ArcadePoint(0,0,-1.82f),s.ArcadeAngle);
        var point=s.Away?s.Plan.Console:s.StationPoint(ActionId.Resurrect);
        var command=LookAt(s,p,point,Buttons.Interact);
        s.Command(p.Id,command);s.Advance(.69);
        Check(s.state.tray==soul.item && !q.Alive && !s.state.arcade.Used && p.Held.Cursed,
            "The drawer is a separate action "+s.Away+" at "+p.p+" to "+point+" aim "+s.Aim(p)?.key);
        s.Command(p.Id,command);s.Advance(.47);
        Check(!q.Alive && p.pose==Pose.Pierce,"No charge before needle");
    }

    static void FractionalRevival()
    {
        foreach(bool away in new[]{false,true})
        foreach(int hp in new[]{40,37,1})
        {
            var s=away?RaidGame(39+hp,2):Fresh();
            if(away)s.state.enemies.Clear();
            var p=s.Players[0];var q=away?s.Players[1]:s.Join(new Profile());
            p.record.hp=hp;
            InsertSoul(s,p,q);
            Near(p.record.hp,hp,"Full health until event");
            s.Advance(.06);
            Near(p.record.hp,hp*.75,"75% of current");
            Near(q.record.hp,hp*.10,"10% of current");
            Near(hp-p.record.hp-q.record.hp,hp*.15,"Commission");
            Check(Math.Ceiling(p.record.hp)==(hp==40?30:hp==37?28:1) &&
                  Math.Ceiling(q.record.hp)==(hp==1?1:4),"Round only when shown");
            s.Advance(1.6);
            Check(s.state.tray==null && s.state.cues.Count(e=>e.name=="needle")==1 && s.MapSafe(q),"Needle once");
            if(hp==37)
            {
                Check(!s.Hurt(q,3.5) && q.Alive && Math.Ceiling(q.record.hp)==1,"0.2 is alive");
                Near(q.record.hp,.2,"Fractional survivor");
                Check(s.Hurt(q,.2) && !q.Alive && q.record.hp==0,"Last 0.2 damage kills");
            }
        }
        var interrupted=Fresh();
        var donor=interrupted.Players[0];var fallen=interrupted.Join(new Profile());
        InsertSoul(interrupted,donor,fallen);
        interrupted.Hurt(donor,3,.12f);
        interrupted.Advance(.66);
        Check(!fallen.Alive && donor.record.hp==97 && interrupted.state.tray?.variant==fallen.Id,
            "Interrupted needle keeps soul and costs nothing");
    }

    static void FullReturnParty()
    {
        var s=RaidGame(721,6);
        s.state.enemies.Clear();
        var crew=s.Players;
        var before=new[]{1,100,480,500,174,79};
        var expected=new[]{11,150,500,500,1,1};
        var arrivals=new List<Pulse>();
        s.Sound=e=>{if(e.name=="returnLife" || e.name=="heal")arrivals.Add(e);};
        for(int i=0;i<6;i++)
        {
            var p=crew[i];p.record.hp=before[i];
            p.record.upgrades[1]=i>=1 && i<=4?40:0;
            p.Warp(i<4?s.Layout.Berth(7+i):s.Plan.Start.p+V.Right*(i-4),180);
        }
        s.Die(crew[4]);
        s.Raid.powered=true;PushButton(s,crew[0]);
        s.Advance(12+rules.test.doorSeconds+.08);
        Check(!s.Away && s.Lift.stage==Passage.Travel && crew.Count(p=>!p.Alive)==2,"Fallen and late");
        foreach(var p in crew.Take(5))s.ReportLoaded(p.Id,s.state.levelSerial,1);
        s.Advance(7);
        Check(s.Lift.stage==Passage.Travel && arrivals.Count==0 && s.Run.level==1,"Waiting for sixth");
        for(int i=0;i<4;i++)Near(crew[i].record.hp,before[i],"Unchanged during transition");
        Land(s);s.Advance(4);
        for(int i=0;i<6;i++)
        {
            Near(crew[i].record.hp,expected[i],"Returned player "+i);
            var events=arrivals.Where(x=>x.actor==crew[i].Id).ToArray();
            if(i==3)Check(events.Length==0,"No healing effect at full HP");
            else Check(events.Length==1 && events[0].name==(i<3?"heal":"returnLife"),"Exactly one return effect "+i);
        }
        Check(s.Run.level==2,"Level 2 after all ready");
    }

    static void RecoveryScenarios()
    {
        FractionalRevival();
        FullReturnParty();
        Console.WriteLine("Expedition recovery: both machines, fractional health, interrupted sacrifice and 6 simultaneous outcomes OK");
    }
}
