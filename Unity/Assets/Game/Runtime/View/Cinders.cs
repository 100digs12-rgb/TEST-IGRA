using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class CinderBurst
        {
            public Glint site;
            public Sunbird phoenix;
            public Vector3 approach;
            public float span;
            public bool faded;
        }
        void CollectFlame(PlayerState p,ItemView piece,float k,float dt)
        {
            float t=p.Phase;
            int tier=p.Held.weapon.rarity;
            Vector3 where=piece.tip.position;
            var outside=p.Look.U();
            var across=Lateral(outside);
            var vert=Vector3.Cross(outside,across);
            float r=k*.271f*(.81f+.081f*tier)*(1-.36f*t);
            if(tier==3 && p.poseTime>=.2f)
            {
                float open=InverseLerp(.2f,rules.staff.ultimate_s,p.poseTime);
                Bird(p.Id).Draw(where,outside,Lerp(12,30,open),.165f*k*V.Smooth(open));
            }
            if(Chance(29+tier*5,dt))
            {
                float a=Random(0,2*PI);
                var offset=(across*Sin(a)+vert*Cos(a))*r;
                sparks.Add("Glow",where+offset,-offset*5,.011f*k,.193f,0,2.1f);
            }
            var hot=filigree[0];
            float bright=1.36f*Sin(PI*t);
            int lobes=tier==2?2:tier+2;
            for(int j=0;j<lobes;j++)
            {
                Vector3 a=where;
                float phase=j*2*PI/lobes+t*(tier==1?13.33f:4.617f);
                for(int q=1;q<=9;q++)
                {
                    float f=q/9f;
                    float angle=phase+f*(tier==2?.873f:1.886f);
                    var bend=across*Sin(angle)+vert*Cos(angle);
                    Vector3 b=where+bend*r*f-outside*(f*r*.817f);
                    var tone=Bright(Color.Lerp(hot,pigment[0],f),bright);
                    float w=k*.038f*(1.12f-f);
                    Thread(a,b,tone,Bright(tone,bright*(1-f*f)),w,w*.81f);
                    a=b;
                }
            }
        }
        static float SpanFor(Vector3 from,Vector3 to)=>Clamp(Vector3.Distance(from,to)*.179f,.296f,1);
        // A ribbon is sampled in the time domain of its feather. It bends
        // through a fast reversal even if it falls between two displayed frames.
        void FeatherWake(FireFlight f,Vector3 forward,Vector3 up,float span,float u,float dt)
        {
            var hot=filigree[0];
            var warm=pigment[0];
            float life=Clamp01((1.12f-u)*4.1f)*Clamp01(u*5.25f);
            int count=app.Config.particles<1?4:7;
            for(int i=0;i<6;i++)
            {
                int row=i%3;
                if(row==2 && app.Config.particles<1)continue;
                float length=.206f-.033f*row;
                float width=span*(.033f-.006f*row);
                float intensity=life*(.91f-.171f*row);
                Color color=Bright(hot,intensity);
                Vector3 prev=default;
                float old=width;
                for(int j=0;j<=count;j++)
                {
                    float t=(float)j/count;
                    float a=Max(0,u-length*t);
                    float k=Lerp(.165f*f.scale,span,V.Smooth(a*2.52f));
                    var p=Vector3.Lerp(f.a,f.b,a)-forward*(.741f*k*a)+up*(.249f*Sin(a*PI)*k);
                    var tip=f.bird.WingTip(i,30+24*a,p,k);
                    if(j==0)
                    {
                        if(Chance(24,dt))
                            sparks.Add("Glow",tip,Scatter(.71f)-forward*.762f+up*.62f,
                                k*.029f,.23f+row*.046f,.92f,2.7f);
                        if(row==0)Twinkle(tip,.116f*k,hot,.76f*life,elapsed*6);
                    }
                    else
                    {
                        float w=width*(1-.79f*t);
                        var edge=Bright(Color.Lerp(hot,warm,Min(1,t*3)),intensity*(1-t*t));
                        Thread(prev,tip,color,edge,old,w);
                        Thread(prev,tip,Bright(warm,color.a*.321f),Bright(warm,edge.a*.27f),old*3,w*3);
                        old=w;color=edge;
                    }
                    prev=tip;
                }
            }
        }
        bool TrackShot(FireFlight f,float dt)
        {
            if(!f.begun)
            {
                f.begun=true;
                f.a=Nozzle(f.owner,f.a);
                f.scale=FirstPerson && f.owner==PointOfView?.Id?CameraScale:1;
            }
            float t=(elapsed-f.start)/Max(.001f,f.duration);
            float u=Clamp01(t);
            var offset=f.b-f.a;
            var forward=offset.sqrMagnitude>.000001f?offset.normalized:Vector3.forward;
            var side=Lateral(forward);
            var up=Vector3.Cross(forward,side);
            var lead=f.a+offset*u;
            var tail=Vector3.Lerp(f.a,f.b,Max(0,(u-.32f)*.81f));
            var hot=filigree[0];
            if(f.bird!=null)
            {
                if(elapsed-f.start>f.duration+.379f){f.bird.Hide();return true;}
                float span=SpanFor(f.a,f.b);
                float rise=V.Smooth(u*2.52f);
                float size=Lerp(.165f*f.scale,span,rise);
                // The beak reaches the fixed point. Its trailing feathers end
                // behind the breast even on a short shot by a wall.
                var center=lead-forward*(.741f*size*u)+up*(.249f*Sin(u*PI)*size);
                f.bird.Draw(center,forward,30+24*u,size);
                grading.Wash(center,hot,.476f,1.98f,size);
                if(u>.03f && u<1)
                {
                    FeatherWake(f,forward,up,span,u,dt);
                    for(int j=-1;j<=1;j++)
                    {
                        var finish=center+side*(j*.346f*size)-forward*(1.06f*size);
                        var rear=tail+up*(.108f*Sin(12*u+j)*size);
                        Thread(rear,finish,Bright(pigment[0],.059f),Bright(hot,.68f),.02f,.116f*size);
                        if(Chance(39,dt))
                        {
                            var v=side*(j*1.52f)+up*Random(-.451f,.95f);
                            sparks.Add("Glow",finish+Scatter(.061f),v,.021f*size,.366f,.981f,3.664f);
                        }
                    }
                }
                return false;
            }
            if(t>=1.55f)return true;
            float w=.107f*(.61f+.164f*f.tier)*Clamp01(1.61f-t);
            Thread(tail,lead,Bright(pigment[0],.251f),Bright(pigment[0],1.23f),w*.61f,w*1.83f);
            Thread(tail,lead,Bright(hot,.261f),Bright(hot,1.322f),w*.07f,w);
            Twinkle(lead,w*2.34f,hot,1.152f,u*3);
            if(u>.04f && u<1)grading.Wash(lead,pigment[0],.531f,1.988f,Sin(PI*u));
            if(u<1 && Chance(60,dt))Burst("Flame",lead,3,.75f,.039f,.12f,1,.43f);
            return false;
        }
        void StartCinders(Pulse cue)
        {
            int tier=cue.number;
            var g=new Glint{school=School.Fire,great=true,start=cue.end.U(),stop=cue.origin.U(),
                rank=tier,owner=cue.actor,lifetime=rules.staff.stream.duration_s[tier]};
            var c=new CinderBurst{site=g};
            if(tier==3)
            {
                // A late network pulse may arrive after several other owners'
                // shots. Pair only the original flight with the same destination.
                for(int i=0;i<releases.Count;i++)
                {
                    var f=releases[i];
                    if(f.bird==null || f.owner!=cue.actor || (f.b-g.stop).sqrMagnitude>.0064f)continue;
                    c.phoenix=f.bird;
                    g.start=f.a;
                    releases.RemoveAt(i);break;
                }
                if(c.phoenix==null)c.phoenix=Bird(0);
            }
            c.approach=(g.stop-g.start).normalized;
            c.span=SpanFor(g.start,g.stop);
            ContactSite(g,rules.magic.coal);
            cinders.Add(c);
            if(tier==3)
            {
                Burst("Glow",g.hit,21,1.621f,.021f,.785f,3.1f,1.576f);
                Burst("Flame",g.hit,13,1.718f,.053f,.637f,2.86f,1.76f);
            }
            int parts=3+tier*2+app.Config.particles;
            for(int j=0;j<parts;j++)
            {
                float a=2*PI*j/parts+Random(-.32f,.32f);
                var dir=Orbit(a);
                var push=dir*Random(.411f,1.0f)+Vector3.up*Random(.17f,.471f);
                var ash=Color.Lerp(new Color(.068f,.028f,.039f,.571f),new Color(.237f,.091f,.059f,.413f),Random(.061f,.93f));
                dust.Add(g.foothold+dir*.192f+Vector3.up*.132f,push,ash,.399f+tier*.126f,
                    Random(.614f,.816f)*g.lifetime,.62f,.72f);
            }
        }
        bool Afterglow(CinderBurst c,float dt)
        {
            var g=c.site;
            float t=g.age;
            g.age+=dt;
            if(t>g.lifetime)
            {
                c.phoenix?.Hide();
                return true;
            }
            float fade=1-V.Smooth(t/g.lifetime);
            float flash=1-V.Smooth(t/.351f);
            var red=pigment[0];
            var hot=filigree[0];
            var gold=new Color(1.576f,.861f,.18f);
            int parts=rules.magic.coal.rays;
            if(g.rank==3)
            {
                FireFigures++;
                if(t<.65f)
                {
                    float stop=V.Smooth(t/.27f);
                    var anchor=g.stop-c.approach*(.741f-.375f*stop)*c.span;
                    c.phoenix.Draw(anchor,c.approach,54+60*t,c.span);
                    if(t<.283f)
                        for(int i=0;i<6;i++)
                            if(Chance(19,dt))
                            {
                                var at=c.phoenix.WingTip(i,54+60*t,anchor,c.span);
                                sparks.Add("Glow",at,(at-anchor)*1.091f+Vector3.up*.759f+Scatter(.84f),
                                    c.span*.027f,.44f,2.7f,2.1f);
                            }
                }
                if(!c.faded && t>=.65f)
                {
                    c.phoenix.Hide();c.phoenix=null;c.faded=true;
                }
                grading.Wash(g.hit,red,.987f,4.23f,fade*(.87f+.13f*Sin(t*32)));
                if(t<.071f)Twinkle(g.hit,.381f,gold,.72f*flash);
                SolarBlaze(c,dt,fade);
            }
            else if(t<.48f)
            {
                float q=Clamp01(t/.48f);
                Twinkle(g.hit,(.63f+.24f*g.rank)*flash,gold,flash*1.237f,(g.rank==2?.742f:0)+t*.31f);
                for(int i=-2;i<=2;i++)
                {
                    float length=Sin(PI*q);
                    Vector3 outward=Orbit(i*.74f)*.89f-g.axis*.641f;
                    if(g.rank==0)outward=g.side*(i*.56f)+g.up*(1.17f-.22f*Abs(i))-g.axis*.753f;
                    if(g.rank==1)outward=Orbit(t*15+i*1.24f)*(.657f+q*.272f)+Vector3.up*(.461f+.52f*q);
                    if(g.rank==2)outward=g.side*(i<0?-1:1)+g.up*((i&1)==0?-1:1);
                    var d=outward*(.51f+q*.69f);
                    Thread(g.hit+d*q*q,g.hit+d*SmoothStep(.16f,1,q),Bright(hot,1.086f*length),Bright(red,.129f),
                        length*.172f,0);
                }
            }
            if(t<.68f)
            {
                float front=1-Pow(1-Clamp01(t/.364f),2);
                WaveEdge(g,front,1.49f*(1-V.Smooth(t/.68f)),red,hot);
            }
            if(g.rank is 0 or 3 && t<.763f)
            {
                for(int j=0;j<parts;j++)
                    FaultLine(g,j,Min(1,t/.196f),(.41f+.741f*flash)*(1-V.Smooth(t/.763f)),.029f,hot,red);
            }
            return false;
        }
        void SolarBlaze(CinderBurst c,float dt,float fade)
        {
            var g=c.site;
            float h=g.age;
            float wake=V.Smooth((h-.062f)/.291f);
            float burn=1-V.Smooth((h-.624f)/1.246f);
            float size=wake*burn*c.span;
            if(size<.01f)return;
            var red=pigment[0];var gold=filigree[0];
            for(int j=0;j<9;j++)
            {
                float a=j*2.39996f+h*.713f;
                var dir=Orbit(a);
                float phase=h*8.116f+j*1.66f;
                float height=size*(1.084f+.441f*Cos(phase)+.396f*Sin(phase*.692f)+.225f*(j%3));
                Vector3 prev=g.foothold+dir*.164f;
                int steps=9;
                for(int i=1;i<=steps;i++)
                {
                    float u=i/(float)steps;
                    var sway=Orbit(a+Sin(u*5.856f-h*3.14f)*.816f);
                    Vector3 p=g.foothold+Vector3.up*(u*height)+sway*((.21f+u*.631f)*size);
                    float w=(1.03f-u)*.373f*size;
                    var hot=Bright(Color.Lerp(gold,red,u),(.76f+.17f*Sin(phase))*burn);
                    Thread(prev,p,hot,Bright(red,.67f*burn),w,w*.78f);
                    prev=p;
                }
                if(Chance(4.3f*fade,dt))
                {
                    sparks.Add("Glow",prev,dir*.41f+Vector3.up*.704f,.018f,.452f,-1.92f,3.8f);
                    dust.Add(prev,dir*.274f+Vector3.up*.483f,new Color(.099f,.038f,.058f,.439f*fade),
                        .356f,.832f,.26f,.935f);
                }
            }
            if(!c.faded)return;
            // Keep individual coal pockets alive after the last detached feather.
            for(int j=0;j<8;j++)
            {
                var d=Orbit(j*.7854f);
                var p=g.foothold+d*(.291f+.36f*Abs(Sin(112.6f*j)));
                float k=size*(.81f+.25f*Sin(j+h*14.15f));
                Twinkle(p,.258f*k,red,k,4*h+j);
            }
        }
    }
}
