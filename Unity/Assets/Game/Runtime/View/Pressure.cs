using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class Pressure
        {
            public Transform root,nozzle;
            public Puppet.Pivot wheel,needle,ram;
            public float began=-1000,offset,previous,remaining;
            public bool near;
            public int room;
        }
        readonly List<Pressure> boilers=new();

        void FitSteam(GameObject model,Block b)
        {
            var p=new Pressure{root=model.transform,room=b.cell,offset=b.cell*2.319f+boilers.Count*1.381f};
            Transform Part(string name)=>model.Part(b.style+"."+name);
            if(b.style==BuildPart.Machine)
            {
                p.ram=new Puppet.Pivot(Part("Platen"),p.root);
                p.nozzle=Part("Contact");
            }
            else
            {
                p.wheel=new Puppet.Pivot(Part("Wheel"),p.root);
                p.needle=new Puppet.Pivot(Part("Pointer"),p.root);
                p.nozzle=Part("Vent");
            }
            boilers.Add(p);
        }

        void RoomSound(string name,Vector3 where,float level)
        {
            app.LocalSound(new Pulse{name=name,origin=where.Sim(),strength=level});
        }

        void PressureFrame(float dt)
        {
            var cfg=rules.toys;
            float radius=cfg.pressureReach_m*cfg.pressureReach_m;
            Vector3 eyeAt=eye.transform.position;
            foreach(var p in boilers)
            {
                // Both peers see the nearest real visitor disturb the same machine.
                bool close=false;
                foreach(var player in world.players)
                {
                    if(!player.connected || !player.Alive)continue;
                    var diff=player.p.U()-p.root.position;
                    if(diff.sqrMagnitude<radius && Vector3.Dot(diff,p.root.forward)>.64f && floor.Room(player.p)==p.room)
                    {close=true;break;}
                }
                if(close && !p.near && elapsed-p.began>cfg.pressureWait_s)
                {
                    p.began=elapsed;
                    p.previous=-.01f;p.remaining=0;
                }
                p.near=close;
                float age=elapsed-p.began;
                float prev=p.previous;p.previous=age;
                if(!p.root.gameObject.activeInHierarchy || (p.root.position-eyeAt).sqrMagnitude>18*18)continue;
                Vector3 contact=p.nozzle.position;
                if(p.ram!=null)
                {
                    // Pull back, catch the spring, then close against the proud
                    // button faces. Settling motion always lifts away from contact.
                    float release=cfg.pressHit_s;
                    float seat=Ease(.005f,.301f,age);
                    float closeTime=Clamp01((age-release+.15f)/.15f);
                    float drop=closeTime*closeTime*closeTime;
                    float rise=Ease(release+.233f,release+1.25f,age);
                    float t=Max(0,age-release);
                    float rebound=0;
                    if(t>0 && t<.479f)rebound=.019f*Exp(-t*13)*Abs(Sin(46*t));
                    p.ram.Move(Vector3.up*((.038f*seat-(.038f+cfg.pressStroke_m)*drop)*(1-rise)+rebound));
                    if(prev<.112f && age>=.112f)RoomSound("pawl",contact,.362f);
                    if(prev<release && age>=release)
                    {
                        RoomSound("dieStrike",contact,.536f);
                        for(int i=0;i<8+3*app.Config.particles;i++)
                        {
                            var v=p.root.right*Random(-1.658f,1.658f)+p.root.forward*Random(.58f,1.534f);
                            var from=contact+p.root.right*Random(-.39f,.39f);
                            sparks.Add(i%3==0?"Blaze":"Glaze",from,v+Vector3.up*Random(.46f,1.29f),
                                Random(.009f,.023f),Random(.169f,.456f),7.4f,1.613f);
                            if(i%3==0)dust.Add(from,v*.38f,new Color(.793f,.339f,.139f,.374f),.109f,.527f,.422f);
                        }
                    }
                    continue;
                }
                float turn=Ease(.383f,.706f,age)*(1-Ease(1.472f,2.369f,age));
                float spin=Sin(32*(age-.555f))*Exp(-11*Max(0,age-.563f));
                float surge=Ease(.034f,.533f,age)*(1-Ease(.581f,1.356f,age));
                float flick=Sin((elapsed+p.offset)*5.673f)+.67f*Sin((elapsed+p.offset)*19.76f);
                p.needle.Rotate(0,0,43.7f-123*surge+(2.97f+6.84f*surge)*flick+14*turn);
                p.wheel.Rotate(0,0,turn*(93+16*spin));
                if(prev<.365f && age>=.365f)RoomSound("pawl",p.wheel.bone.position,.291f);
                if(prev<cfg.ventStart_s && age>=cfg.ventStart_s)RoomSound("relief",contact,.427f);
                // Accumulate time instead of limiting the mist to one particle per frame.
                float duration=Min(age,cfg.ventEnd_s)-Max(prev,cfg.ventStart_s);
                if(duration<=0 || dt<=0)continue;
                p.remaining+=duration*(34+app.Config.particles*14);
                while(p.remaining>=1)
                {
                    p.remaining-=1;
                    float force=Random(.731f,1.0f)*(.295f+.705f*surge);
                    Vector3 direction=p.root.forward+Vector3.up*.132f;
                    Vector3 drift=p.root.right*(flick*.18f);
                    var flow=direction*(1.9f*force)+drift+Scatter(.244f);
                    var tint=Color.Lerp(new Color(.184f,.272f,.39f,.47f),new Color(.788f,.626f,.481f,.486f),.194f+.47f*force);
                    dust.Add(contact+direction*Random(0,.067f),flow,tint,Random(.132f,.286f),Random(.764f,1.445f),.619f);
                    dust.Add(contact+direction*.026f,direction*2.17f+Scatter(.101f),
                        new Color(.623f,.741f,.86f,.387f),.064f,.228f,.144f);
                }
            }
        }
    }
}
