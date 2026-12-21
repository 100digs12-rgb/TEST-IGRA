using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        public float Height(PlayerState p) => rules.player.body_m[0]+(rules.player.body_m[1]-rules.player.body_m[0])*p.low;
        public float Radius => rules.player.body_m[2];
        public bool Immobile(PlayerState p) => !p.Controlled || p.Seated || Lift.LockMovement || p.grabbedBy>=0 ||
            p.panel!=Panel.None || p.pose==Pose.Press || p.pose==Pose.Dress || p.pose==Pose.Hammer ||
            p.pose==Pose.Insert || p.pose==Pose.Pierce || p.pose==Pose.Stand || p.pose==Pose.Pull;

        void Move(PlayerState p,float dt)
        {
            var r=rules.player; var e=r.stamina;
            var input=p.input;
            bool locked=Immobile(p);
            if (p.knock.Sqr>.000001f && !Lift.Locked)
            {
                V delta=p.knock.Sqr<.000064f?p.knock:p.knock*Min(1,dt*12);
                p.p=map.Slide(p.p,delta,Height(p),Radius,p.grounded);p.knock-=delta;
            }
            if(p.Seated || Lift.LockMovement || p.pose==Pose.Stand || p.pose==Pose.Dress || p.pose==Pose.Pull)
            { p.motion=p.speed=p.low=0; p.running=false;return; }
            V axis=locked ? default : new V(input.strafe,0,input.forward);
            if(axis.Sqr>1) axis=axis.Unit;
            bool moving=axis.Sqr>.0001f;
            bool crouch=input.Hold(Buttons.Crouch) && !locked || map.Blocked(p.p,r.body_m[0],Radius);
            bool channel=p.pose==Pose.Summon;
            p.low=To(p.low,crouch?1:0,5*dt);
            float h=Height(p);
            bool sprint=!Lift.Riding && moving && input.Hold(Buttons.Run) && !channel && !crouch && !p.exhausted && p.record.stamina>.001f;
            bool jump=!Lift.Riding && !locked && !channel && input.Press(Buttons.Jump) && !p.exhausted &&
                p.record.stamina+.0001f>=e.jump && (p.grounded || p.jumps<p.record.upgrades[3]) &&
                !map.Blocked(p.p,h+.065f,Radius);
            p.tiredTime=Dec(p.tiredTime,dt);
            if(jump)
            {
                if(!p.grounded) p.jumps++;
                p.apex=p.p.y;p.velocityY=Sqrt(2*r.gravity_m_s2*r.jump_m);p.grounded=false;
                p.record.stamina-=e.jump;p.tiredTime=e.delay_s;
                Cue("jump",p.p,p);
            }
            if(sprint)
            {
                p.record.stamina-=e.run_s*dt;
                p.tiredTime=e.delay_s;
            }
            else if(p.tiredTime==0 && p.grounded && !jump)
            {
                float gain=(1+p.record.upgrades[4]*r.potion.gain[4])*(moving?e.walk_s:e.rest_s);
                p.record.stamina=Min(p.MaxEnergy(rules),p.record.stamina+dt*gain);
            }
            if (p.record.stamina<.001f) {p.record.stamina=0;p.exhausted=true;}
            else if (p.record.stamina>=e.jump-.0001f) p.exhausted=false;
            float v=crouch?r.crouch_m_s:sprint?r.sprint_m_s+p.record.upgrades[2]*r.potion.gain[2]:r.walk_m_s;
            V pos=CabinLimit(map.Walk(p.p,axis.Turn(p.yaw)*(dt*v),h,Radius,p.grounded));
            float length=V.Planar(pos,p.p);
            p.speed=length/dt;
            p.running=sprint;
            p.motion=To(p.motion,Min(1,p.speed/r.crouch_m_s),dt*8);
            p.stride+=(input.forward<0?-1:1)*length/rules.motion.stride_m[rules.motion.Pace(sprint,crouch)];
            if(p.grounded)
            {
                p.stepDistance+=length;
                if(p.stepDistance>=(crouch?.51f:sprint?1.18f:.75f)) {
                    p.stepDistance=0;
                    Cue(Away||pos.y<Layout.lower+.05f?"stepStone":"stepWood",pos,p,0,default,crouch?.2f:sprint?1.12f:.77f);
                    Noise(pos,rules.test.hearing[sprint?1:0]*(crouch?.2f:1),p.Id);
                }
            }
            float floor=map.FloorAt(pos,Radius);
            float headroom=p.velocityY>0?map.Ceiling(pos,h,Radius):100;
            pos.y+=(p.velocityY-r.gravity_m_s2*dt*.5f)*dt;
            p.velocityY-=r.gravity_m_s2*dt;
            if(pos.y>headroom) {pos.y=headroom;p.velocityY=0;}
            bool landed=pos.y<=floor+.00005f;
            if(landed)
            {
                pos.y=floor;
                if(!p.grounded)
                {
                    float fall=p.apex-floor;
                    if(fall>.18f) {
                        Cue("land",pos,p);
                        Noise(pos,rules.test.hearing[0]*Min(2,fall),p.Id);
                    }
                    int loss=Math.Max(0,(int)Floor(fall+.001f)-4)*5;
                    if(loss>0) Hurt(p,loss);
                }
                p.velocityY=0; p.jumps=0; p.apex=floor;
            }
            else p.apex=Max(p.apex,pos.y);
            p.grounded=landed; p.p=pos;
        }

        V CabinLimit(V p)
        {
            if(Lift.Riding)p.z=Max(Layout.Gate.z+Radius+.27f,p.z);
            return p;
        }
        V Separate(PlayerState player,V shift)=>
            CabinLimit(map.Slide(player.p,shift,Height(player),Radius,player.grounded));

        void CollidePlayers()
        {
            if(Lift.LockMovement)return;
            var beast=Beast;
            if(beast!=null && beast.Alive && beast.mind!=Mind.Charge)
            {
                foreach(var p in Players)
                {
                    if(!Fighter(p))continue;
                    V diff=(p.p-beast.p).Flat;
                    float min=beast.Radius+Radius-.19f;
                    if(diff.Length>=min)continue;
                    var move=diff.Sqr<.00001f?beast.facing:diff.Unit;
                    p.p=map.Slide(p.p,move*Min(.105f,min-diff.Length),Height(p),Radius,p.grounded);
                }
            }
            if(Players.Count<2)return;
            for (int pass=0;pass<2;pass++)
            for (int i=0;i<Players.Count;i++)
            {
                var a=Players[i];
                if(!a.Alive || !a.connected) continue;
                for(int j=i+1;j<Players.Count;j++)
                {
                    var b=Players[j];
                    if(!b.Alive || !b.connected || a.p.y>=b.p.y+Height(b) || b.p.y>=a.p.y+Height(a)) continue;
                    V delta=(a.p-b.p).Flat;
                    float dist=delta.Length;
                    if(dist>=Radius*2) continue;
                    V unit=dist>.0001f?delta/dist:V.Right;
                    float pen=2*Radius-dist;
                    V prev=a.p;
                    if(!Immobile(a)) a.p=Separate(a,unit*pen*(Immobile(b)?1:.5f));
                    float left=pen-V.Dot(unit,a.p-prev);
                    prev=b.p;
                    if(!Immobile(b)) b.p=Separate(b,-unit*left);
                    left+=V.Dot(unit,b.p-prev);
                    if(left>.0001f && !Immobile(a)) a.p=Separate(a,unit*left);
                }
            }
        }
    }

    // Poll and release timestamps are expressed in seconds. A short press never flashes the front view.
    public sealed class CameraSwitch
    {
        public const double Threshold=.3, Duration=.25;
        public bool back, front, pressed;
        public double started, changed;
        public float value, distance, orbit;
        float start, goal, fromDistance, fromOrbit;
        bool consumed;
        public void Reset(bool behind=false)
        {
            value=start=goal=behind?-1:0;
            distance=fromDistance=behind?1:0;
            orbit=fromOrbit=0;
            pressed=front=consumed=false;back=behind;changed=0;
        }
        void Go(float next,double t)
        {
            Sample(t);
            start=value;fromDistance=distance;fromOrbit=orbit;
            goal=next;changed=t;
        }
        void Sample(double t)
        {
            float w=V.Smooth((float)((t-changed)/Duration));
            value=start+(goal-start)*w;
            // From one external view to the other, orbit at the current radius.
            // Passing through radius zero would put the lens inside the hood.
            distance=fromDistance+(Abs(goal)-fromDistance)*w;
            orbit=fromOrbit+((goal>0?1:0)-fromOrbit)*w;
        }
        public void Press(double time)
        {
            if(pressed) return;
            pressed=true;started=time;consumed=false;
        }
        public void Update(double time)
        {
            if(pressed && !consumed && !front && time-started>=Threshold-1e-8)
            { front=true;Go(1,started+Threshold); }
            Sample(time);
        }
        public void Release(double time)
        {
            if(!pressed)return;
            Update(time);pressed=false;
            if(consumed)return;
            if(!front) back=!back;
            front=false;Go(back?-1:0,time);
        }
        public void Action(double time)
        {
            Update(time);
            if(!front)return;
            consumed=true;front=false;Go(back?-1:0,time);
        }
    }
}
