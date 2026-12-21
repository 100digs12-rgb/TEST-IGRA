#if ABYSS_QA
using System.Linq;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        float fraction;
        Passage lastStage;
        void LiftCheck()
        {
            if(IsMenu){if(frame==15)NewQA(4,828);return;}
            var lift=Sim.Lift;
            if(chapter==0)
            {
                if(frame<16)return;
                if(frame==16)Warp(Rules.layout.At("Lift",0,.89f),0,-13);
                if(frame==40)
                {
                    Require(Stage.Reflecting && Stage.TestActor(LocalId).activeInHierarchy,"Собственное отражение");
                    Shot("Mirror");
                }
                if(frame<46)return;
                for(int i=1;i<=3;i++)
                {
                    friend=Sim.Join(new Profile{id="seeker"+i,alias="Пассажир "+i});
                    friend.Warp(Rules.layout.At("Lift",i*1.683f-3.52f,-4.41f-i*.437f),0);
                }
                Angle();OperateLift();Next();return;
            }
            string part=chapter==1?"Trip":"Return";
            if(lift.stage!=lastStage){lastStage=lift.stage;Phase();}
            switch(lift.stage)
            {
                case Passage.Ground:
                    if(n==0)
                    {
                        Frames(part+"-Button",.319f,1.507f,2.77f);
                        Require(age<4,"Трёхсекундное удержание");return;
                    }
                    if(chapter==1)
                    {
                        if(frame==1)
                        {
                            Require(Sim.Away && !Sim.Power,"Прибытие и обесточивание");
                            Warp(Rules.layout.At("Lift",0,2.674f),180,11);
                            friend.Warp(Sim.Plan.Start.p,180);
                        }
                        if(frame==12)Shot("Unlit");
                        if(frame==14)Sim.Raid.powered=true;
                        if(frame==26)Shot("Power");
                        if(frame==32){OperateLift();Next();}
                    }
                    else if(frame>26)
                    {
                        Require(!Sim.Away && friend.record.hp==1 && Sim.Run.level==2,"Подъём, опоздание и воскрешение");
                        Shot("Returned");Done();
                    }
                    break;
                case Passage.Announcing:
                    if(frame==1)
                    {
                        injected.held=0;
                        if(chapter==1)Warp(Rules.layout.At("Lift",.11f,1.952f),180,6);
                        else Warp(Rules.layout.At("Lift",0,2.31f),180,5);
                    }
                    Frames(part+"-Wait",.355f);
                    if(frame==24)Sim.Advance(lift.Left+.04f);
                    break;
                case Passage.Countdown:
                    if(chapter==1)
                    {
                        if(frame==7)Shot("Countdown");
                        if(frame==9)Sim.Advance(7.237f);
                        if(frame==24)Shot("Danger");
                        if(frame==25)Sim.Advance(lift.Left+.002);
                    }
                    else if(frame==14)Sim.Advance(lift.Left+.002);
                    break;
                case Passage.Pull:
                    if(frame==1)for(int i=1;i<=3;i++)Sim.Players[i].handType=i;
                    if(lift.Fraction>.34f && lift.Fraction<.75f)
                    {
                        var hands=Stage.GripTest();
                        Require(hands.count==3 && hands.span<.165f,"Три захвата игрока "+hands.count+" / "+hands.span);
                    }
                    Frames("Ghosts",.08f,.23f,.31f,.447f,.61f,.783f,.917f,1.016f);
                    break;
                case Passage.Closing:
                    fraction=0;
                    Frames(part+"-Close",.27f,.47f,.756f);
                    break;
                case Passage.Travel:
                    bool glass=chapter==2 && age>1.45f && age<3;
                    injected.yaw=glass?0:180;injected.pitch=glass?-12:16;
                    injected.strafe=age<.32f?.52f:0;
                    injected.held=age>.55f && age<1.17f?Buttons.Crouch:0;
                    Require(Rules.layout.InCabin(Me.p),"Границы кабины");
                    foreach(var q in World.players)
                        if(q.Id!=LocalId)Sim.ReportLoaded(q.Id,World.levelSerial,Mathf.Clamp01(age*.416f));
                    Frames(part+"-Move",.173f,.749f,1.205f,1.86f,2.65f,3.54f);
                    break;
                case Passage.Opening:
                    Frames(part+"-Open",.107f,.49f,.69f);
                    break;
            }
        }

        int simultaneousReturns;
        void RescueCheck()
        {
            if(IsMenu){if(frame==15)NewQA(2,841);return;}
            if(chapter==0)
            {
                if(frame<12)return;
                friend=Sim.Join(new Profile{id="rescue",alias="Маяк"});
                friend.Warp(V.FromBlender(Rules.layout.start),0);
                Sim.Die(friend);
                var soul=Sim.Drops.First(d=>d.item.kind==Kind.Soul);
                Sim.Drops.Remove(soul);
                Me.Bag.Add(soul.item,Sim.StackSize);
                Warp(Sim.ArcadePoint(.278f,0,-1.906f),0);
                AimAt(Rules.layout.At("Arcade",0,-.415f,1.16f));
                Next();return;
            }
            if(chapter==1)
            {
                if(frame==11)
                {
                    Shot("Ready");Require(Sim.Aim(Me)?.key==ActionId.Resurrect,"Аппарат");
                    injected.down=Buttons.Interact;age=0;
                }
                var state=Stage.RecallState();
                Require(!state.duplicate,"Одна видимая душа, без двойника в руках");
                if(state.socket)Require(state.distance<.002f,"Центр гнезда лотка");
                if(frame>11)Frames("Insert",.08f,.29f,.42f,.559f,.775f);
                if(age>1.16f){Require(World.tray!=null && !World.arcade.Used && state.socket,"Душа в аппарате");Next();}
                return;
            }
            if(chapter==2)
            {
                if(frame==1){AimAt(Sim.ArcadePoint(-.25f,1.31f,-.419f));injected.down=Buttons.Interact;}
                Frames("Needle",.117f,.325f,.475f,.574f,.664f,.97f,1.27f,1.64f,2.14f);
                if(age>2.75f)
                {
                    Require(friend.Alive && Me.record.hp==75 && friend.record.hp==10,"HP после возвращения");
                    Sim.Die(friend);Sim.Die(Me);Next();
                }
                return;
            }
            if(chapter==3)
            {
                if(Sim.Lift.stage==Passage.Recall && Sim.Lift.Fraction>.49f && Sim.Lift.Fraction<.81f)
                {
                    var hands=Stage.GripTest();
                    Require(hands.count==2 && hands.span<.165f,"Обхват двух душ "+hands.count+" / "+hands.span);
                }
                simultaneousReturns=Mathf.Max(simultaneousReturns,Stage.RecallState().flying);
                Frames("Recall",.363f,.87f,1.44f,2.04f,2.575f,3.094f);
                if(age>3.87f)
                {
                    Require(friend.record.hp==1 && Me.record.hp==1,"Автовоскрешение");
                    Debug.Log("ABYSS simultaneous soul returns "+simultaneousReturns);
                    Require(simultaneousReturns==2,"Две души летят одновременно");
                    Done();
                }
            }
        }
    }
}
#endif
