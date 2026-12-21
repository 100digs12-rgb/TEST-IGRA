#if ABYSS_QA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        int chapter,stepIndex;
        float age;
        bool active;
        Intent injected;
        PlayerState friend;
        readonly List<string> failures=new List<string>();
        void Require(bool ok,string name)
        {
            if(ok)return;
            failures.Add(name);
            Debug.LogError("ABYSS QA failed | "+name);
        }
        void Angle(bool back=false,bool front=false)
        {
            Input.view.Reset(back);
            if(front) {Input.view.Press(Now-1);Input.view.Update(Now);}
        }
        void Warp(V position,float yaw,float pitch=0)
        {
            Me.Warp(position,yaw,pitch);
            Input.Sync(Me);
            injected=new Intent{yaw=yaw,pitch=pitch};
        }
        void AimAt(V target)
        {
            V dir=target-Me.Eye(Rules);
            injected.yaw=dir.Heading;injected.pitch=dir.Pitch;
        }
        void NewQA(int limit=1,int seed=1411)
        {
            var sim=new Simulation(Rules);
            sim.New("Приёмка",limit,seed,Profile);
            Enter(sim,sim.Players[0].Id);
            frame=0;active=true;injected=new Intent{yaw=Me.yaw,pitch=Me.pitch};
        }
        void Phase()
        {
            n++;age=0;frame=0;stepIndex=0;
        }
        void Next()
        {
            Phase();n=0;chapter++;
        }
        void Frames(string prefix,params float[] times)
        {
            if(stepIndex<times.Length && age>=times[stepIndex])
                Shot($"{prefix}-{++stepIndex:00}");
        }
        partial void Replay(ref Intent intent,float dt)
        {
            if(!IsQA || !active)return;
            if(Input.view.front)injected.held|=Buttons.Front;
            else injected.held&=~Buttons.Front;
            if(intent.choice!=Choice.None && injected.choice==Choice.None)
            {
                injected.choice=intent.choice;injected.arg=intent.arg;injected.arg2=intent.arg2;injected.item=intent.item;
            }
            intent=injected;
            injected.ClearEdges();
        }
        partial void Scenario(float dt)
        {
            if(!Ready)return;
            frame++;
            age+=dt;
            switch(suite)
            {
                case "hands":
                case "narrow":
                case "broad":
                case "body":
                case "gear":
                    HandCheck();return;
                case "service": ServiceReview();return;
                case "counter": CounterCheck();return;
                case "stations":case "observer": StationCheck();return;
                case "seats":case "gestures":SeatReview();return;
                case "eyes":GazeReview();return;
                case "skins": SkinCheck();return;
                case "gait": GaitCheck();return;
                case "turns": MotionReview();return;
                case "arsenal":
                    if(IsMenu){if(frame==15)NewQA();return;}
                    if(frame==2)
                    {
                        Angle();
                        if(n>0)
                        {
                            var slot=Me.Bag.slots[Me.Bag.active];
                            slot.items.Clear();
                            slot.items.Add(Sim.Run.New(Kind.Staff,(n-1)%4,(School)((n-1)/4)));
                        }
                    }
                    if(frame==13)
                    {
                        string key=ItemView.Key(Me.Held);
                        Require(Stage.RightVisible,key);
                        Shot(key);
                    }
                    if(frame>=17){if(n==20)Done();else Phase();}
                    return;
                case "canes": Canes();return;
                case "grips": GripReview();return;
                case "smith": SmithReview();return;
                case "press": PressReview();return;
                case "sun": SolarReview();return;
                case "magic": BattleReview();return;
                case "beam": BeamReview();return;
                case "fire": FireReview();return;
                case "trials": TrialReview();return;
                case "showcase": Showcase();return;
                case "factory": FactoryCheck();return;
                case "lift": LiftCheck();return;
                case "lodge": Lodge();return;
                case "mirror":case "carauto": Mirrors();return;
                case "rescue": RescueCheck();return;
                case "enemies":case "locks": EncounterCheck();return;
                case "beasts":case "stampede":case "rewards": BeastCheck();return;
                case "map": ChartCheck();return;
                case "startup": case "startupTiming": InspectStartup();return;
                case "menu": InspectMenu();return;
                case "shaders": ShaderReview();return;
                case "title": TitleReview();return;
                case "tour":case "cycle":FollowWalk();return;
                case "bench":Benchmark();return;
                case "memory":CrossingTest();return;
                case "team": TeamReview();return;
                case "mix": MixReview();return;
                case "displays": DisplayReview();return;
                case "camera": CameraReview();return;
                case "disk":case "reload":DiskScene();return;
                default: OtherScenario(dt);return;
            }
        }
        partial void OtherScenario(float dt);
        void HandCheck()
        {
            if(IsMenu){if(frame==15)NewQA(2);return;}
            if(chapter==0)
            {
                if(frame<15)return;
                Warp(new V(.05f,0,-2.16f),10,-2);
                Angle(false,suite=="body");
                Config.fov=suite=="narrow"?55:suite=="broad"?105:75;
                Me.record.hp=15;
                Next();return;
            }
            if(suite=="gear"){GearCheck();return;}
            if(chapter==1)
            {
                if(n>=9){Me.record.bag=new InventoryState();Next();return;}
                if(frame==1)
                {
                    Me.record.bag=new InventoryState();
                    Item it=n switch {
                        1=>World.Run.New(Kind.Staff,-1),2=>World.Run.New(Kind.Staff,3,School.Heal),
                        3=>World.Run.New(Kind.Relic,0),4=>World.Run.New(Kind.Potion,3),5=>World.Run.New(Kind.Soup,2),
                        6=>World.Run.New(Kind.Soul,1),7=>World.Run.New(Kind.Staff,2,School.Poison),
                        8=>World.Run.New(Kind.Toy,2),_=>null};
                    if(it!=null)Me.Bag.Add(it,5);
                    Me.itemTime=0;
                }
                if(frame==9)Shot($"Idle-{n}");
                if(frame>=14)Phase();
                return;
            }
            if(chapter==2)
            {
                if(n>=3){Next();return;}
                if(frame==1)
                {
                    Me.record.bag=new InventoryState();
                    Me.Bag.Add(World.Run.New(Kind.Soup,n),5);
                    Me.record.hp=4;
                    injected.down=Buttons.Fire;
                    age=0;
                }
                Frames("Meal"+n,.055f,.19f,.32f,.46f,.58f,.73f,.884f,.981f,1.04f,1.105f,1.192f,1.36f);
                if(age>1.82f)
                {
                    Require(Me.Held==null && Math.Abs(Me.record.hp-Math.Min(100,4+Rules.player.soup.heal[n]))<.01,"Глоток "+n);
                    Phase();
                }
                return;
            }
            if(chapter==3)
            {
                if(n>=2){Next();return;}
                if(frame==1)
                {
                    Me.record.bag=new InventoryState();
                    Me.Bag.Add(World.Run.New(Kind.Potion,1+n),5);
                    if(n==1)
                    {
                        friend=Sim.Join(new Profile{id="friend",alias="Маяк"});
                        friend.Warp(Me.p+V.Look(Me.yaw)*1.12f,Me.yaw+180);
                        AimAt(friend.Eye(Rules));
                    }
                    injected.down=n==0?Buttons.Fire:Buttons.Use;
                    age=0;
                }
                Frames("Pour"+n,.02f,.114f,.184f,.266f,.357f,.46f,.57f,.62f,.724f,.834f,.958f,1.03f,1.116f,1.222f,1.3f,1.39f,1.55f);
                if(age>1.92f)
                {
                    Require(Me.Held==null && (n==0?Me:friend).record.upgrades[1+n]==1,"Получатель "+n);
                    Phase();
                }
                return;
            }
            if(chapter==4)
            {
                if(frame==1){Sim.Leave(friend.Id);Me.Bag.Add(World.Run.New(Kind.Staff,0),5);}
                if(frame==13){Config.fov=55;}
                if(frame==24)Shot("Fov55");
                if(frame==28)Config.fov=105;
                if(frame==36)Shot("Fov105");
                if(frame==44) {Config.fov=76;injected.down=Buttons.Drop;}
                if(frame==72) Shot("Toss");
                if(frame>=95)Done();
            }
        }
        void GearCheck()
        {
            if(n==0 && frame==1 && !WithoutGraphics)ItemBounds();
            if(n>=20){Done();return;}
            if(frame==1)
            {
                Me.record.bag=new InventoryState();
                Me.Bag.Add(World.Run.New(Kind.Staff,n%4,(School)(n/4)),5);
            }
            if(frame==8)Shot($"Staff-{n:00}");
            if(frame>=10)Phase();
        }
    }
}
#endif
