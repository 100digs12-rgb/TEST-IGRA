#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class GameApp
    {
        int poured,grips,serveSteps;
        float dishError,ladleError,flowError,peakHandle;
        void ServiceReview()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            var shop=Sim.Shop;
            if(chapter==0)
            {
                if(frame==6)
                {
                    Me.record.bag=new InventoryState();
                    Sim.Coins(5000);
                    for(int i=0;i<3;i++)shop.soup[i]=3;
                    Approach(ActionId.Bottle,4);Angle();
                }
                if(age>2.65f){Shot("Wares");Next();}
                return;
            }
            int size=n%3;
            if(frame==1)
            {
                Approach(ActionId.Soup,size);
                serveSteps=Stage.Serving().steps;
                poured=grips=0;
                dishError=ladleError=flowError=0;
            }
            if(frame==12)
            {
                Use(ActionId.Soup);
                return;
            }
            if(frame<13)return;
            if(shop.preparing!=null)
            {
                float t=shop.service;
                var pose=Stage.Serving();
                if(t>=.846f && t<2.964f) {dishError=Max(dishError,pose.left);grips++;}
                if(t>1.653f && t<2.323f && pose.right>ladleError){ladleError=pose.right;peakHandle=t;}
                if(pose.stream)
                {
                    poured++;
                    var gap=pose.lip-pose.bowl;
                    if(gap.y<=0)flowError=1;
                    flowError=Max(flowError,new Vector2(gap.x,gap.z).magnitude);
                }
                if(n<3)
                {
                    if(t>1.17f && t<2.46f)AimAt(Sim.Layout.At("Chef",-.841f,-.689f,1.399f));
                    if(t>=2.46f)AimAt(Sim.Layout.At("Chef",Sim.Layout.soup_x[size]+.217f,-.82f,1.377f));
                    Frames("Order"+n,.254f,.763f,1.107f,1.601f,1.825f,2.067f,2.308f,2.641f,2.974f,3.124f,3.49f);
                }
                return;
            }
            if(age<3.96f)return;
            Require(shop.ready[n]?.variant==size,"Готовая порция "+n);
            Require(shop.soup[size]==2-n/3,"Остаток мисок "+n);
            int steps=Stage.Serving().steps-serveSteps;
            Debug.Log($"ABYSS cook {n} steps={steps} hold={grips} stream={poured} bowl={dishError:F4} handle={ladleError:F4}@{peakHandle:F3}s flow={flowError:F4}");
            Require(steps>=2 && grips>=8 && poured>0,"Шаги, выдача и розлив "+n);
            Require(dishError<.035f && ladleError<.035f,"Кисть у миски и половника "+n);
            Require(flowError<Rules.layout.radii[size]*.8f,"Струя попадает в миску "+n);
            if(n==8){Shot("Nine");Done();}else Phase();
        }
    }
}
#endif
