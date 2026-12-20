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
                a.reach=default;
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
        static void Scuttle(Puppet a,Enemy e)
        {
            float clock=a.clock;
            bool key=e.mind==Mind.WindKey;
            float t=e.Phase;
            float ready=e.mind==Mind.Prime?Ease(0,.76f,t):0;
            bool missed=e.mind==Mind.Recover && !e.connectedHit;
            float roll=missed?Ease(0,.196f,t)+Ease(.72f,.96f,t):0;
            float ear=e.mind==Mind.Check?35:e.mind==Mind.Listen?21:4;
            if(missed)
            {
                Quaternion turn=Quaternion.Euler(0,0,180*roll);
                var center=Vector3.up*.186f;
                a.root.localPosition+=center-turn*center+Vector3.up*.091f*Sin(roll*PI*.5f);
                a.root.localRotation*=turn;
            }
            float run=key?0:e.pace;
            float beat=Sin(e.stride*11.54f),sway=Sin(clock*5.23f);
            var b=a["Back"];
            b.Move(Vector3.up*(Abs(beat)*.029f*run-.049f*ready+.004f*sway));
            b.Rotate(ready*11+(e.mind==Mind.Strike?Lerp(-28,22,t):0),2.6f*beat*run,-6*beat*run);
            a["Back.Ear0"].Rotate(8*sway+ready*27,-ear+17*Sin(clock*9),8*sway);
            a["Back.Ear1"].Rotate(-7*sway+ready*27,ear-13*Sin(clock*10.4f),-6*sway);
            a["Back.Tail"].Rotate(18*sway+ready*22,16*beat*run+4*sway,5*sway);
            float spin=key?e.age*780:e.mind==Mind.Prime?168*Ease(.03f,.32f,t)+192*Ease(.52f,.78f,t):e.stride*12;
            a["Back.Key"].Rotate(4*sway,spin,6*beat*run);
            for(int i=0;i<4;i++)
            {
                float phase=(i==0 || i==3?1:-1)*beat;
                var leg=a[legs[i]];
                leg.Rotate(-36*phase*run+(e.mind==Mind.Strike?(i<2?-44:58):0));
                leg.Scale(1,1-.56f*ready-.16f*Max(phase,0)*run,1);
            }
        }
        static void March(Puppet a,Enemy e)
        {
            float t=e.Phase,clock=a.clock;
            bool chase=e.target!=0 && e.Alive;
            bool roll=e.mind==Mind.Alarm;
            bool prime=e.mind==Mind.Prime,landing=e.mind==Mind.Recover;
            float stride=Sin(e.stride*5.89f),run=e.pace;
            float raise=prime?Ease(0,.81f,t):landing?1-Ease(0,.21f,t):0;
            float drop=landing?Ease(.01f,.19f,t)*(1-Ease(.59f,.99f,t)):0;
            float hit=drop*(e.connectedHit?.53f:1);
            float tick=roll || chase && e.mind==Mind.Chase
                ?Sin(e.age*PI*(roll?Enemy.AlarmBeats:Enemy.ChaseBeats)):Sin(clock*6.7f);
            float beat=roll || chase?1:e.mind==Mind.Listen?.53f:.14f;
            if(!e.Alive)beat=0;
            float bob=Abs(stride)*run;
            float shout=prime || roll?1:chase?.71f:.07f;
            var body=a["Kettle"];
            var kettle=Quaternion.Euler(-12*raise+hit*61+3.1f*beat*tick,run*stride*7,-4*run*stride);
            body.Turn(kettle);
            body.Move(Vector3.up*(.055f*bob-.079f*hit)+Vector3.forward*.181f*hit);
            a["Kettle.Head"].Rotate(6*raise-8*drop+tick*5.1f*beat,
                chase && e.mind==Mind.Chase?24*Sin(27*e.age)*Max(0,1-e.age*2.7f):Sin(clock*4.79f)*5,
                4*tick*beat);
            a["Kettle.Head.Jaw"].Rotate(shout*32+beat*(tick+1)*12);
            for(int i=0;i<2;i++)
            {
                float sign=i==0?1:-1;
                var boot=a[i==0?"Boot0":"Boot1"];
                boot.Rotate(sign*27*stride*run);
                boot.Move(Vector3.up*(.077f*Max(0,sign*stride)*run-.051f*hit));
                float bounce=tick*sign*beat;
                float drum=beat*(1-raise)*(1-drop);
                var shoulder=a[i==0?"Kettle.Arm0":"Kettle.Arm1"];
                shoulder.Rotate(-8-raise*93-44*drum+11*bounce-6*drop,sign*(-16*drum+23*raise),sign*(22*raise-1));
                var elbow=a[i==0?"Kettle.Arm0.Elbow":"Kettle.Arm1.Elbow"];
                elbow.Rotate(-17-raise*59-drum*76+20*bounce+20*drop,sign*(-18*drum-13*drop));
                var stick=a[i==0?"Kettle.Arm0.Elbow.Stick":"Kettle.Arm1.Elbow.Stick"];
                stick.Rotate(14+105*drum+18*bounce+raise*54+13*drop,-sign*(drum*23+4));
                if(drum>.46f)
                {
                    // Solve the two rigid links in the drum's local frame before aiming the wooden tip.
                    float weight=Ease(.46f,.95f,drum);
                    Vector3 start=new Vector3(.298f*sign,.091f,-.002f);
                    Vector3 wrist=new Vector3(.385f*sign,.279f,.262f);
                    var upper=new Vector3(.119f*sign,-.144f,.042f);
                    var lower=new Vector3(.018f*sign,-.154f,.071f);
                    var line=(wrist-start).normalized;
                    float len=Vector3.Distance(wrist,start);
                    float mid=(len*len+upper.sqrMagnitude-lower.sqrMagnitude)/(2*len);
                    var side=Vector3.ProjectOnPlane(Vector3.right*sign-Vector3.up*.77f,line).normalized;
                    var bend=start+line*mid+side*Sqrt(Max(0,upper.sqrMagnitude-mid*mid));
                    float lift=(1+tick*sign)*.5f;
                    var tip=new Vector3(.087f*sign,.233f+lift*.312f,.072f+lift*.163f);
                    var axes=a.root.rotation*kettle;
                    shoulder.Direct(axes,upper,bend-start,weight);
                    elbow.Direct(axes,lower,wrist-bend,weight);
                    stick.Direct(axes,new Vector3(-.116f*sign,-.038f,.336f),tip-wrist,weight);
                }
            }
        }

        static void JackInBox(Puppet a,Enemy e,float dt,float dying)
        {
            float t=e.Phase,clock=a.clock;
            bool primed=e.mind==Mind.Prime,melee=e.attack==2,back=e.mind==Mind.Recover;
            float goal=e.Box || dying>.43f?0:1;
            a.unfold=MoveTowards(a.unfold,goal,dt*(goal>0?4.26f:6.08f));
            float lid=Ease(0,.37f,a.unfold),k=Ease(.25f,.9f,a.unfold);
            float lift=Max(.001f,k);
            float wave=Sin(clock*4.83f),rattle=dying>.02f?Sin(dying*50):0;
            float clap=melee?(primed?Ease(.78f,1,t):back?1-Ease(.2f,.96f,t):0):0;
            float stretch=primed?Ease(0,.62f,t):back?1-Ease(0,.72f,t):0;
            float dip=e.mind==Mind.Drag?Ease(.71f,.98f,t):back && !melee?(1-Ease(.08f,.51f,t))*.82f:0;
            float jump=Sin(lid*PI)*.012f;
            a.root.position+=Vector3.up*jump;
            a["Cover"].Rotate((1-lid)*110.525f+wave*lid*3);
            a["Crank"].Rotate(e.mind==Mind.Wake?0:clock*(e.Box?41:138));
            for(int i=0;i<4;i++)a[wheels[i]].Rotate(e.stride*478);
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
            a["Torso.Face.Chin"].Rotate(17+15*Sin(clock*(primed?24:11))+23*stretch+34*dip);
            a["Torso.Face.Cap0"].Rotate(7*wave,13*wave,-11*wave);
            a["Torso.Face.Cap1"].Rotate(-7*wave,13*wave,11*wave);
            if(lift<.005f)
            {
                for(int i=0;i<2;i++)JesterArm(a,i,at,at+Vector3.up*.001f,at+Vector3.right*.001f,Quaternion.identity,.001f,0);
                return;
            }
            bool reaching=e.mind==Mind.Extend || e.mind==Mind.Drag;
            for(int j=0;j<2;j++)
            {
                float sign=j==0?1:-1;
                var shoulder=at+rotation*new Vector3(.324f*sign,.165f,0)*lift;
                var elbow=shoulder+rotation*new Vector3(sign*.357f,.014f+wave*.092f, .103f)*lift;
                var hand=elbow+rotation*new Vector3(0,-.353f,.086f)*lift;
                var turn=rotation*Quaternion.Euler(-7+wave*9,0,sign*4);
                float close=0;
                if(melee && (primed || back))
                {
                    elbow=Vector3.Lerp(elbow,shoulder+new Vector3(.506f*sign,.19f,.412f),stretch);
                    hand=Vector3.Lerp(hand,shoulder+new Vector3(.857f*sign,.204f,.829f),stretch);
                    hand=Vector3.Lerp(hand,new Vector3(.277f*sign,1.491f,2.079f),clap);
                    elbow=Vector3.Lerp(elbow,new Vector3(sign*.884f,1.765f,1.262f),clap);
                    turn=Quaternion.Slerp(turn,Quaternion.Euler(159,-sign*92,0),Max(clap,stretch));
                }
                else if(!melee && j==0)
                {
                    if(primed)
                    {
                        elbow=Vector3.Lerp(elbow,new Vector3(.823f,2.041f,-.236f),stretch);
                        hand=Vector3.Lerp(hand,new Vector3(.934f,2.268f,-.516f),stretch);
                        turn=Quaternion.Slerp(turn,Quaternion.Euler(-163,-14,0),stretch);
                    }
                    float line=reaching?1:back?1-Ease(.06f,.94f,t):0;
                    if(line>0)
                    {
                        if(reaching)
                        {
                            var end=a.root.InverseTransformPoint(e.hand.U());
                            var dir=(end-shoulder).normalized;
                            a.reach=e.captive!=0
                                ?end+Vector3.right*.057f-Vector3.forward*.352f+Vector3.up*.051f
                                :end-dir*.178f+Vector3.up*.075f;
                        }
                        var wrist=a.reach.sqrMagnitude<.002f?hand:a.reach;
                        elbow=Vector3.Lerp(elbow,(shoulder+wrist)*.5f+Vector3.right*.049f,line);
                        hand=Vector3.Lerp(hand,wrist,line);
                        turn=Quaternion.Slerp(turn,Quaternion.Euler(-28,-27,-12),line);
                        close=e.captive!=0?1:0;
                    }
                }
                JesterArm(a,j,shoulder,elbow,hand,turn,lift,close);
            }
        }
        static void JesterArm(Puppet a,int index,Vector3 shoulder,Vector3 elbow,Vector3 wrist,Quaternion turn,float size,float grasp)
        {
            bool first=index==0;
            a[first?"Upper0":"Upper1"].Segment(shoulder,elbow,Vector3.right*(first?.377f:-.377f),size);
            a[first?"Lower0":"Lower1"].Segment(elbow,wrist,Vector3.down*.361f,size);
            var palm=a[first?"Palm0":"Palm1"];
            palm.Set(wrist);palm.Turn(turn);palm.Size(size);
            for(int i=0;i<3;i++)a[fingers[index*3+i]].Rotate(19-61*grasp);
            a[first?"Palm0.Thumb":"Palm1.Thumb"].Rotate(6-42*grasp,grasp*24*(first?1:-1));
        }
    }
}
