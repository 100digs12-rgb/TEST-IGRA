#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal Vector3 PressFocus(float x,float y,float z)=>pressBed.position+pressFacing*new Vector3(x,y,z);
        internal (float hand,float piston,int credit,int paid,float load) TestPress()
        {
            var spec=layout.Press;
            float handle=Max(Vector3.Distance(spec.Handle(layout,force,-1).U(),handleLeft.position),
                Vector3.Distance(spec.Handle(layout,force,1).U(),handleRight.position));
            int quote=0,cash=0;
            for(int j=0;j<4;j++)quote=quote*10+RoundToInt(Repeat(reelIndex[j],11))-1;
            foreach(var coin in payout)if(coin && coin.gameObject.activeSelf)cash++;
            return (handle,Abs(pusher.position.y-pressBed.position.y-opening),quote,cash,force);
        }
    }

    public sealed partial class GameApp
    {
        float shaftError,gravityError,loadMax;
        int ledger,oldMoney,tender;
        Vector2 pressError;
        string hardestPull;
        void PressReview()
        {
            if(IsMenu){if(frame==15)NewQA(1);return;}
            if(chapter==0)
            {
                if(frame<16)return;
                Me.skins=31;
                Next();return;
            }
            if(n>=10)
            {
                Debug.Log($"ABYSS Press 10 cycles. Peak travel {loadMax:F5}, contact error {shaftError:F6} m, platen error {gravityError:F6} m, largest wrist offsets {pressError:F5} m in {hardestPull}");
                Require(shaftError<.0004f && gravityError<.0004f && loadMax>.99f,"Both hands and plate track the crank");
                Require(pressError.magnitude<.003f,"Both hands hold the crank");
                Done();return;
            }
            int tier=n%4,school=n%5;
            string file=((School)school).ToString()+tier;
            Vector3 P(float x,float y,float z)=>Stage.PressFocus(x,y,z);
            if(frame==1)
            {
                Angle(n%2>0);
                Me.record.skin=n/2;
                Me.record.bag=new InventoryState();
                var it=Sim.Run.New(Kind.Staff,tier,(School)school);
                it.weapon.level=1+3*n;
                Me.Bag.Add(it,5);
                ledger=Sim.Salvage(it);oldMoney=Sim.Run.coins;
                Approach(ActionId.Press);
                tender=0;
                Stage.lens=null;
                Stage.eye.cullingMask|=1<<28;
            }
            if(frame==6)
            {
                Use(ActionId.Press);
                if(n==3)Stage.lens=(P(.177f,1.207f,-1.47f),P(0,1.22f,-.5f),46,-1,-1);
                if(n==5 || n==6)Stage.lens=(P(-.596f,.553f,-2.187f),P(.018f,.196f,-.093f),44,-1,-1);
            }
            if(frame<=6)return;
            var state=Stage.TestPress();
            shaftError=Max(shaftError,state.hand);gravityError=Max(gravityError,state.piston);
            loadMax=Max(loadMax,state.load);
            if(tender==0)
            {
                if(n<7)Frames(file+"-Seat",.197f,.58f);
                if(age<.728f)return;
                Require(state.credit==ledger && Me.pose==Pose.Idle && Sim.Store.press!=null && Sim.Run.coins==oldMoney,"Quote "+ledger+" "+file);
                Debug.Log($"ABYSS Quote {file} {state.credit} lever {state.hand:F5}");
                if(n==0){Use(ActionId.TakePress);tender=-1;return;}
                tender=1;
            }
            if(tender<0)
            {
                if(age<.61f)return;
                Require(Sim.Run.coins==oldMoney && Me.Held!=null && Sim.Store.press==null,"Withdraw without payment");
                Use(ActionId.Press);tender=1;
            }
            if(tender==1)
            {
                if(age<.857f)return;
                Approach(ActionId.Lever);tender=2;age=0;
                Stage.lens=null;Stage.eye.cullingMask|=1<<28;
                if(n==3)Stage.lens=(P(.16f,.968f,-2.793f),P(0,.29f,-.173f),47,-1,-1);
                if(n==5)Stage.lens=(P(.627f,.844f,-1.966f),P(1.622f,.35f,-.727f),54,-1,-1);
                if(n==6)Stage.lens=(P(.013f,.26f,-1.331f),P(0,-.116f,-.544f),47,-1,-1);
                return;
            }
            if(tender==2)
            {
                if(age<.3f)return;
                Use(ActionId.Lever);tender=3;stepIndex=0;
                return;
            }
            var job=World.press;
            if(job.Used && Me.pose==Pose.Press && (Stage.FirstPerson || job.time>.206f))
            {
                var off=Stage.CheckFists();
                if(off.sqrMagnitude>pressError.sqrMagnitude)hardestPull=file+" "+job.time.ToString("F3");
                pressError=Vector2.Max(pressError,off);
            }
            if(n<=3 || n==5 || n==6)Frames(file+"-Load",.063f,.264f,.73f,1.222f,1.671f,1.934f,2.025f,2.142f,2.288f,2.475f,2.618f,2.794f,3.319f);
            if(age<3.727f)return;
            Require(Sim.Store.press==null && !World.press.Used && Sim.Run.coins==oldMoney+ledger && state.paid==0,"One payout "+file);
            Stage.lens=null;
            Phase();
        }
    }
}
#endif
