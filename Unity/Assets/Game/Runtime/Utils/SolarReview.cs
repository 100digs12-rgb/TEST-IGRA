#if ABYSS_QA
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        bool solarFired;
        void SolarReview()
        {
            if(IsMenu){if(frame==15)NewQA(1);return;}
            if(chapter==0)
            {
                if(frame<16)return;
                Warp(new V(-.055f,Rules.layout.lower,7.58f),0);
                Angle(true);Next();return;
            }
            if(n>=3){Done();return;}
            if(frame==1)
            {
                var weapon=Sim.Run.New(Kind.Staff,3,School.Fire);
                weapon.weapon.level=30;
                Me.record.bag=new InventoryState();Me.Bag.Add(weapon,5);
                Me.record.charge=1;Me.attackCooldown=0;
                AimAt(World.enemies[0].Center);
                age=0;solarFired=false;
            }
            if(age>.62f && !solarFired){injected.down=Buttons.Use;solarFired=true;}
            Frames("Solar"+n,.421f,.61f,.83f,.951f,1.08f,1.119f,1.171f,1.222f,
                1.263f,1.283f,1.31f,1.36f,1.412f,1.49f,1.54f,1.659f,1.775f,
                1.885f,2.1f,2.33f,2.745f,3.126f);
            if(age>3.751f)Phase();
        }
        void PoseSun()
        {
            if(chapter<1 || n>2 || World.enemies.Count==0)return;
            var origin=Me.Eye(Rules).U();
            var target=World.enemies[0].Center.U();
            var reach=(target-origin).normalized;
            var center=Vector3.Lerp(origin+reach*.815f,target-reach*.548f,
                Mathf.Clamp01((age-1.105f)/.322f));
            var pos=n==0?new Vector3(3.568f,.46f,.65f):
                n==1?new Vector3(-2.058f,1.382f,-1.19f):new Vector3(1.257f,1.032f,1.417f);
            var camera=Stage.eye;
            camera.transform.position=center+pos;
            camera.transform.LookAt(center+Vector3.up*.005f);
            camera.fieldOfView=n==0?48:n==1?39:47;
            camera.nearClipPlane=.62f;
        }
    }
}
#endif
