#if ABYSS_QA
using System;
using System.Linq;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        float nearestClaw=99,nearestPoint=99,heartAccuracy=99,plantMin=99,plantMax=-99,lowestPart=99;
        string worstBeast;
        void BeastCheck()
        {
            int variant=suite=="beasts"?0:suite=="stampede"?1:2;
            if(IsMenu){if(frame==15)NewQA(4,9174+variant);return;}
            if(chapter==0)
            {
                if(frame<10)return;
                Angle();
                for(int j=1;j<=3;j++)
                {
                    var q=Sim.Join(new Profile{id="guest"+j,alias="Фитиль "+j});
                    if(j==1)friend=q;
                    q.Warp(Sim.Layout.Berth(j+2),180);
                }
                SkipLift();
                foreach(var q in World.players)Sim.ReportLoaded(q.Id,World.levelSerial,1);
                Sim.Plan.beast=variant;Sim.Raid.toy.variant=variant;
                Next();return;
            }
            if(chapter==1)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                Isolate();
                Me.record.bag=new InventoryState();
                // This scenario measures a single 20 HP strike on the exposed heart.
                Me.Bag.Add(Sim.Run.New(Kind.Staff,0,School.Frost),Sim.StackSize);
                Next();return;
            }
            var f=Sim.Plan;
            if(f==null){Done();return;}
            V axis=V.Look(f.frame*90);
            V right=axis.Turn(90);
            V center=f.Arena.p;
            var e=Sim.Beast;
            if(chapter>=4 && chapter<=7 && frame>=2 && e!=null && Stage.BeastDistances(e,
                out var palm,out var tip,out var heart,out var ground,out var low))
            {
                if(chapter==4 && age>.73f && age<1.17f)nearestClaw=Mathf.Min(nearestClaw,palm);
                if(chapter==4 && age>1.91f && age<2.32f)nearestPoint=Mathf.Min(nearestPoint,tip);
                if(e.Exposed && e.age>.42f)heartAccuracy=Mathf.Min(heartAccuracy,heart);
                if(chapter<=6)
                {
                    plantMin=Mathf.Min(ground,plantMin);plantMax=Mathf.Max(ground,plantMax);
                    if(low<lowestPart){lowestPart=low;worstBeast=$"{e.mind} attack {e.attack} at {e.age:F3}s";}
                }
            }
            if(chapter==2)
            {
                if(frame==1)
                {
                    Warp(f.toy.WithY(0)+f.ToyLook*1.41f,0);AimAt(f.toy.WithY(.37f));
                    injected.down=Buttons.Interact;
                }
                if(frame==11)
                {
                    Require(Me.Held?.kind==Kind.Toy,"Взяли игрушку");
                    Warp(f.pedestal-axis*1.77f,0);AimAt(f.pedestal+V.Up*1.17f);
                }
                if(frame==19){Shot("Offer");injected.down=Buttons.Interact;Next();}
                return;
            }
            if(chapter==3)
            {
                if(e==null){if(age>.38f)Require(false,"Установка");return;}
                if(frame==1)
                    Require(f.Connected() && Sim.Power && Sim.BattleActive==false && e.variant==variant && e.mind==Mind.Born,"Пробуждение");
                if(age>.586f && n==0)
                {
                    Warp(center-axis*5.47f+right*2.83f,0);
                    AimAt(e.p+V.Up*2.25f);n++;
                }
                Frames("Birth",.138f,.467f,.651f,.833f,1.05f,1.334f,1.615f,1.891f,2.13f,2.46f,2.76f,2.96f,3.257f);
                if(age>3.491f)
                {
                    Require(e.Alive && e.maximum==2500,"Зверь для четверых");
                    Next();
                }
                return;
            }
            if(chapter==4)
            {
                if(frame==1)
                {
                    Rules.test.knockdownChance=1;
                    e.p=center;e.facing=right;e.Start(Mind.Chase);e.target=friend.Id;e.initial=true;
                    e.regularDue=e.chargeDue=0;e.pace=0;
                    friend.Warp(center+right*(variant==1?3.594f:variant==2?2.185f:2.726f),(-right).Heading);
                    Warp(variant==1?center-axis*3.79f+right*4.41f:variant==2?center+axis*4.77f+right*1.82f:center+axis*3.921f+right*5.389f,0);
                    AimAt(center+right*1.01f+V.Up*1.991f);
                }
                Frames("Sweep",.09f,.39f,.66f,.79f,.855f,.9f,.967f,1.093f,1.18f,1.629f,1.88f,2.085f,2.204f,2.441f,2.721f);
                if(age>2.9f)
                {
                    Require(friend.record.hp==40,"Взмах и остриё "+friend.record.hp);
                    friend.Warp(Sim.Layout.Berth(4),180);
                    Next();
                }
                return;
            }
            if(chapter==5 || chapter==6)
            {
                bool wall=chapter==6;
                if(frame==1)
                {
                    e.p=center-right*4.8f;e.facing=right;e.Start(Mind.Chase);
                    e.target=Me.Id;e.initial=true;e.regularDue=e.chargeDue=0;e.pace=0;
                    Warp(center+right*5.21f,(-right).Heading,5);
                    Me.record.hp=100;
                    Angle(variant==1 && !wall);
                }
                if(age>1.17f && wall && n==0)
                {
                    Warp(center+right*2.5f-axis*3.1f,0);n=1;
                }
                if(n>0 && wall)AimAt(e.Chest);
                Frames(wall?"Dodge":"Rush",.143f,.714f,1.095f,1.443f,1.61f,1.79f,1.95f,2.116f,2.31f,2.54f,2.687f,2.884f,3.07f,3.31f,3.59f,3.88f,4.14f,4.472f);
                if(!wall && age>=4.94f)
                {
                    Require(Me.record.hp==50 && Me.Controlled && !e.Exposed,"Столкновение "+Me.record.hp);
                    Next();
                }
                if(wall && e.mind==Mind.Dizzy && n==1)
                {
                    Warp(center+right*3.06f,0);AimAt(e.Chest);
                    injected.down=Buttons.Fire;n++;
                }
                if(wall && age>4.7f)
                {
                    Require(e.Exposed && Me.record.hp==100 && Me.dealt==60,"Сердце "+Me.dealt);
                    e.hp=19;Me.attackCooldown=0;
                    Me.dealt=731;friend.dealt=900;World.players[2].dealt=850;
                    World.players[3].recovered=100;World.players[3].helped=100;World.players[3].revivals=1;
                    AimAt(e.Chest);injected.down=Buttons.Fire;
                    Next();
                }
                return;
            }
            if(chapter==7)
            {
                if(!Sim.Raid.vanquished){if(age>.73f)Require(false,"Последний удар "+e.hp);return;}
                age=e.mind==Mind.Waiting?5+(Sim.Now-Sim.Raid.resultAt)*Rules.Dt:e.age;
                if(age>2.94f && n==0)
                {
                    Warp(e.p+e.facing*3.546f+axis*1.313f,0);n++;
                }
                if(n>0)AimAt(Sim.Raid.remains+V.Up*.646f);
                Frames("Death",.073f,.441f,.78f,1.001f,1.386f,1.83f,1.991f,2.06f,2.33f,2.77f,3.236f,3.47f,3.748f,3.878f,4.071f,4.361f,4.727f,5.095f,5.476f,6.263f);
                if(age>=6.52f)
                {
                    Debug.Log($"ABYSS beast positions {variant} palm={nearestClaw:F4} point={nearestPoint:F4} heart={heartAccuracy:F4} " +
                        $"soles=[{plantMin:F4},{plantMax:F4}] lowest={lowestPart:F4} {worstBeast}");
                    Require(nearestClaw<.66f && nearestPoint<.095f && heartAccuracy<.012f,"Лапа, остриё и сердце");
                    Require(plantMin>-.011f && lowestPart>-.021f && plantMax<.022f,"Опора мягких игрушек");
                    Require(World.players.Select(x=>x.raidSeals).SequenceEqual(new[]{3,3,3,4}) && Sim.Raid.settled,"13 печатей");
                    Next();
                }
                return;
            }
            if(chapter==8)
            {
                if(frame==1)
                {
                    Me.dealt=625;Me.recovered=50;Me.revivals=1;
                    Me.share=.272727273;Me.guaranteed=true;Me.reward=4;
                    Warp(center-right*3,0);
                    AimAt(f.pedestal+V.Up*2.01f);
                }
                if(frame==9){Shot("Mixed");Sim.Raid.even=true;Me.recovered=Me.dealt=0;Me.revivals=0;}
                if(frame==18){Shot("Equal");Sim.Raid.even=false;Sim.Die(Me);}
                if(frame==27)
                {
                    Shot("Fallen");
                    Sim.Advance(Math.Max(0,18.956-(Sim.Now-Sim.Raid.resultAt)/120d));
                }
                if(frame==30){Shot("Fading");Sim.Advance(1.39);}
                if(frame==36){Shot("Gone");Done();}
            }
        }
    }
    public sealed partial class WorldView
    {
        internal bool BeastDistances(Enemy e,out float palm,out float tip,out float heart,out float ground,out float low)
        {
            palm=tip=heart=ground=low=0;
            var a=fiend;
            if(a==null || !a.go.activeInHierarchy)return false;
            if(e.attack==4 && e.mind==Mind.Prime && e.Phase>.86f && e.Phase<.918f)
                Debug.Log($"ABYSS ribbon {e.Phase:F3} frame={Time.frameCount} pts={plushMotion.count} " +
                    $"verts={stroke.SampleCount} bounds={stroke.SampleBounds} at {a.root.position}");
            var spike=a["Spine.Spike.Needle"];
            var goal=e.aim.U();
            palm=Vector3.Distance(a["Spine.Arm.Elbow.Paw"].bone.position,goal+Vector3.up*1.35f);
            tip=Vector3.Distance(spike.bone.position+spike.Rotation*NeedlePoint*spike.Factor,goal);
            heart=Vector3.Distance(a["Spine.Heart"].bone.position,e.Chest.U());
            ground=Mathf.Min(a.soles.Lowest(a["Thigh0.Knee.Foot"].bone),
                a.soles.Lowest(a["Thigh1.Knee.Foot"].bone))-a.root.position.y;
            low=a.soles.Lowest()-a.root.position.y;
            return true;
        }
    }
}
#endif
