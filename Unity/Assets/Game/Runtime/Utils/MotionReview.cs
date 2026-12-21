#if ABYSS_QA
using System.Linq;
using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class GameApp
    {
        bool leading,stepSeen,airSeen;
        Vector3 markL,markR;
        float slide,anglePeak;
        int contacts;
        Abyss.Core.Space.Ramp metal;
        void MotionReview()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            var r=Stage.Principal;
            if(chapter==0)
            {
                if(frame<16)return;
                Angle(true);Next();return;
            }
            if(chapter==1)
            {
                if(frame==1)
                {
                    Me.record.skin=n;
                    Warp(new V(.22f,0,-1.23f),0);
                    leading=stepSeen=false;anglePeak=0;
                    return;
                }
                if(r==null || age<.37f)return;
                var g=r.gait;
                bool squat=n%2==1;
                if(squat)injected.held=Buttons.Crouch;
                if(stepIndex==0)
                {
                    markL=r.model.Part("BootL").position;
                    markR=r.model.Part("BootR").position;
                    injected.yaw=32;stepIndex++;return;
                }
                if(age<.681f)
                {
                    leading|=g.Head>g.Shoulders+.2f && g.Shoulders>g.Chest+.2f && g.Chest>g.Hips+.2f;
                    Require(!g.Stepping && Abs(DeltaAngle(0,r.model.transform.eulerAngles.y))<1,"Поворот до порога");
                    return;
                }
                if(stepIndex==1)
                {
                    Require(leading,"Последовательная реакция тела "+n);
                    if(!squat)Require(Vector3.Distance(markL,r.model.Part("BootL").position)<.01f &&
                        Vector3.Distance(markR,r.model.Part("BootR").position)<.01f,"Неподвижные стопы "+n);
                    injected.yaw=90;stepIndex++;return;
                }
                if(g.Stepping)
                {
                    stepSeen=true;
                    anglePeak=Max(anglePeak,Max(Abs(g.Head),Abs(g.Chest)));
                }
                if(age>1.18f && stepIndex==2)
                {
                    Require(stepSeen && Abs(DeltaAngle(90,r.model.transform.eulerAngles.y))<1,"Шаг на 90° "+n);
                    Shot("Quarter"+n);injected.yaw=-90;stepIndex++;stepSeen=false;return;
                }
                if(age>1.32f && stepIndex==3){Shot("About"+n);stepIndex++;}
                if(age<2.1f)return;
                Require(stepSeen && Abs(DeltaAngle(-90,r.model.transform.eulerAngles.y))<1 && anglePeak<76,"Шаг на 180° "+n);
                Debug.Log($"ABYSS turns skin={n}, lead={leading}, yawLimit={anglePeak:F2}");
                injected.held=0;
                if(n<4)Phase();else Next();
                return;
            }
            if(chapter==2)
            {
                if(frame==1)
                {
                    Warp(new V(-.055f,Rules.layout.lower,7.58f),0);
                    injected.strafe=.89f;Me.record.skin=0;
                    markL=Vector3.zero;contacts=0;slide=0;return;
                }
                if(r==null)return;
                float phase=Repeat(Me.stride,1);
                var foot=r.model.Part("BootL").position;
                if(age>.29f && age<.756f && phase>.55f && phase<.98f && !Stage.FirstPerson)
                {
                    if(markL!=Vector3.zero)
                    {
                        slide=Max(slide,Vector3.Distance(markL,foot));
                        contacts++;
                    }
                    markL=foot;
                }
                else markL=Vector3.zero;
                if(age>.76f && stepIndex==0)
                {
                    Debug.Log($"ABYSS strafe supports={contacts}, drift={slide:F5} m");
                    Require(contacts>1 && slide<.018f,"Скольжение при шаге в сторону");
                    Shot("Strafe");injected.strafe=0;injected.forward=-1;stepIndex++;
                }
                if(age>1.07f && stepIndex==1){injected.forward=1;injected.down=Buttons.Jump;stepIndex++;}
                if(age>1.34f && stepIndex==2){airSeen=!Me.grounded;Shot("Jump");stepIndex++;}
                if(age>1.74f)injected.forward=0;
                if(age<2.27f)return;
                Require(airSeen && Me.grounded,"Прыжок с разворота");
                Angle();SkipLift();Next();return;
            }
            if(chapter==3)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                metal=Sim.map.Ramps.First(m=>m.end.y>m.start.y+.5f);
                Angle(true);Next();return;
            }
            if(chapter==4)
            {
                bool climb=n==0;
                if(frame==1)
                {
                    var q=climb?metal.start+metal.dir*.21f:metal.end-metal.dir*.21f;
                    Warp(q.WithY(Sim.map.Terrain(q)),metal.dir.Heading+(climb?0:180),climb?4:-15);
                    injected.forward=.55f;contacts=0;offsetPeak=0;return;
                }
                float along=V.Dot(Me.p-metal.start,metal.dir);
                float index=along*16/metal.length;
                if(age>.23f && index>1 && index<15 && Me.grounded && r!=null && !Stage.FirstPerson)
                {
                    int tread=FloorToInt(index);
                    var ankle=r.model.Part((tread&1)==0?"BootL":"BootR");
                    float target=metal.start.y+(tread+1)*GalleryLayout.Rise+Rules.motion.ankle_m;
                    offsetPeak=Max(offsetPeak,Abs(ankle.position.y-target));
                    if(++contacts==17)Shot("Foundry"+n);
                }
                if(climb?index>=15.3f:index<=.7f)
                {
                    Debug.Log($"ABYSS metal {n}, samples={contacts}, ankle={offsetPeak:F5}");
                    Require(contacts>=3 && offsetPeak<.035f,"Опора на железной лестнице "+n);
                    if(climb)Phase();else Done();
                }
                else Require(age<7,"Проход по железной лестнице "+n);
            }
        }
    }
}
#endif
