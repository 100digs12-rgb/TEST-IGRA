#if ABYSS_QA
using System;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        int examined,nearWalls,insideBarriers,behindModel;
        float offsetPeak;
        Vector3 plantedLeft,plantedRight;
        void GaitCheck()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            if(chapter==0)
            {
                if(frame<10)return;
                Warp(new V(.38f,0,-1.47f),0);
                Angle(true);injected.held=Buttons.Crouch;Next();return;
            }
            if(chapter==1)
            {
                if(age<.64f)return;
                var actor=Stage.TestActor(LocalId);
                var l=actor.Part("BootL").position;
                var r=actor.Part("BootR").position;
                if(stepIndex==0)
                {
                    Shot("Crouch-"+n);plantedLeft=l;plantedRight=r;stepIndex++;
                }
                Require(Me.low>.99f && Vector3.Distance(l,plantedLeft)<.002f &&
                    Vector3.Distance(r,plantedRight)<.002f,"Стопы в приседе "+n);
                if(age<1.37f)return;
                if(n<4){Phase();Me.record.skin=n;return;}
                Me.record.skin=0;injected.held=0;injected.forward=1;Next();return;
            }
            if(chapter==2)
            {
                if(age>.42f)injected.held=Buttons.Run;
                if(age>.78f){injected.forward=0;injected.held=0;}
                Frames("WalkRun",.24f,.45f,.5f,.56f,.71f,.81f,.95f);
                if(age>1.17f){injected.yaw=23;Next();}
                return;
            }
            if(chapter>=4)
            {
                var s=Rules.layout.stairs;
                bool upper=chapter<=5,down=chapter%2==0;
                int index=upper?0:1;
                float run=s.run[index],top=upper?0:-s.steps[0]*s.rise;
                if(frame==1)
                {
                    float d=down?.24f:run-.24f;
                    var point=upper?new V(s.top[0]+d,0,s.top[1]):
                        new V(s.top[0]+s.run[0]+s.width*.5f,top,s.top[1]+s.width*.5f+d);
                    Warp(point.WithY(Sim.map.Terrain(point)),(upper?90:0)+(down?0:180),down?-29:14);
                    Angle(true);injected.forward=.27f;
                    return;
                }
                float along=upper?Me.p.x-s.top[0]:Me.p.z-s.top[1]-s.width*.5f;
                float t=along*s.steps[index]/run;
                if(age>.19f && t>1 && t<s.steps[index]-1 && !Stage.FirstPerson && Me.grounded)
                {
                    int tread=Mathf.FloorToInt(t);
                    var ankle=Stage.TestActor(LocalId).Part(tread%2==0?"BootL":"BootR");
                    float error=Mathf.Abs(ankle.position.y-(top-(tread+.5f)*s.rise+.102f));
                    if(error>.03f && error>offsetPeak)Debug.Log($"ABYSS contact {t:F3} {ankle.position:F3} {Me.p}");
                    offsetPeak=Mathf.Max(offsetPeak,error);
                    if(stepIndex++==14)Shot("Stairs-"+chapter);
                }
                if(down?along>run-.22f:along<.22f)
                {
                    Debug.Log($"ABYSS Stair {chapter} samples={stepIndex} ankle={offsetPeak:F4}");
                    Require(stepIndex>2 && offsetPeak<.035f,"Опора на ступени "+chapter);
                    offsetPeak=0;injected.forward=0;
                    if(chapter==7)Done();else Next();
                }
                else Require(age<8,"Проход по маршу "+chapter);
                return;
            }
            if(age<.23f)return;
            var body=Stage.TestActor(LocalId).transform;
            if(stepIndex==0)
            {
                Require(Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y,0))<1 && Mathf.Abs(Me.yaw-23)<1,"Малый поворот");
                Shot("Look");injected.yaw=125;stepIndex++;
            }
            if(age>.92f)
            {
                Require(Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y,125))<2,"Поворот корпуса");
                Shot("Turn");Next();
            }
        }
        void ObserveLens()
        {
            var a=Stage.eye.transform.position.Sim();
            bool obstructed=Sim.map.Blocked(a-V.Up*.025f,.05f,.045f);
            float head=Me.Eye(Rules).y;
            float body=V.Distance(a,new V(Me.p.x,Math.Clamp(a.y,Me.p.y+.25f,head-.099f),Me.p.z));
            examined++;
            if(Stage.FirstPerson)nearWalls++;
            if(obstructed && ++insideBarriers<=3)
                Debug.Log($"ABYSS camera intersects {chapter} / {n} @ {age:F3}s   camera={a}, p={Me.p}");
            if(!Stage.FirstPerson && body<.451f && ++behindModel<=3)
                Debug.Log($"ABYSS camera too close {chapter} / {n} @ {age:F3}s   {body:F2}m");
        }
        void MeasureSight(string name,V point)
        {
            var at=Stage.eye.WorldToViewportPoint(point.U());
            var miss=Vector2.Distance(new Vector2(at.x,at.y),Vector2.one*.5f);
            offsetPeak=Mathf.Max(offsetPeak,miss);
            Debug.Log(FormattableString.Invariant($"ABYSS aim {name} {at.x:F4}/{at.y:F4}, offset {miss:F4}"));
            Shot(name);
        }
        void CameraReview()
        {
            if(IsMenu){if(frame==15)NewQA(2);return;}
            if(chapter==0)
            {
                if(frame<10)return;
                Warp(new V(.38f,0,-1.47f),8,-1);
                Angle();Next();return;
            }
            if(frame>2)ObserveLens();
            if(chapter==1)
            {
                // In this fixture, time stamps represent the real transitions of V.
                if(frame==1)
                {
                    if(n==3){Angle();Input.view.Press(Now);}
                    else if(n==1||n==2)Input.view.Press(Now);
                    else {Input.view.Press(Now-.16d);Input.view.Release(Now);}
                }
                if(n==1 && stepIndex==0 && age>.93f)
                {Shot("Facing");Input.view.Release(Now);stepIndex++;}
                if(n==2 && stepIndex==0 && age>.412f)
                {Input.view.Release(Now);stepIndex++;}
                if(n==3 && stepIndex==0 && age>.78f)
                {
                    Input.view.Action(Now);injected.down=Buttons.Fire;stepIndex++;
                }
                if(n==3 && stepIndex==1 && age>1.17f)
                {Input.view.Release(Now);stepIndex++;}
                Input.view.Update(Now);
                if(n==0 && frame==22)Shot("Behind");
                if(age>(n==0?.62f:n==2?1.026f:1.55f))
                {
                    if(n<3){Phase();return;}
                    if(Me.attackCooldown>0)return;
                    Require(!Input.view.front && !Input.view.back,"Вид после действия");
                    Warp(new V(.05f,Sim.Layout.lower,7.61f),0);
                    AimAt(World.enemies[0].Center);
                    Angle(true);Next();
                }
                return;
            }
            if(chapter==2)
            {
                if(frame==17)
                {
                    var r=Sim.Trace(Me,20,false);
                    Require(r.enemy==World.enemies[0],"Видимость мишени");
                    MeasureSight("Target",r.End);injected.down=Buttons.Fire;
                }
                if(age>.861f)
                {
                    Require(World.enemies[0].series>0,"Попадание");
                    Warp(new V(.08f,0,-1.7f),0);
                    friend=Sim.Join(new Profile{alias="Зюйд"});
                    friend.Warp(new V(.09f,0,2.38f),180);
                    AimAt(friend.Eye(Rules));Next();
                }
                return;
            }
            if(chapter==3)
            {
                if(frame==14)MeasureSight("Friends",friend.Eye(Rules));
                if(frame==17){Sim.Leave(friend.Id);Approach(ActionId.Bottle,1);}
                if(frame==34)
                {
                    var mark=Sim.Aim(Me);
                    Require(mark?.key==ActionId.Bottle,"Прицел на товаре");
                    MeasureSight("Shop",mark.center);
                }
                if(frame==36){Approach(ActionId.Lift);}
                if(frame==54)
                {
                    var mark=Sim.Aim(Me);
                    Require(mark?.key==ActionId.Lift,"Наведение на кнопку");
                    MeasureSight("Button",mark.center);
                    Next();
                }
                return;
            }
            if(chapter==4)
            {
                var spots=new[]{new V(.17f,0,-1.65f),new V(-2.87f,0,4.52f),new V(1.25f,0,9.82f),
                    new V(-6.07f,0,-5.42f),new V(-1.68f,-3.837f,-3.175f),new V(-.136f,-4.4f,11.38f)};
                if(frame==1)
                {
                    var site=spots[n];
                    site.y=Sim.map.Terrain(site);
                    Warp(site,0);
                    Config.fov=(n%2==0?105:68);
                    age=0;
                }
                injected.yaw=age*152;
                injected.pitch=81*Mathf.Sin(age*5.49f);
                Frames("Spot"+n,.219f,.559f,.83f,1.161f,1.408f,1.689f,1.96f,2.325f);
                if(age>=2.427f)
                {
                    if(n<spots.Length-1){Phase();return;}
                    Debug.Log(FormattableString.Invariant($"ABYSS camera | {examined} frames | first {nearWalls} | inside {insideBarriers} | body {behindModel} | aim {offsetPeak:F5}"));
                    Require(insideBarriers==0 && behindModel==0 && offsetPeak<.005f,"Стены, герой и линия прицела");
                    Done();
                }
            }
        }
    }
}
#endif
