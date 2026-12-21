#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal float SeatLoad(int j)=>cushions[j] && cushionKeys[j]>=0?
            cushions[j].GetBlendShapeWeight(cushionKeys[j])*.01f:-1;
    }
    public sealed partial class GameApp
    {
        int seatItem;
        void PickEmotion(int index,bool choose)
        {
            if(choose)
            {
                Require(direction==index,"Сектор колеса "+direction+" вместо "+index);
                Shot((Me.Seated?"Chair":"Stand")+"Wheel"+index);
                wheel=false;
                injected.choice=Choice.Gesture;
                injected.arg=direction;
            }
            else
            {
                wheel=true;
                float angle=index*Mathf.PI/2;
                HitUI(129*Mathf.Sin(angle),-129*Mathf.Cos(angle));
            }
        }

        void SeatReview()
        {
            if(IsMenu){if(frame==15)NewQA(5);return;}
            if(chapter==0)
            {
                if(frame<10)return;
                seatItem=Me.Held.id;
                Next();return;
            }
            if(chapter<=5)
            {
                int seat=chapter-1,gesture=seat%4;
                if(n==0)
                {
                    if(frame==1)
                    {
                        V toward=V.Look(180-Sim.Layout.zones[Sim.Layout.SeatId(seat)][3]);
                        Approach(ActionId.Seat,seat,toward*1.06f);
                        Angle(true);
                    }
                    if(frame==10){Use(ActionId.Seat);Phase();}
                    return;
                }
                if(n==1)
                {
                    if(Me.Seated){injected.yaw=Me.seatYaw;injected.pitch=0;}
                    Frames($"Sit{seat}",.12f,.29f,.49f,.65f,.92f);
                    if(age<1.04f)return;
                    Require(Me.Seated && Me.seat==seat && !Me.Busy,"Посадка "+seat);
                    Require(!Stage.FirstPerson,"Вид со спины на месте "+seat);
                    Require(Stage.SeatLoad(seat)>.94f,"Прогиб сиденья "+seat+" / "+Stage.SeatLoad(seat));
                    Phase();return;
                }
                if(n==2 || n==3)
                {
                    float sign=n==2?-1:1;
                    injected.yaw=Me.seatYaw+sign*Mathf.Min(121,age*191);
                    if(age>.73f)
                    {
                        Require(Mathf.Abs(V.Wrap(Me.yaw-Me.seatYaw)-sign*85)<.02f,"Поворот сидя");
                        if(Stage.FirstPerson)Debug.Log($"ABYSS camera near wall {seat} / {sign}");
                        Shot($"Side{seat}-{n}");
                        injected.yaw=Me.seatYaw;
                        Phase();
                    }
                    return;
                }
                if(n==4)
                {
                    if(frame==4){if(suite=="gestures")Angle();else Angle(true,true);}
                    if(frame==14)PickEmotion(gesture,false);
                    if(frame==15){PickEmotion(gesture,true);Phase();}
                    return;
                }
                if(n==5)
                {
                    if(frame==8)Require(Me.Emoting && Me.Seated,"Эмоция сидя "+gesture);
                    Frames($"Act{seat}",.19f,.43f,.68f,.942f,1.301f,1.549f,1.715f,2.13f,2.52f);
                    if(age<(seat==4?.923f:gesture==2?2.583f:1.88f))return;
                    if(seat==4)Require(Me.Emoting,"Прервать движение рук вставанием");
                    else Require(!Me.Emoting && Me.Seated,"Закончить жест");
                    if(seat%3==2)injected.forward=1;
                    else injected.down=seat%3==0?Buttons.Interact:Buttons.Jump;
                    Phase();return;
                }
                if(n==6)
                {
                    injected.forward=0;
                    Frames($"Rise{seat}",.146f,.32f,.512f,.73f,1.143f);
                    if(age<1.269f)return;
                    Require(!Me.Seated && !Me.Busy && !Me.Emoting && Me.Held?.id==seatItem,"Встать с тем же предметом "+seat);
                    Next();
                }
                return;
            }
            if(n>=4){Done();return;}
            if(frame==1){Warp(new V(.05f,0,-2.16f),10,0);Angle(false,suite!="gestures");}
            if(frame==14)PickEmotion(n,false);
            if(frame==15){PickEmotion(n,true);age=0;}
            if(frame<=15)return;
            if(frame==22)Require(Me.Emoting && !Me.Seated && Me.pose==(Pose)((int)Pose.Wave+n),"Эмоция стоя "+n);
            Frames($"Emote{n}",.19f,.433f,.672f,.918f,1.223f,1.531f,1.82f,2.251f,2.517f);
            if(age>(n==2?2.937f:2.271f))
            {
                Require(!Me.Emoting && Me.Held?.id==seatItem,"Конец жеста стоя "+n);
                Phase();
            }
        }
    }
}
#endif
