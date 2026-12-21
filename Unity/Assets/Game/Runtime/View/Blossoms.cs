using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        void Seed(Vector3 center,Vector3 up,float size,float open,float twist,float settle)
        {
            int n=rules.magic.venom.rays;
            var plane=Quaternion.FromToRotation(Vector3.up,up);
            float outwards=(open*.08f+settle*.56f)*size;
            float radius=.032f*size+outwards;
            for(int j=0;j<n;j++)
            {
                float a=2*PI*j/n+twist;
                var axis=plane*Quaternion.Euler(0,a*Rad2Deg,0);
                float bend=-4+open*(96+Sin(j*77.14f)*14)+settle*68;
                var turn=axis*Quaternion.Euler(bend,180,4*Sin(j));
                var where=center+axis*Vector3.forward*radius;
                float length=size*(1+Sin(j*93.6f)*.119f);
                cameos.Add(Accent.Husk,where,turn,length,.914f,.64f+.652f*open);
            }
        }
        void Spore(Glint g,SpellMotion.Shape s,Color ink,Color trim,bool first)
        {
            float h=g.age;
            float front=V.Smooth(h/s.front_s);
            float u=Clamp01(h/s.burst_s);
            float release=V.Smooth((h-s.hold_s)/.661f);
            float scale=(.83f+.079f*g.rank)*s.height_m;
            Vector3 pit=g.hit+(g.foothold-g.hit)*(.74f*release);
            Seed(pit,Vector3.up,scale*(.29f+.71f*V.Smooth(h/.161f))*(1-release),
                front,.26f+1.79f*h,release);
            float rise=1-Pow(1-Clamp01((h-.119f)/.459f),2);
            float fade=1-V.Smooth((h-.528f)/.838f);
            float swell=Sin(PI*Clamp01((h-.079f)/.634f));
            var center=pit+Vector3.up*(.167f+.146f*front);
            Twinkle(center,swell*.73f,trim,swell*1.61f,-.58f+h*3);
            int count=10+(g.rank+app.Config.particles)*3;
            for(int i=0;i<count;i++)
            {
                float start=.101f+.171f*Abs(Sin(451.695f*i));
                float a=i*2.39996f+g.owner;
                var d=Orbit(a);
                int bin=RoundToInt(Repeat(a,PI*2)/(PI*2)*g.reach.Length)%g.reach.Length;
                float reach=g.reach[bin];
                float dist=reach*(.54f+.44f*Sin(i*82.6f));
                float period=.615f+.386f*Abs(Cos(i*7.77f));
                float age=h-start;
                if(age<0 || age>period)continue;
                float t=age/period;
                float envelope=4*t*(1-t);
                var landing=Crest(g,d,dist)+Vector3.up*.016f;
                float height=.439f+.921f*Abs(Sin(i*12.153f));
                Vector3 p=Vector3.Lerp(g.hit,landing,t)+Vector3.up*height*envelope;
                Vector3 tangent=landing-g.hit+Vector3.up*(4*height*(1-2*t));
                var back=-tangent.normalized;
                float extrude=(.117f+.077f*Sin(i*41.51f))*(1.41f-.41f*t)*scale;
                var turn=Quaternion.FromToRotation(Vector3.up,back)*Quaternion.Euler(0,i*127,0);
                cameos.Add(Accent.Nectar,p,turn,extrude*(1-V.Smooth((t-.856f)/.144f)),.75f,.63f+.54f*envelope);
                float size=(.059f+.033f*Cos(a))*envelope;
                Thread(p,p+back*(size*4.44f),Bright(ink,swell),Bright(ink,0),size*.81f,0);
                if(age<app.Frame)
                {
                    dust.Add(g.hit+d*.12f,(landing-g.hit)*.81f+Vector3.up*.731f,
                        new Color(.151f,.316f,.021f,.43f),.51f+.211f*Sin(i),.94f,-.55f);
                }
                if(age<.347f && i%4==0)
                    Twinkle(p,.125f*envelope,trim,envelope*1.3f,a);
            }
            if(first)
            {
                for(int i=0;i<7;i++)
                {
                    var q=Orbit(i*2.39996f);
                    dust.Add(g.hit+q*.079f,q*.627f+Vector3.up*.163f,
                        new Color(.024f,.012f,.026f,.68f),.491f,.644f,.106f);
                }
            }
            if(rise<.032f)return;
            for(int i=0;i<s.rays;i++)
            {
                float r=g.reach[4*i];
                if(r<.1f)continue;
                Vector3 d=Orbit(i*2*PI/s.rays);
                Vector3 side=Vector3.Cross(d,Vector3.up);
                float offset=(.5f+.18f*Cos(15.9f*i));
                Vector3 before=g.foothold;
                for(int j=1;j<=6;j++)
                {
                    float t=j/6f;
                    Vector3 q=Orbit((i-.63f+t*t*.63f)*2*PI/s.rays);
                    var next=Crest(g,q,t*r*rise*.93f);
                    next.y+=.034f+.053f*Sin((2*t+i)*2.918f);
                    float w=fade*Sin(PI*t)*.144f;
                    stroke.Span(before,next,side*w,side*w*.91f,Bright(ink,fade*.56f),Bright(ink,fade*.51f));
                    before=next;
                }
                if(h-app.Frame<.293f+i*.033f && h>=.293f+i*.033f)
                {
                    var p=Crest(g,d,offset*r)+Vector3.up*.109f;
                    dust.Add(p,d*.416f,new Color(.122f,.269f,.031f,.51f),1.08f,1.076f,.059f,.439f);
                }
            }
        }
        void Lotus(Vector3 tip,float k,Vector3 facing,float strength,float age)
        {
            var s=rules.magic.life;
            var c=pigment[(int)School.Heal];var gold=filigree[(int)School.Heal];
            float height=s.height_m*k;
            var normal=Vector3.Slerp(Vector3.up,facing,.345f);
            var axis=Quaternion.FromToRotation(Vector3.up,normal);
            float twist=age*1.46f+.11f*Sin(age*6.79f);
            float pulse=.5f+.5f*Cos(age*11.3f);
            var basePos=tip-normal*height*.196f;
            for(int i=0;i<s.rays;i++)
            {
                float a=twist+i*2*PI/s.rays;
                float tilt=12+(59+12*Sin(i*16.8f+age*7))*strength;
                var turn=axis*Quaternion.Euler(0,Rad2Deg*a,0)*Quaternion.Euler(tilt,180,0);
                float extent=height*(.45f+.55f*strength)*(.97f+.116f*Cos(age*10.4f+3.7175f*i));
                cameos.Add(Accent.Leaf,basePos,turn,extent,1.07f,.38f+1.017f*pulse);
                if(i%2==0)
                {
                    var end=basePos+turn*Vector3.up*extent;
                    Twinkle(end,.062f*k*(.76f+pulse),gold,1.233f*strength,a);
                }
            }
            Twinkle(tip,.267f*k,c,1.8f*pulse+.65f,twist);
            for(int j=0;j<3;j++)
            {
                float r=height*(1.14f+.065f*j)*strength;
                float theta=-2.87f*age+2*PI*j/3;
                Color tone=j==1?gold:c;
                Vector3 previous=tip+axis*Orbit(theta)*r;
                for(int m=1;m<=12;m++)
                {
                    float t=m/12f;
                    Vector3 u=Orbit(theta+1.57f*t);
                    var offset=u*r+Vector3.up*(height*.281f*Sin(t*2.761f+j));
                    var p=tip+axis*offset;
                    float width=k*Sin(t*PI)*.033f;
                    Thread(previous,p,Bright(tone,1.54f),Bright(tone,1.15f),width,width*.82f);
                    previous=p;
                }
            }
        }
    }
}
