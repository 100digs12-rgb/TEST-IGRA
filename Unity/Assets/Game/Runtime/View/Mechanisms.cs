using Abyss.Core;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly Dictionary<int,Puppet> machines=new Dictionary<int,Puppet>();
        static readonly string[] clockModels={"Mouse","Drummer","Jester"};
        static readonly string[] legs={"Back.Leg0","Back.Leg1","Back.Leg2","Back.Leg3"};
        static readonly string[] wheels={"Wheel0","Wheel1","Wheel2","Wheel3"};
        static readonly string[] fingers={"Palm0.Digit0","Palm0.Digit1","Palm0.Digit2","Palm1.Digit0","Palm1.Digit1","Palm1.Digit2"};
        static readonly string[] folds={"Palm0.Digit0.Fold","Palm0.Digit1.Fold","Palm0.Digit2.Fold","Palm1.Digit0.Fold","Palm1.Digit1.Fold","Palm1.Digit2.Fold"};
        internal static readonly Vector3 Ribs=new Vector3(0,-.166f,.134f);
        static readonly string[] dustColors={"Mist","Phantom","SoulGlass","Frost"};
        partial void IntroduceCast()
        {
            foreach(var e in world.enemies)if(!e.Boss && !e.Dummy)BuildEnemy(e);
            CreatePrizes();
            CreateBeast();
        }
        Puppet BuildEnemy(Enemy e)
        {
            var a=art.Place(clockModels[(int)e.breed],room.transform,e.p.U(),e.facing.Heading);
            var puppet=new Puppet(a,e.breed==Breed.Clown?9.4f:e.breed==Breed.Mouse?.71f:1.9f);
            puppet.clock=e.id*1.63f;
            puppet.unfold=e.Box?0:1;
            return machines[e.id]=puppet;
        }
        partial void ResetCast()
        {
            KeepInCabin();
            machines.Clear();ClearPhantoms();
            ClearPrizes();
            ClearBeast();
        }
        internal void RemoveTrialModels()
        {
            // Natural patrols and their shadows stay in place when F1 clears a trial.
            foreach(int id in new List<int>(machines.Keys))
            {
                if(app.Sim.FindEnemy(id)!=null)continue;
                Object.Destroy(machines[id].go);
                machines.Remove(id);
            }
            foreach(int id in new List<int>(contacts.Keys))
            {
                if(id>=0 || app.Sim.FindEnemy(-id)!=null)continue;
                Object.Destroy(contacts[id].gameObject);
                contacts.Remove(id);
            }
            if(fiend==null || app.Sim.Beast!=null)return;
            Object.Destroy(fiend.go);
            Object.Destroy(softToy.gameObject);
            Object.Destroy(trophy.gameObject);
            Object.Destroy(bloodlight.gameObject);
            ClearBeast();
        }
#if ABYSS_QA
        internal string VisibleBoss=>fiend!=null && fiend.go.activeInHierarchy?fiend.go.name:null;
#endif
        partial void FactoryFrame(float dt)
        {
            Detail(5,true);
            foreach(var e in world.enemies)if(!e.Boss && !e.Dummy)MoveEnemy(e,dt);
            Detail(5,false);
            FramePrizes(dt);
            FrameBeast(dt);
        }
        partial void CreatePrizes();
        partial void ClearPrizes();
        partial void FramePrizes(float dt);
        partial void CreateBeast();
        partial void FrameBeast(float dt);
        partial void ClearBeast();

        static float Ease(float from,float to,float value)=>SmoothStep(0,1,InverseLerp(from,to,value));
        void MoveEnemy(Enemy e,float dt)
        {
            if(!machines.TryGetValue(e.id,out var a))a=BuildEnemy(e);
            if(a.serial!=e.serial)
            {
                a.serial=e.serial;
                a.unfold=e.Box?0:1;
                a.reach=default;a.extension=Quaternion.identity;a.grasp=0;
            }
            float distance=((PointOfView??me).p-e.p).Sqr;
            bool render=distance<34*34 && e.mind!=Mind.Waiting;
            if(render!=a.go.activeSelf)a.go.SetActive(render);
            bool dying=e.mind==Mind.Dying;
            float death=dying?e.Phase:0;
            bool small=e.breed==Breed.Mouse;
            float size=small?.28f:e.breed==Breed.Drummer?.457f:.883f;
            if(!render)
            {
                if(contacts.TryGetValue(-e.id,out var contact) && contact.gameObject.activeSelf)contact.gameObject.SetActive(false);
                return;
            }
            Footing(-e.id,e.p+e.Hop*V.Up,size,size*1.1f,death<.78f);
            a.Place((e.p+V.Up*e.Hop).U(),e.facing.Heading);
            float action=dying?1:e.Tempo(world.tick,rules.staff.schools.frost);
            a.clock+=dt*action;
            if(small)Scuttle(a,e);
            else if(e.breed==Breed.Drummer)March(a,e);
            else JackInBox(a,e,dt*action,death);
            float fade=e.breed==Breed.Clown?Ease(.61f,1,death):Ease(.13f,1,death);
            float hurt=e.wounded>world.tick?Clamp01((e.wounded-world.tick)*rules.Dt*5.6f):0;
            float cold=e.Frozen(world.tick)?.74f:e.slowed>world.tick?.24f:0;
            bool aware=e.target>0 && !e.Box && !dying;
            a.Shade(this,1-fade,hurt,cold,aware?.86f:0);
            if(dying && death>(e.breed==Breed.Clown?.6f:.05f) && Chance(small?27:50,dt))
            {
                int count=small?1:2;
                float high=e.breed==Breed.Clown?.89f:e.Height;
                for(int i=0;i<count;i++)
                {
                    var pos=e.p.U()+Scatter(e.Radius*.97f)+Vector3.up*Random(.18f*high,.87f*high);
                    sparks.Add(dustColors[effects.Roll(4)],pos,Scatter(.236f)+Vector3.up*.326f,
                        Random(.006f,.029f),Random(.47f,1.37f),-.036f);
                }
            }
        }
        void JackInBox(Puppet a,Enemy e,float dt,float dying)
        {
            float t=e.Phase,clock=a.clock;
            bool primed=e.mind==Mind.Prime,melee=e.attack==2,back=e.mind==Mind.Recover;
            float goal=e.Box || dying>.43f?0:1;
            a.unfold=MoveTowards(a.unfold,goal,dt*(goal>0?4.26f:6.08f));
            float lid=Ease(0,.37f,a.unfold),k=Ease(.25f,.9f,a.unfold);
            float lift=Max(.001f,k);
            float wave=Sin(clock*4.83f),rattle=dying>.02f?Sin(dying*50):0;
            float clap=melee?(primed?Ease(.78f,.989f,t):back?1-Ease(.32f,.96f,t):0):0;
            float stretch=primed?Ease(0,.62f,t):back?1-Ease(0,.72f,t):0;
            float dip=e.mind==Mind.Drag?Ease(.71f,.98f,t):back && !melee?(1-Ease(.08f,.51f,t))*.82f:0;
            float jump=Sin(lid*PI)*.012f;
            a.root.position+=Vector3.up*jump;
            a["Cover"].Rotate((1-lid)*110.525f+wave*lid*3);
            a["Crank"].Rotate(e.mind==Mind.Wake?0:clock*(e.Box?41:138));
            float steer=Ease(.005f,.386f,e.pace);
            var swivel=Quaternion.AngleAxis(steer*90,Vector3.up);
            var roll=Quaternion.AngleAxis(e.stride*Rad2Deg/rules.toys.wheelRadius_m,Vector3.forward);
            for(int i=0;i<4;i++)a[wheels[i]].Turn(swivel*roll);
            float lean=wave*3+dip*31+clap*27-11*stretch*(1-clap);
            var at=new Vector3(.041f*wave+.124f*rattle,1.566f+wave*.044f+.202f*stretch-.365f*dip,.357f*clap+dip*.168f);
            at=Vector3.Lerp(Vector3.up*.611f,at,lift);
            float opening=Sin(Ease(.24f,1,a.unfold)*PI);
            at.y+=.21f*opening;
            var rotation=Quaternion.Euler(lean,4*wave+stretch*7,4.2f*wave+12*rattle);
            var torso=a["Torso"];
            torso.Turn(rotation);torso.Set(at);torso.Size(lift);
            Vector3 basePoint=Vector3.up*.792f;
            a["Spring"].Segment(basePoint,Vector3.Lerp(basePoint+Vector3.up*.001f,at+Vector3.up*.045f,lift),
                Vector3.up*.81f,lift);
            a["Torso.Face"].Rotate(-lean*.43f,8*wave,-9*Sin(clock*2.56f));
            float chuckle=(1+Sin(clock*(primed?24:10)))*.5f;
            a["Torso.Face.Chin"].Rotate(3+chuckle*(primed?19:7)+11*stretch+21*dip);
            float waveLate=Sin((clock-rules.toys.echo_s)*4.83f);
            float lurch=Sin(PI*clap)+Sin(PI*dip)+opening;
            a["Torso.Face.Cap0.Bell"].Rotate(11*waveLate-lean*.74f+28*lurch,6*waveLate,12*(waveLate-wave));
            a["Torso.Face.Cap1.Bell"].Rotate(-13*waveLate-lean*.71f+21*lurch,-8*waveLate,-12*(waveLate-wave));
            a["Torso.Face.Cap0"].Rotate(7*wave,13*wave,-11*wave);
            a["Torso.Face.Cap1"].Rotate(-7*wave,13*wave,11*wave);
            if(lift<.005f)
            {
                for(int i=0;i<2;i++)JesterArm(a,i,at,at+Vector3.up*.001f,at+Vector3.right*.001f,Quaternion.identity,.001f,0);
                return;
            }
            bool reaching=e.mind==Mind.Extend || e.mind==Mind.Drag;
            if(primed){a.reach=default;a.extension=Quaternion.identity;a.grasp=0;}
            for(int j=0;j<2;j++)
            {
                float sign=j==0?1:-1;
                var shoulder=at+rotation*new Vector3(.324f*sign,.165f,0)*lift;
                var elbow=shoulder+rotation*new Vector3(sign*.357f,.014f+wave*.092f, .103f)*lift;
                var hand=elbow+rotation*new Vector3(0,-.353f,.086f)*lift;
                var turn=rotation*Quaternion.Euler(-7+wave*9,0,sign*4);
                float close=0,open=0;
                if(melee && (primed || back))
                {
                    elbow=Vector3.Lerp(elbow,shoulder+new Vector3(.506f*sign,.19f,.412f),stretch);
                    hand=Vector3.Lerp(hand,shoulder+new Vector3(.857f*sign,.204f,.829f),stretch);
                    var victim=world.Player(e.target);
                    float reach=victim==null?1.83f:Clamp(V.Planar(e.p,victim.p)-.61f,.847f,1.85f);
                    hand=Vector3.Lerp(hand,new Vector3(.163f*sign,1.092f,reach),clap);
                    elbow=Vector3.Lerp(elbow,new Vector3(sign*.884f,1.505f,.58f*reach),clap);
                    open=Max(clap,stretch);
                    var face=Quaternion.LookRotation(Vector3.left*sign,Vector3.back);
                    turn=Quaternion.Slerp(turn,Quaternion.Euler(0,sign*Lerp(39,-9,clap),0)*face,open);
                }
                else if(!melee && j==0)
                {
                    if(primed)
                    {
                        float launch=Ease(.72f,1,t);
                        var ready=Vector3.Lerp(new Vector3(.884f,2.144f,-.421f),new Vector3(.507f,1.71f,-.341f),launch);
                        elbow=Vector3.Lerp(elbow,Vector3.Lerp(new Vector3(.836f,2.041f,-.174f),new Vector3(.914f,1.823f,-.184f),launch),stretch);
                        hand=Vector3.Lerp(hand,ready,stretch);
                        turn=Quaternion.Slerp(turn,Quaternion.LookRotation(Vector3.left,Vector3.back),stretch);
                        open=stretch;
                    }
                    float line=reaching?1:back?1-Ease(.06f,.94f,t):0;
                    if(line>0)
                    {
                        if(reaching)
                        {
                            var end=a.root.InverseTransformPoint(e.hand.U());
                            bool hold=e.mind==Mind.Drag;
                            var dir=hold?Vector3.forward:a.root.InverseTransformDirection(e.lunge.U()).normalized;
                            a.extension=Quaternion.FromToRotation(Vector3.forward,dir)*Quaternion.LookRotation(Vector3.left,Vector3.back);
                            a.reach=end-a.extension*(hold?Ribs:new Vector3(0,-.351f,.051f));
                            a.grasp=hold?Ease(0,.086f,e.age):0;
                        }
                        var wrist=a.reach.sqrMagnitude<.002f?hand:a.reach;
                        var offset=Vector3.right*Lerp(.481f,.042f,Ease(.26f,1.12f,Vector3.Distance(wrist,shoulder)));
                        elbow=Vector3.Lerp(elbow,(shoulder+wrist)*.5f+offset,line);
                        hand=Vector3.Lerp(hand,wrist,line);
                        turn=Quaternion.Slerp(turn,a.extension,line);
                        close=a.grasp*line;
                        open=(1-a.grasp)*line;
                    }
                }
                JesterArm(a,j,shoulder,elbow,hand,turn,lift,close,open);
            }
        }
        static void Bushing(Puppet.Pivot joint,Vector3 position,Quaternion pose,float size)
        {
            joint.Set(position);joint.Turn(pose);joint.Size(size);
        }
        static void JesterArm(Puppet a,int index,Vector3 shoulder,Vector3 elbow,Vector3 wrist,Quaternion turn,float size,float grasp,float open=0)
        {
            bool first=index==0;
            a[first?"Upper0":"Upper1"].Segment(shoulder,elbow,Vector3.right*(first?.377f:-.377f),size);
            a[first?"Lower0":"Lower1"].Segment(elbow,wrist,Vector3.down*.361f,size);
            var poseA=Quaternion.FromToRotation(first?Vector3.right:Vector3.left,elbow-shoulder);
            var poseB=Quaternion.FromToRotation(Vector3.down,wrist-elbow);
            Bushing(a[first?"Socket0":"Socket1"],shoulder,poseA,size);
            Bushing(a[first?"Elbow0":"Elbow1"],elbow,poseB,size);
            Bushing(a[first?"UpperBand0":"UpperBand1"],Vector3.Lerp(shoulder,elbow,.724f),poseA,size);
            Bushing(a[first?"LowerBand0":"LowerBand1"],Vector3.Lerp(elbow,wrist,.658f),poseB,size);
            var palm=a[first?"Palm0":"Palm1"];
            palm.Set(wrist);palm.Turn(turn);palm.Size(size);
            float sign=first?1:-1;
            for(int i=0;i<3;i++)
            {
                float flutter=5*Sin(a.clock*5.2f+i*1.09f+index)*(1-open)*(1-grasp);
                int finger=index*3+i;
                a[fingers[finger]].Rotate(5+flutter+25*open-27*grasp,0,sign*(i-1)*3*open);
                a[folds[finger]].Rotate(-3+flutter+45*open-38*grasp);
            }
            a[first?"Palm0.Thumb":"Palm1.Thumb"].Rotate(4+45*open-14*grasp,grasp*24*sign);
            a[first?"Palm0.Thumb.Fold":"Palm1.Thumb.Fold"].Rotate(17*open-13*grasp,22*grasp*sign);
        }
    }
}
