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
                if(frame==90){Config.matteMaterials=false;Stage.ApplyFinish();}
                if(frame==91){Shot("Start-Gloss");Config.matteMaterials=true;Stage.ApplyFinish();}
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
                    if(c.hall is Hall.Workshop or Hall.Stockroom or Hall.Stitches or Hall.Boiler)
                    {
                        for(int turn=0;turn<16;turn++)
                        {
                            V candidate=c.p-V.Look(27+c.design*90+turn*22.5f)*4.37f;
                            if(Sim.map.Blocked(candidate,2.55f,.5f) ||
                                !Sim.map.Visible(candidate.WithY(2.23f),c.p.WithY(1.81f)))continue;
                            pos=candidate;break;
                        }
                    }
                    Warp(pos,0,3.8f);
                    if(c.hall==Hall.Toys) AimAt(f.toy.WithY(1.34f));
                    else AimAt(c.p.WithY(1.83f));
                }
                if(c.hall==Hall.Toys && frame>=18 && frame<67)samples.Add(interval);
                int snap=c.hall==Hall.Toys?68:9;
                if(frame==snap){Stats("Toys");Shot($"Room-{n:00}-{c.hall}");}
                if(f.ThroughGallery(c))
                {
                    int s=c.ClosedSide(c.design);
                    V Deck(float x,float y,float z)=>c.Rim(s,x,Architect.DeckHeight+y,GalleryLayout.Inset-z);
                    if(frame==11){Warp(c.Rim(s,-2.116f,0,4.087f),0);AimAt(Deck(0,1.139f,-.41f));}
                    if(frame==22)Shot("ControlBooth");
                    if(frame==23){Warp(Deck(-1.102f,0,-.441f),0);AimAt(Deck(.107f,1.171f,.734f));}
                    if(frame==34)Shot("CuttingPatterns");
                    if(frame==35){Warp(Deck(-.146f,0,-.153f),0);AimAt(c.Local(s,.11f,1.242f,-3.318f));}
                    if(frame==46)Shot("ThroughWindow");
                    if(frame==47){Warp(c.Local(s,2.369f,0,-1.23f),0);AimAt(c.Local(s,3.575f,1.251f,-3.024f));}
                    if(frame==62)Shot("Sewing");
                    if(frame==63){Warp(c.Local(s,4.492f,0,-1.791f),0);AimAt(c.Local(s,4.119f,1.044f,-3.01f));}
                    if(frame==79)Shot("Needle");
                    if(frame==80){Warp(c.Local(s,-4.961f,0,-1.354f),0);AimAt(c.Local(s,-3.466f,.896f,-3.017f));}
                    if(frame==94)Shot("Conveyor");
                    if(frame==95){Warp(c.Local(s,-3.234f,0,-1.898f),0);AimAt(c.Local(s,-3.657f,1.1f,-2.959f));}
                    if(frame==126)Shot("Unfinished");
                    if(frame==127){Warp(c.Local(s,-4.27f,0,-4.845f),0);AimAt(c.Local(s,-5.7f,1.712f,-6.84f));age=0;}
                    if(frame<=127)return;
                    if(stepIndex==0 && age>=.928f){Shot("Boiler");stepIndex++;}
                    if(stepIndex==1 && age>=1.49f)
                    {
                        Warp(c.Local(s,4.545f,0,-4.821f),0);AimAt(c.Local(s,5.7f,1.311f,-6.84f));
                        age=0;stepIndex++;
                    }
                    if(stepIndex==2 && age>=.376f){Shot("Casting");stepIndex++;}
                    if(stepIndex==3 && age>=.703f){Shot("ForgePress");stepIndex++;}
                    if(stepIndex<4 || age<1.39f)return;
                }
                if(c==f.cells.FirstOrDefault(q=>q.hall==Hall.Boiler))
                {
                    if(frame==11)
                    {
                        var pipe=Architect.Structure(f).First(b=>b.cell==c.index && b.style==BuildPart.Tubes);
                        Warp(pipe.Bottom-V.Look(pipe.angle)*2.65f,0);AimAt(pipe.Bottom+V.Up*1.25f); age=0;
                    }
                    if(frame<=11 || age<1.067f)return;
                    Shot("Pipe");
                }
                if(c==f.cells.First(o=>o.hall==Hall.Gallery && !f.ThroughGallery(o)))
                {
                    int s=c.ClosedSide(c.design);
                    void Silhouette(float d){Warp(c.Rim(s,-6.368f,0,d),0);AimAt(c.Rim(s,-6.368f,1.62f,.163f));}
                    if(frame==11)Silhouette(6.432f);
                    if(frame==23)Shot("Silhouette");
                    if(frame==24){Silhouette(4.167f);age=0;}
                    if(frame>24 && age>.225f && stepIndex==0){Shot("PrickEar");stepIndex++;}
                    if(frame>24 && age>1)Shot("EmptyWall");
                    else return;
                }
                if(f.SortingGallery(c))
                {
                    int s=c.ClosedSide(c.design);
                    V Aisle(float x,float h,float z)=>c.Local(s,x,h,z);
                    if(frame==11){Warp(Aisle(-.713f,0,2.83f),0);AimAt(Aisle(-1.455f,1.18f,6.85f));}
                    if(frame==24)Shot("Racks");
                    if(frame==25){Warp(Aisle(-5.08f,0,.415f),0);AimAt(Aisle(-5.08f,3.027f,6.69f));}
                    if(frame==39)Shot("FirstFlight");
                    if(frame==40){Warp(Aisle(-5.08f,Architect.DeckHeight,7.46f),0);AimAt(Aisle(4.812f,3.719f,6.693f));}
                    if(frame==56)Shot("Crossing");
                    if(frame==57){Warp(Aisle(5.08f,Architect.DeckHeight,7.46f),0);AimAt(Aisle(5.081f,.667f,1.64f));}
                    if(frame==66)Shot("ReturnFlight");
                    if(frame<=66)return;
                }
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
