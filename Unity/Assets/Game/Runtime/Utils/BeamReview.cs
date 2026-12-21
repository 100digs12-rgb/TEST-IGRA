#if ABYSS_QA
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        Drop subject;
        void BeamReview()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            if(chapter==0)
            {
                if(frame<12)return;
                Angle();
                Config.fov=75;
                Warp(new V(0,0,-2.36f),0);
                Me.record.bag=new InventoryState();
                subject=Sim.Scatter(Sim.Run.New(Kind.Potion,2),new V(.16f,.805f,1.81f),new V(.22f,.093f,.346f));
                Next();return;
            }
            if(chapter==1)
            {
                AimAt(subject.p);
                if(age<1.6f || !subject.resting && age<7)return;
                Require(subject.resting,"Флакон не уснул");
                Require(Sim.BeamAim(Me)?.index==subject.item.id,"Цель для луча");
                Require(WithoutGraphics || Stage.BeamCount==0 && !Stage.LeftVisible && !Stage.RightVisible,"Пустые руки");
                Shot("Focus");
                injected.held=injected.down=Buttons.Use;Next();return;
            }
            if(chapter==2)
            {
                if(n==0 && age>.21f)
                {
                    Require(subject.grabber==Me.Id,"Захват флакона");
                    Require(WithoutGraphics || Stage.FacingTarget(subject.p.U())>.94f,"Ладонь направлена на предмет внизу");
                    Shot("Ground");
                    injected.pitch=-4;
                    n++;
                }
                if(n==1 && age>.76f)
                {
                    Shot("Reach");
                    injected.wheel=-5;
                    n++;
                }
                if(n==2 && age>1.3f)
                {
                    Require(WithoutGraphics || Stage.BeamCount==1 && Stage.RightVisible && !Stage.LeftVisible,"Луч возле ладони");
                    Require(WithoutGraphics || Stage.FacingTarget(subject.p.U())>.94f,"Тыл перчатки к камере");
                    Shot("Pull");
                    injected.wheel=3;Angle(true);n++;
                }
                if(n==3 && age>1.94f)
                {
                    Require(V.Distance(Me.Eye(Rules),subject.p)>2.7f && (WithoutGraphics || Stage.BeamCount==1),"Отдаление предмета");
                    Shot("Back");
                    Angle();injected.pitch=23;n++;
                }
                if(n==4 && age>2.46f)
                {
                    Require(WithoutGraphics || Stage.FacingTarget(subject.p.U())>.94f,"Ладонь направлена на предмет наверху");
                    Shot("Above");injected.pitch=0;injected.wheel=-11;n++;
                }
                if(n==5 && Me.pose==Pose.Catch)
                {
                    Require(Me.Held?.id==subject.item.id && Me.catchAxis.Sqr>.99f,"Захват из текущего положения");
                    injected.held=0;Next();
                }
                if(age>3.9f)Require(false,"Не взяли флакон");
                return;
            }
            if(chapter==3)
            {
                Frames("Catch",.033f,.093f,.157f,.235f,.51f);
                if(age<.71f)return;
                Require(WithoutGraphics || Stage.BeamCount==0 && Stage.RightVisible && Stage.LeftVisible,"Обычный хват");
                Require(!Sim.Drops.Any() && Me.Held?.id==subject.item.id,"Переход в руки");
                injected.down=Buttons.Drop;injected.pitch=-15;
                Next();return;
            }
            if(chapter==4)
            {
                var d=Sim.FindDrop(subject.item.id);
                if(d!=null)AimAt(d.p);
                Frames("Toss",.06f,.128f,.249f,.416f,.615f,.851f,1.32f,2.4f);
                if(age<2.5f || d!=null && !d.resting && age<8)return;
                Require(d!=null && d.resting && d.spin.Sqr==0,"Падение и покой");
                SkipLift();
                Next();return;
            }
            if(chapter==5)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                Isolate();
                var f=Sim.Plan;
                Warp(f.toy.WithY(0)+f.ToyLook*3.54f,0);AimAt(f.toy.WithY(.348f));
                Next();return;
            }
            if(chapter==6)
            {
                if(frame<16)return;
                Require(Sim.BeamItem(Sim.BeamAim(Me))==Sim.Raid.toy && Sim.Hunted==0,"Игрушка в куче");
                Shot("Toy-Focus");
                injected.down=injected.held=Buttons.Use;Next();return;
            }
            if(chapter==7)
            {
                if(n==0 && age>.243f)
                {
                    Require(Me.pose==Pose.Tether && Me.committed && Sim.Raid.toy==null && Sim.Hunted==Me.Id &&
                        Me.Bag.carry==null && Sim.FindDrop(Me.poseArg)?.grabber==Me.Id,"Погоня при захвате игрушки, до подбора");
                    n++;injected.pitch=1;
                }
                if(n==1 && age>.721f)
                {
                    Shot("Toy-Hunt");injected.wheel=-11;n++;
                }
                if(age<1.74f)return;
                injected.held=0;
                Require(Me.Bag.carry?.kind==Kind.Toy && Sim.Hunted==Me.Id && Sim.Raid.carrier==Me.Id,"Игрушка в двух руках");
                Shot("Toy-Carry");Next();return;
            }
            if(chapter==8)
            {
                if(frame==1)injected.down=Buttons.Drop;
                if(age<.543f)return;
                Require(Sim.Raid.carrier==0 && Sim.Hunted==Me.Id && Sim.Drops.Count(d=>d.item.kind==Kind.Toy)==1,
                    "После броска погоня продолжается");
                Done();
            }
        }
    }
}
#endif
