#if ABYSS_QA
using System;
using System.Linq;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        void Stats(string label)
        {
            if(samples.Count==0)return;
            samples.Sort();
            Debug.Log($"ABYSS PERF {label} {Screen.width}x{Screen.height} median={samples[samples.Count/2]:F2}ms p95={samples[(int)(samples.Count*.95)]:F2}ms");
            samples.Clear();
        }
        void OperateLift()
        {
            Warp(Rules.layout.At("Lift",.25f,1.53f),139,-7);
            AimAt(Rules.layout.LiftButton);
            injected.held=Buttons.Interact;
            injected.down=Buttons.Interact;
        }
        void SkipLift()
        {
            OperateLift();
            Sim.Command(LocalId,injected);
            Sim.Advance(17.37);
            injected=new Intent{yaw=Me.yaw,pitch=Me.pitch};
        }

        void FactoryCheck()
        {
            if(IsMenu){if(frame==15)NewQA(1);return;}
            var f=Sim.Plan;
            if(chapter==0)
            {
                if(frame<9)return;
                Angle();
                SkipLift();
                Require(Sim.Away && Sim.Lift.stage==Passage.Travel,"Поездка вниз");
                Next();return;
            }
            if(chapter==1)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                Warp(Me.p,180,4);Me.Bag.active=1;
                Debug.Log($"ABYSS Level seed {f.seed} beast {f.beast} / {f.pile}");
                Next();return;
            }
            if(chapter==2)
            {
                if(frame>=16 && frame<60)samples.Add(interval);
                if(frame==60){Stats("Entrance");Shot("Dock");}
                if(frame==64)Warp(f.Start.p,0,9);
                if(frame==79)Shot("Gate");
                if(frame==80){Warp(f.Start.p+V.Forward*1,180,7);AimAt(f.Start.Rim(2,f.Start.Has(2)?4.537f:0,2.52f));}
                if(frame==92)Shot("Start");
                if(frame==93) {Warp(f.Start.p,180,5);injected.held=Buttons.Run;injected.forward=1;}
                if(frame==102)Shot("Walk");
                if(frame>112) {injected.held=0;injected.forward=0;Next();}
                return;
            }
            if(chapter==3)
            {
                if(n>=f.cells.Length){Next();return;}
                var c=f.cells[n];
                if(frame==1)
                {
                    V pos=c.p-V.Look(27+c.design*90)*4.37f;
                    if(c.hall==Hall.Chamber)pos=c.p-V.Look(f.frame*90)*4.53f;
                    if(c.hall==Hall.Gallery)pos=c.p-V.Look(c.ClosedSide(c.design)*90)*4.5f;
                    if(c.hall==Hall.Entrance)pos=c.Rim(1,-2,0,1.85f);
                    if(c.hall==Hall.Toys)pos=c.p;
                    Warp(pos,0,3.8f);
                    if(c.hall==Hall.Toys) AimAt(f.toy.WithY(1.34f));
                    else AimAt(c.p.WithY(1.83f));
                }
                if(c.hall==Hall.Toys && frame>=18 && frame<67)samples.Add(interval);
                int snap=c.hall==Hall.Toys?68:9;
                if(frame==snap){Stats("Toys");Shot($"Room-{n:00}-{c.hall}");}
                if(frame>snap)Phase();
                return;
            }
            if(chapter==4)
            {
                var link=f.links.OrderByDescending(x=>x.Length(f)).First();
                if(frame==1)Warp(link.Start(f)-V.Look(90*link.side)*1.46f,link.side*90,1);
                if(frame==12)Shot("Tunnel");
                if(frame==13){Warp(f.arcadeAt-V.Look(f.arcadeSide*90)*3.42f,90*f.arcadeSide);AimAt(f.Console);}
                if(frame==22)Shot("Arcade");
                if(frame==23){var ramp=Sim.map.Ramps[0];Warp(ramp.start-ramp.dir*2,ramp.dir.Heading,10);injected.forward=1;}
                if(age>1.17f && frame>25) Frames("Steps",1.24f,1.83f,2.72f,3.19f);
                if(frame>=26 && age>=3.89f){injected.forward=0;Next();}
                return;
            }
            if(chapter==5)
            {
                if(frame==1)
                {
                    Warp(f.toy.WithY(0)+f.ToyLook*3.52f,0);
                    AimAt(f.toy.WithY(.84f));
                }
                if(frame==12)Shot("Original");
                if(frame==13){Warp(f.toy.WithY(0)+f.ToyLook*1.14f,0);AimAt(f.toy.WithY(.35f));}
                if(frame==25)
                {
                    Shot("Reach");Require(Sim.Aim(Me)?.key==ActionId.Toy,"Взять цель с пола");
                    injected.down=Buttons.Interact;
                }
                if(frame==43)
                {
                    Require(Sim.Hunted==LocalId && Me.Held?.kind==Kind.Toy,"Преследование");
                    injected.pitch=-7;
                }
                if(frame==51)Shot("InHands");
                if(frame==53)Next();
                return;
            }
            if(chapter==6)
            {
                if(frame==1){Warp(f.pedestal-V.Look(f.frame*90)*3.85f,f.frame*90,7);}
                if(frame==14)Shot("Altar");
                if(frame==15)
                {
                    Warp(f.pedestal-V.Look(f.frame*90)*1.605f,f.frame*90);
                    AimAt(f.pedestal+V.Up*1.19f);
                }
                if(frame==23){Shot("Offer");Require(Sim.Aim(Me)?.key==ActionId.Pedestal,"Поставить игрушку");injected.down=Buttons.Interact;age=0;}
                if(frame>23)
                {
                    Frames("Install",.12f,.33f,.49f,.65f,.92f);
                    if(age>1.28f){Require(Sim.Power && Sim.Hunted==0 && f.revision>0,"Восстановление питания и обвал");Next();}
                }
                return;
            }
            if(chapter==7)
            {
                if(frame==1){var l=f.links.First(x=>x.blocked);Warp(l.Start(f)-V.Look(l.side*90)*1.47f,l.side*90,1);}
                if(frame==14)Shot("Blockage");
                if(frame==16)Done();
            }
        }
    }
}
#endif
