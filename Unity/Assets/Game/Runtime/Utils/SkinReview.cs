#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
namespace Abyss
{
    public sealed partial class GameApp
    {
        void SkinCheck()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            if(chapter==0)
            {
                if(frame==11)
                {
                    Me.skins=31;Sim.Run.radio=true;
                    Warp(new V(-.88f,0,-.188f),13);
                    Angle(true);Next();
                }
                return;
            }
            if(chapter==1)
            {
                if(n>=5)
                {
                    injected.held=0;
                    Angle(false);
                    Next();
                    return;
                }
                if(frame==1)
                {
                    Me.record.skin=n;
                    Me.record.team=n;
                    Me.record.bag=new InventoryState();
                    injected.held=0;age=0;
                }
                if(age>.62f && age<.87f && Me.Held==null)Me.Bag.Add(Sim.Run.New(Kind.Staff,n%4,(School)n),5);
                if(age>.88f)injected.held=Buttons.Radio;
                if(age>2.65f)injected.held=0;
                Frames("Skin"+n,.24f,.69f,1.22f,1.76f,2.27f,2.69f,3.126f);
                if(age>3.218f)Phase();
                return;
            }
            if(n>=5){Done();return;}
            if(frame==1)
            {
                Me.record.skin=n;Me.record.team=n;
                Me.record.bag=new InventoryState();
                Me.Bag.Add(Sim.Run.New(Kind.Staff,n%4,(School)n),5);
                injected.held=Buttons.Radio;age=0;
            }
            Frames("Hand"+n,.108f,.361f,.688f,.911f);
            if(age>.53f)injected.held=0;
            if(age>1.02f)Phase();
        }
    }
}
#endif
