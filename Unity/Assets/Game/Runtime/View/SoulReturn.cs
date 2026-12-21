using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        void ReturnSoul(int id)
        {
            Visit next=null;
            foreach(var v in visitors)
            {
                if(v.id==id && v.remaining>0)return;
                if(v.remaining<=0)next=v;
            }
            if(next==null)
            {
                next=new Visit{orb=new SoulLight(art.Place("soul0",room.transform,Vector3.zero))};
                visitors.Add(next);
            }
            next.origin=panelLife.socket.position;
            next.orb.root.gameObject.SetActive(true);
            next.id=id;
            next.remaining=.925f;
        }
        void VisitFrame(float dt)
        {
            foreach(var v in visitors)
            {
                if(v.remaining<=0)continue;
                var p=world.Player(v.id);
                v.remaining=p==null?0:Max(0,v.remaining-dt);
                if(v.remaining<=0)
                {
                    v.orb.root.gameObject.SetActive(false);
                    continue;
                }
                float t=1-v.remaining/.925f;
                float fly=Core.V.Smooth(t);
                Vector3 destination=p.p.U()+Vector3.up*1.52f;
                var sway=Sin(fly*PI);
                var arc=Vector3.up*(1.055f+.051f*(p.Id%4))+
                    Quaternion.Euler(0,app.Sim.ArcadeAngle,0)*Vector3.right*((p.Id%5-2)*.154f);
                Vector3 orb=Vector3.Lerp(v.origin,destination,fly)+arc*sway;
                v.orb.root.SetPositionAndRotation(orb,Quaternion.Euler(19*sway,app.Sim.ArcadeAngle+413*t,0));
                v.orb.root.localScale=Vector3.one*(.72f-.21f*sway)*(1-HoldPose.Ease(t,.577f,.907f));
                v.orb.Pulse(elapsed,sway);
                if(Chance(51,dt))sparks.Add("Phantom",orb+Scatter(.061f),Vector3.down*.166f,.036f,.34f,-.362f);
                float halo=HoldPose.Arch(t,.464f,.624f,.825f,1);
                if(halo>.001f)
                    DrawArc("Star",destination+Vector3.up*(.441f+.19f*t),Vector3.right,Vector3.forward,
                        PI*2,0,.022f*halo,.231f,22);
            }
        }
#if ABYSS_QA
        internal (bool socket,float distance,int flying,bool duplicate) RecallState()
        {
            int flying=0;
            foreach(var v in visitors)if(v.remaining>0 && v.orb.root.gameObject.activeSelf)flying++;
            var hand=LinkTo(me.Id)?.piece;
            bool seated=cradle.root.gameObject.activeSelf;
            bool carry=hand?.item?.kind==Core.Kind.Soul && hand.root.activeInHierarchy;
            return (seated,Vector3.Distance(cradle.root.position,panelLife.socket.position),flying,seated&&carry);
        }
#endif
    }
}
