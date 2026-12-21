using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class LineProp
        {
            public Transform root;
            public bool belt;
            public int room;
            public Puppet.Pivot wheel,handle,sheet,foot,head;
            public float offset,last,trigger=-90,lastPhase,lastTurn;
            public bool near;
        }
        readonly List<LineProp> lineProps=new();
        readonly List<Puppet.Pivot> hems=new();
        void TieHem(GameObject model)
        {
            var hinge=model.Part(model.name+".Fringe");
            if(hinge)hems.Add(new Puppet.Pivot(hinge,model.transform));
        }
        void FitLine(GameObject model,Block b)
        {
            bool treadmill=b.style==BuildPart.Belt;
            Puppet.Pivot Part(string key)=>new(model.Part(b.style+"."+key),model.transform);
            var p=new LineProp { root=model.transform,room=b.cell,belt=treadmill,
                offset=Repeat(b.cell*5.237f+lineProps.Count*.997f,12.673f) };
            if(treadmill)
            {
                p.sheet=Part("Run");
                p.wheel=Part("Rotor0");p.handle=Part("Rotor1");
                p.head=Part("Run.Look");p.foot=Part("Run.Fold");
            }
            else
            {
                p.wheel=Part("Wheel");p.handle=Part("Needle");
                p.foot=Part("Treadle");p.sheet=Part("Spool");
            }
            lineProps.Add(p);
        }

        // A little motion in an otherwise abandoned workshop. The line coasts
        // into a jam, catches once, then the stuffed animal turns its head.
        void Workbenches(float dt)
        {
            var cfg=rules.toys;
            float time=elapsed;
            var at=eye.transform.position;
            int local=floor.Room((PointOfView??me).p);
            for(int i=0;i<hems.Count;i++)
            {
                var hem=hems[i];
                if(!hem.bone.gameObject.activeInHierarchy || (hem.bone.position-at).sqrMagnitude>144)continue;
                float breeze=Sin(time*1.72f+i*2.868f)+.362f*Sin(time*4.38f+.83f*i);
                float close=1-Ease(.54f,2.14f,(hem.bone.position-at).magnitude);
                hem.Rotate(-3.78f-2.6f*breeze-close*(6+4*Sin(time*7.28f)),0,.72f*breeze);
            }
            foreach(var p in lineProps)
            {
                if(!p.root.gameObject.activeInHierarchy)continue;
                Vector3 d=at-p.root.position;
                if(d.sqrMagnitude>22*22){p.near=false;continue;}
                bool close=local==p.room && d.sqrMagnitude<cfg.lineReach_m*cfg.lineReach_m;
                if(close && !p.near && time-p.trigger>cfg.needleWait_s*.693f)p.trigger=time;
                p.near=close;
                float age=time-p.trigger;
                if(p.belt)
                {
                    float t=age/cfg.lineJam_s;
                    if(t>0 && t<.441f && p.lastPhase<=0)RoomSound("beltJam",p.root.position+Vector3.up*.83f,.358f);
                    p.lastPhase=t<.987f?t:0;
                    float power=Ease(.02f,.26f,t)*(1-Ease(.5f,.826f,t));
                    float bounce=Sin(Max(0,t-.26f)*49)*Exp(-Max(0,t-.26f)*19);
                    float stroke=power+.161f*bounce;
                    float shift=cfg.lineTravel_m*stroke;
                    float rotation=-Rad2Deg*shift/cfg.lineRoller_m;
                    p.sheet.Move(Vector3.right*shift);
                    p.wheel.Rotate(0,0,rotation);p.handle.Rotate(0,0,rotation);
                    float fold=Sin(Max(0,t-.18f)*22)*Exp(-Max(0,t-.18f)*4.01f);
                    p.foot.Rotate(-11*power-9*fold,0,29*fold-19*power);
                    float curious=Ease(.344f,.515f,t)*(1-Ease(2.4f,3.54f,t));
                    var direction=p.root.InverseTransformDirection(d);
                    float aim=Clamp(Atan2(direction.x,direction.z)*Rad2Deg,-57,57);
                    p.last=Lerp(p.last,aim,1-Exp(-dt*5.147f));
                    p.head.Rotate(6*power-11*curious+4*fold,
                        curious*(p.last+9),-9*stroke+12*curious+5*bounce);
                }
                else
                {
                    float phase=Repeat(time+p.offset,cfg.needleWait_s);
                    if(age>=0 && age<3.51f)phase=age;
                    // The hand wheel travels a whole number of turns so it
                    // rests in the same orientation when the mains cut out.
                    float duration=6.7f/cfg.needleRate_hz;
                    float progress=Ease(.128f,.128f+duration,phase);
                    float angle=4*progress*PI*2;
                    if(local==p.room && Floor(progress*4)>Floor(p.lastTurn*4) && phase<duration+.23f)
                        RoomSound("shuttle",p.handle.bone.position,.267f);
                    p.lastTurn=progress;
                    float settle=Sin(18*Min(1,Max(0,phase-duration-.128f)))*
                        Exp(-8.2f*Max(0,phase-duration-.128f));
                    angle+=.21f*settle;
                    p.wheel.Rotate(-angle*Rad2Deg);
                    p.sheet.Rotate(0,-progress*360,0);
                    p.handle.Move(Vector3.up*(cfg.needleDepth_m*.5f*(1-Cos(angle))));
                    p.foot.Rotate(12.7f+Sin(angle*.5f)*8.71f+2*settle);
                    if(progress>.001f && progress<.999f && Chance(8+app.Config.particles*4,dt))
                    {
                        Vector3 pos=p.handle.bone.position-Vector3.up*.123f;
                        dust.Add(pos,Scatter(.08f),new Color(.82f,.47f,.25f,.336f),.032f,.53f,.215f);
                    }
                }
            }
        }
    }
}
