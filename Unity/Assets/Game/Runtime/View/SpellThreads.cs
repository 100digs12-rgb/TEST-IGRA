using Abyss.Core;
using UnityEngine;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly Color[] pigment=new Color[5], filigree=new Color[5];
        void InitThreads()
        {
            for(int i=0;i<5;i++)
            {
                var design=rules.magic.For((School)i);
                pigment[i]=ConvertSpace.Hex(design.hue).linear;
                filigree[i]=ConvertSpace.Hex(design.detail).linear;
            }
        }
        static Color Bright(Color c,float energy)
        {
            c.a=Max(0,energy);return c;
        }
        static Vector3 Orbit(float theta)=>new Vector3(Sin(theta),0,Cos(theta));
        static Vector3 Lateral(Vector3 n)=>Vector3.Cross(Abs(n.y)<.983f?Vector3.up:Vector3.forward,n).normalized;
        void Thread(Vector3 from,Vector3 to,Color a,Color b,float w,float v)
        {
            var normal=Vector3.Cross(to-from,eye.transform.position-from).normalized;
            stroke.Span(from,to,normal*w,normal*v,a,b);
        }
        void Twinkle(Vector3 center,float size,Color tint,float power,float roll=0)
        {
            if(size<.002f || power<=.003f)return;
            Vector3 x=eye.transform.right*Cos(roll)+eye.transform.up*Sin(roll);
            Vector3 y=eye.transform.up*Cos(roll)-eye.transform.right*Sin(roll);
            var col=Bright(tint,power);
            var edge=Bright(col,0);
            for(int i=0;i<4;i++)
            {
                var a=(i<2?x:y)*size*(i%2==0?1:-1);
                var b=(i<2?y:x)*(size*(i<2?.13f:.21f));
                stroke.Span(center,center+a*(i<2?1:.64f),b,b*.04f,col,edge);
            }
        }
        void ChargeEffect(PlayerState p,float dt)
        {
            if(p.CastingFlame)return;
            if(p.pose!=Pose.Shoot && p.pose!=Pose.Ultimate && p.pose!=Pose.Summon)return;
            var weapon=(p.visual??p.Held)?.weapon;
            if(weapon==null || weapon.FireStaff)return;
            Vector3 tip=Nozzle(p.Id,p.Eye(rules).U()+Vector3.up*.487f);
            float k=FirstPerson && p==PointOfView?CameraScale:1;
            var s=weapon.school;
            int id=(int)s;
            bool normal=p.pose==Pose.Shoot;
            float t=Clamp01(p.poseTime/Max(.01f,p.duration));
            float gain=normal?.57f:1;
            float scale=k*(.92f+weapon.rarity*.061f);
            float z=normal?V.Smooth(t):V.Smooth(p.poseTime/.236f);
            float radius=scale*gain*(.315f-.105f*z);
            var aim=p.Look.U();
            var across=Lateral(aim);
            var above=Vector3.Cross(aim,across);
            if(Chance((normal?17:36)+weapon.rarity*5,dt))
            {
                float phase=Random(0,PI*2);
                var off=(across*Sin(phase)+above*Cos(phase))*radius+aim*Random(-.03f,.12f)*k;
                sparks.Add(auraNames[id],tip+off,-off*5,k*gain*.017f,.19f,-k*.68f,1.76f);
            }
            if(!normal && s==School.Heal)
            {
                float open=V.Smooth((p.poseTime+.038f)/rules.magic.life.front_s);
                float relax=1-.6f*V.Smooth((p.poseTime-(p.duration-.143f))/.143f);
                Lotus(tip,k*(.89f+weapon.rarity*.06f)*relax*(k<.99f?.53f:1),aim,open,p.poseTime);
                return;
            }
            if(!normal && s==School.Poison)
            {
                Seed(tip+aim*(.085f*z*k),aim,k*.21f*z,0,elapsed*3.1f,0);
            }
            if(!normal && s==School.Frost)
            {
                for(int j=0;j<6;j++)
                {
                    float a=PI*j/3+elapsed*2.7f;
                    Vector3 u=across*Cos(a)+above*Sin(a);
                    Vector3 start=tip+u*(radius*.67f);
                    cameos.Add(Accent.Rime,start,Quaternion.FromToRotation(Vector3.up,(u+aim*.53f).normalized),
                        .121f*scale*z*(.82f+.15f*Sin(a*3+elapsed)),.65f);
                }
            }
            var tint=pigment[id];
            Twinkle(tip,radius*z*(s==School.Rage?1.8f:.97f),tint,1.4f+z*1.7f,elapsed);
            if(normal && weapon.rarity<1)return;
            int spokes=normal?2:(s==School.Rage?5:3);
            for(int j=0;j<spokes;j++)
            {
                Vector3 prev=tip;
                var c=Bright(j%3==0?filigree[id]:tint,.67f+1.4f*z);
                float w=.021f*gain*scale*(.48f+z);
                float bias=j*PI*2/spokes+6*p.poseTime;
                for(int i=1;i<=9;i++)
                {
                    float q=i/9f;
                    bool charge=s==School.Rage;
                    float a=bias+q*(charge?.48f:2.13f);
                    float noise=charge?.37f*Sin(i*13.85f-j*27.4f+Floor(elapsed*19)*.94f):0;
                    var u=across*Cos(a+noise)+above*Sin(a+noise);
                    Vector3 pt=tip+(u*(1.212f-q*.38f)-aim*(.3f+q*.261f))*radius*q;
                    Thread(prev,pt,c,Bright(c,c.a*(1-q*q)),w*(1.11f-q),w*(1.01f-q));
                    prev=pt;
                }
            }
        }
        void Trail(Glint g)
        {
            var id=(int)g.school;
            var s=rules.magic.For(g.school);
            float h=g.age;
            bool first=!g.begun;
            var ink=pigment[id];var trim=filigree[id];
            if(first)
            {
                g.begun=true;
                g.start=Nozzle(g.owner,g.start);
                g.actorScale=FirstPerson && g.owner==PointOfView?.Id?CameraScale:1;
                ContactSite(g,s);
                var surface=auraNames[id];
                int rank=Max(0,g.rank);
                Burst(surface,g.start,4+rank,.64f*g.actorScale,.017f*g.actorScale,.21f,-g.actorScale*.87f,.11f*g.actorScale);
                Burst(surface,g.hit,(g.great?14:7)+rank*2,g.great?2.36f:.935f,g.great?.041f:.027f,.44f,2,.81f);
                if(rank>0 && g.school!=School.Poison)
                    Burst(jewelNames[rank],g.hit,rank*2,1.26f,.018f,.614f,4,1.38f);
                if(g.great && g.school!=School.Poison)Burst("Star",g.hit,10,2.38f,.024f,.46f,3,1.15f);
            }
            float flare=1-V.Smooth(g.age/(g.great?g.lifetime*.79f:.287f));
            float tide=Min(1,h/s.front_s);
            if(g.great && g.school==School.Frost)
                grading.Wash(g.foothold+Vector3.up*.29f,ink,.42f+.18f*flare,1.87f+2.142f*tide,flare);
            else if(g.great && g.school==School.Poison)
                grading.Wash(Vector3.Lerp(g.hit,g.foothold,tide*.62f),ink,.24f+.18f*flare,1.14f+2.167f*tide,flare);
            else grading.Wash(g.hit,ink,g.great?.84f:.42f,g.great?2.871f:1.403f,flare);
            float d=Max(.1f,Vector3.Distance(g.start,g.hit));
            float u=Clamp01(h/(g.great?rules.magic.threadBurst_s:rules.magic.thread_s));
            float k=(.9f+.089f*g.rank)*(g.great?1.64f:1);
            if(u<1 && d>.14f)
            {
                int count=g.school==School.Heal?2:(g.rank>=1||g.great)?3:1;
                int parts=Clamp(CeilToInt(d*2.9f),10,46);
                for(int i=0;i<count;i++)Weave(g,first,i,d,u,k,parts,ink,trim);
                Twinkle(g.start,k*g.actorScale*.219f*(1-u),ink,1.18f+2.7f*(1-u),h*6);
            }
            float bloom=1-V.Smooth(h/(g.great?.273f:.184f));
            Twinkle(g.hit,k*.47f*bloom,ink,1.69f*bloom,.51f+h*3);
            Twinkle(g.hit,k*.29f*bloom,trim,1.21f*bloom,-.26f);
            if(!g.great)
            {
                Splinters(g,k,ink,trim);
                return;
            }
            switch(g.school)
            {
                case School.Frost:IceField(g,s,ink,trim);break;
                case School.Poison:Spore(g,s,ink,trim,first);break;
                case School.Rage:Fault(g,s,ink,trim);break;
            }
        }
        void Weave(Glint g,bool first,int i,float d,float u,float scale,int parts,Color ink,Color trim)
        {
            bool main=i==0;
            float f0=u*u*.928f;
            float phase=(main?0:i==1?PI:-.72f)+u*3.78f;
            float spread=Min(.105f,d*.022f)*scale;
            var s=g.school;
            float w=scale*(s==School.Rage?.055f:.036f)*(main?1:s==School.Heal?.68f:.34f)*(1-u*u);
            float energy=(main?1.39f:1.04f)*(1-u*u);
            Color tint=Bright(main?ink:trim,energy);
            Vector3 prev=Vector3.Lerp(g.start,g.hit,f0);
            float width0=0;
            for(int j=1;j<=parts;j++)
            {
                float t=j/(float)parts;
                float f=Lerp(f0,1,t);
                float offset=Sin(PI*t)*spread;
                var center=Vector3.LerpUnclamped(g.start,g.hit,f);
                float wave=phase-12*f;
                var orbit=g.side*Cos(wave)+g.up*Sin(wave);
                Vector3 next=s switch
                {
                    School.Heal=>center+orbit*offset,
                    School.Poison=>center+(orbit*(main?.39f:1)+g.up*.79f)*offset,
                    School.Rage=>center+offset*(g.side*Sin(17.431f*j+i*8.435f+Floor(4*u)*23)+g.up*Sin(30.47f*j-i*7.216f))*1.59f,
                    School.Frost=>center+(!main?g.side*(i==1?1:-1)+g.up*.37f:Vector3.zero)*offset,
                    _=>center+g.up*offset*Sin(wave)*.63f
                };
                float amplitude=.52f+Sin(PI*t)*.46f+.2f*Sin(wave*1.37f);
                float width=w*amplitude*Min(1,t*12)*Lerp(g.actorScale,1,Min(1,2.4f*f));
                Thread(prev,next,tint,tint,width0,width);
                if(main)
                {
                    var shade=Bright(ink,energy*.225f);
                    Thread(prev,next,shade,shade,width0*3.68f,width*3.68f);
                }
                if(main && first && j%4==0 && g.rank>0)
                    sparks.Add(auraNames[(int)s],next,Scatter(.251f),.012f,.352f,0);
                if(main && s==School.Poison && j%5==1 && t>.15f)
                {
                    var vel=g.up*Sin(j)*.34f+g.side*Cos(j)*.48f;
                    var fall=(vel-Vector3.up*(u*u*.82f))*u*.14f;
                    cameos.Add(Accent.Nectar,next+fall,Quaternion.FromToRotation(Vector3.up,-g.axis),w*2*(1+.34f*Cos(j)));
                }
                prev=next;width0=width;
            }
        }
        void Splinters(Glint g,float scale,Color ink,Color trim)
        {
            float t=Clamp01(g.age/g.lifetime);
            int count=Max(3,4+g.rank);
            for(int i=0;i<count;i++)
            {
                float a=i*2.4f;
                Vector3 outward=(g.side*Sin(a)+g.up*Cos(a)-g.axis*(.32f+.22f*Sin(i))).normalized;
                float size=scale*(.86f+.26f*Sin(13.18f*i));
                Vector3 anchor=g.hit+outward*(t*size*.43f)-Vector3.up*(t*t*.169f);
                float w=(1-t)*size;
                if(g.school==School.Poison || g.school==School.Frost || g.school==School.Heal)
                {
                    var kind=g.school switch {School.Frost=>Accent.Rime,School.Heal=>Accent.Leaf,_=>Accent.Nectar};
                    cameos.Add(kind,anchor,Quaternion.FromToRotation(Vector3.up,outward)*Quaternion.Euler(0,91*i,0),w*.144f,.79f);
                }
                else Thread(anchor,anchor+outward*.18f*w,Bright(ink,1.39f),Bright(trim,.1f),.024f*w,0);
            }
        }
    }
}
