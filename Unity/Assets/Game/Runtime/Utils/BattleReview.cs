#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        void BattleReview()
        {
            if(IsMenu){if(frame==15)NewQA(3);return;}
            if(chapter==0)
            {
                if(frame<13)return;
                Warp(new V(-.055f,Rules.layout.lower,7.58f),0);
                Angle(false);
                Next();return;
            }
            var e=World.enemies[0];
            if(chapter==1)
            {
                if(n>=10){Next();return;}
                if(frame==1)
                {
                    var w=Sim.Run.New(Kind.Staff,n==0?-1:(n-1)%4,(School)(n==0?0:(n-1)%5));
                    bool ultimate=n>5;
                    if(ultimate)w.weapon.level=30;
                    Me.record.bag=new InventoryState();Me.Bag.Add(w,5);
                    Me.record.charge=ultimate?1:.1f*n;
                    AimAt(e.Center);
                    injected.down=ultimate?Buttons.Use:Buttons.Fire;
                    if(n==1)injected.held=Buttons.Fire;
                    age=0;
                }
                Frames("Strike"+n,.13f,.256f,.34f,.452f,.514f,.559f,.615f,.754f,1.016f);
                if(n==1 && age>.419f)injected.held=0;
                if(age>1.307f)
                {
                    Require(Me.combo==n+2,"Серия "+n+" ×"+Me.combo);
                    Phase();
                }
                return;
            }
            if(chapter==2)
            {
                if(n>=3){Done();return;}
                if(frame==1)
                {
                    if(friend==null)friend=Sim.Join(new Profile{id="friend",alias="Маяк"});
                    friend.Warp(new V(.39f,Rules.layout.lower,14.61f),180);
                    friend.record.hp=7;
                    Me.record.hp=n==0?57:96;
                    var w=Sim.Run.New(Kind.Staff,n==0?0:3,School.Heal);
                    w.weapon.level=30;
                    Me.record.bag=new InventoryState();Me.Bag.Add(w,5);
                    Me.record.charge=1;
                    AimAt(friend.Eye(Rules));
                    Angle(n==2);
                    age=0;injected.down=Buttons.Use;
                }
                Frames("Channel"+n,.046f,.151f,.261f,.407f,.59f,.817f,.895f,1.009f,1.148f,1.426f,1.673f,1.901f,2.073f,2.307f);
                if(age>2.993f)
                {
                    Require(friend.record.hp>7 && Me.record.hp>=(n==0?62:99) && World.spirits.Count==0,"Духи "+n);
                    Phase();
                }
            }
        }
    }
}
#endif
