using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        void ContactSite(Glint g,SpellMotion.Shape design)
        {
            Vector3 offset=g.stop-g.start;
            g.axis=offset.sqrMagnitude>.00001f?offset.normalized:eye.transform.forward;
            g.side=Lateral(g.axis);g.up=Vector3.Cross(g.axis,g.side);
            g.hit=g.stop-g.axis*Min(.074f,offset.magnitude*.19f);
            if(!g.great)return;
            var map=app.Sim.map;
            var ground=g.hit;
            ground.y=map.FloorAt(ground.Sim(),.013f)+.034f;
            g.foothold=ground;
            float radius=rules.staff.schools.Get(g.school).radius_m;
            bool area=radius>0;
            if(area)
            {
                float vertical=g.hit.y-ground.y;
                radius=Min(rules.magic.radiusLimit_m,Sqrt(Max(0,radius*radius-vertical*vertical)));
            }
            else radius=Abs(ground.y-g.hit.y)>2.35f?0:1.034f;
            g.reach=new float[design.rays*4];
            for(int i=0;i<g.reach.Length;i++)
            {
                var heading=Orbit(i*2*PI/g.reach.Length);
                float r=map.Ray((ground+Vector3.up*.067f).Sim(),heading.Sim(),radius,"Target0","Target1");
                g.reach[i]=Max(0,r-.044f);
            }
        }
        // The visible front stops at a wall. It samples the real support
        // surface on stairs, shelves and gallery landings.
        Vector3 Crest(Glint g,Vector3 heading,float r)
        {
            Vector3 p=g.foothold+heading*r;
            var floor=app.Sim.map.FloorAt((p+Vector3.up*.24f).Sim(),.014f);
            p.y=Clamp(floor+.029f,p.y-.26f,p.y+.265f);
            return p;
        }
        void FaultLine(Glint g,int j,float front,float gain,float size,Color core,Color outer)
        {
            int steps=8;
            float reach=g.reach[j*4];
            if(reach<.19f || front<=.01f || gain<=0)return;
            var along=Orbit(j*8*PI/g.reach.Length);
            var side=Vector3.Cross(Vector3.up,along);
            Vector3 a=g.foothold;
            for(int k=1;k<=steps;k++)
            {
                float p=Min(k/(float)steps,front);
                float tangent=.062f*Sin(81.473f*k+j*211.051f)*(1.12f-p);
                Vector3 b=Crest(g,along,reach*p)+side*(tangent*reach);
                float burn=Clamp01(1-Abs(front-p)*3f);
                float width=size*Lerp(1.05f,.24f,p)*(1+burn*.48f);
                var edge=Bright(outer,gain*.32f);
                var c=Bright(core,gain*(.81f+burn));
                stroke.Span(a,b,side*(3.74f*width),side*(2.89f*width),edge,edge);
                stroke.Span(a,b,side*width,side*width*.84f,c,c);
                if(k%3==2 && p<front)
                {
                    float sign=Sin(j*9+k*16)<0?1:-1;
                    Vector3 middle=b+(along*.063f+side*(sign*.11f))*reach;
                    Vector3 end=middle+(along*.097f+side*(sign*.035f))*reach;
                    stroke.Span(b,middle,along*width*.71f,along*width*.38f,c,edge);
                    stroke.Span(middle,end,side*width*.48f,Vector3.zero,c,edge);
                }
                a=b;
                if(p>=front)break;
            }
        }
        void WaveEdge(Glint g,float t,float fade,Color ink,Color trim)
        {
            int n=g.reach.Length;
            if(fade<=.01f || t<=.016f)return;
            Vector3 last=default;float before=0;
            for(int i=0;i<=n;i++)
            {
                float r=g.reach[i%n]*t;
                var dir=Orbit(2*PI*i/n);
                var edge=Crest(g,dir,r);
                if(i>0 && r>.1f && before>.1f && Abs(r-before)<.55f)
                {
                    Vector3 axis=Vector3.Cross(Vector3.up,edge-last).normalized;
                    var a=Bright(ink,.55f*fade);
                    var b=Bright(trim,fade*(.41f+.43f*Abs(Sin(i*1.173f))));
                    float w=(i%2==0?.091f:.064f)*(.58f+.42f*fade);
                    stroke.Span(last,edge,axis*(w*1.56f),axis*w,a,b);
                    stroke.Span(last-axis*.129f,edge-axis*.129f,axis*(w*.18f),axis*(w*.27f),b,b);
                }
                last=edge;before=r;
            }
        }
        void IceField(Glint g,SpellMotion.Shape s,Color ink,Color trim)
        {
            float h=g.age;
            float fade=1-V.Smooth((h-s.hold_s)/(s.burst_s-s.hold_s));
            float front=1-Pow(1-Clamp01(h/s.front_s),2);
            float peak=1-V.Smooth((h-s.front_s)*2);
            int branches=s.rays;
            WaveEdge(g,front,fade*(.21f+peak*.84f),ink,trim);
            for(int i=0;i<branches;i++)
            {
                FaultLine(g,i,front,fade*(.42f+.91f*peak),.044f,trim,ink);
                int sprouts=2+(g.rank>1?1:0);
                for(int j=0;j<sprouts;j++)
                {
                    int key=i*sprouts+j;
                    int slot=(4*i+j*2)%g.reach.Length;
                    float r=g.reach[slot]*(j==0?.103f:j==1?.878f:.584f);
                    if(r<=.056f)continue;
                    float age=h-.048f-r*.096f-.031f*Abs(Cos(key*3.13f));
                    if(age<=0)continue;
                    float lift=(V.Smooth(age/.128f)+.124f*Sin(PI*Clamp01(age/.241f)))*fade;
                    var direction=Orbit(i*2*PI/branches+j*PI/branches);
                    float size=(j==0?.837f:j==1?.491f:.628f)+.149f*Sin(key*66.16f);
                    float height=s.height_m*size*(.84f+.071f*g.rank)*lift;
                    var p=Crest(g,direction,r)-Vector3.up*.052f;
                    var up=Vector3.up+direction*(.2f+.31f*Cos(key*9.81f));
                    var tilt=Quaternion.FromToRotation(Vector3.up,up.normalized);
                    cameos.Add(Accent.IceBlade,p,tilt*Quaternion.Euler(0,53*key,0),height,1.08f,.31f+.81f*peak);
                    var tangent=Vector3.Cross(direction,Vector3.up);
                    if(app.Config.particles>0 || j==0)
                        cameos.Add(Accent.Rime,p+tangent*(.107f*height),
                            Quaternion.FromToRotation(Vector3.up,(up+tangent*.81f).normalized),height*.66f,.84f);
                    if(app.Config.particles>1)
                        cameos.Add(Accent.Rime,p-tangent*(.118f*height),
                            Quaternion.FromToRotation(Vector3.up,(up-tangent*.76f).normalized),height*.431f);
                    if(age<.36f)
                        Twinkle(p+up*height,Min(1,.36f-age)*.53f,trim,1.3f,key*.618f);
                    if(age>=app.Frame && g.age>app.Frame)continue;
                    dust.Add(p+Vector3.up*.119f,direction*.346f+Vector3.up*.391f,
                        new Color(.22f,.572f,.783f,.44f),.51f,.683f,.114f,.67f);
                    sparks.Add("Frost",p+Vector3.up*.057f,direction*.78f+Vector3.up*1.936f,.046f,.571f,4.76f,2);
                }
            }
        }
        void Bolt(Vector3 origin,Vector3 end,float seed,float width,float fade,Color gold,Color blue)
        {
            var axis=(end-origin).normalized;
            var side=Lateral(axis);
            var up=Vector3.Cross(axis,side);
            float spread=Min(.286f,(end-origin).magnitude*.146f);
            Vector3 a=origin;
            for(int j=1;j<=7;j++)
            {
                float t=j/7f;
                Vector3 b=Vector3.LerpUnclamped(origin,end,t);
                b+=spread*Sin(t*PI)*(side*Cos(seed*71.37f+4.57f*j)+up*Sin(j*15.09f-seed*7.9f));
                var outer=Bright(blue,fade*.319f);
                var inner=Bright(gold,fade*(1.72f-t));
                float w=width*(1.11f-t*.89f);
                Thread(a,b,outer,outer,w*2.7f,w*2.6f);
                Thread(a,b,inner,inner,w,w*.95f);
                if(j==3 || j==5)
                {
                    var fork=b+(b-a)*.96f+side*(spread*Sin(seed*17.51f+j));
                    Thread(b,fork,Bright(blue,.962f*fade),outer,w*.64f,0);
                }
                a=b;
            }
        }
        void Fault(Glint g,SpellMotion.Shape s,Color ink,Color trim)
        {
            float h=g.age;
            float front=V.Smooth(h/s.front_s);
            float age=Clamp01((h-s.hold_s)/(s.burst_s-s.hold_s));
            float fade=1-V.Smooth(age);
            float flash=1-V.Smooth(h/.431f);
            float force=.81f+.081f*g.rank;
            var fire=new Color(1.69f,.88f,.24f);
            float tick=Floor(h*25);
            if(h<.421f && (g.hit-g.foothold).sqrMagnitude<5.4f)
                Bolt(g.foothold,g.hit,tick,.139f*force,flash,fire,ink);
            for(int i=0;i<s.rays;i++)
            {
                FaultLine(g,i,front,fade,.062f,fire,ink);
                float direction=i*2*PI/s.rays;
                var radial=Orbit(direction);
                var side=Vector3.Cross(Vector3.up,radial);
                float reach=g.reach[4*i];
                if(reach>.19f)
                {
                    var p=Crest(g,radial,reach*(.32f+.125f*Sin(31.87f*i)));
                    float e=Clamp01((h-i*.0068f)/.58f);
                    float jump=4*e*(1-e);
                    float rise=V.Smooth(e*6)*(1-V.Smooth((e-.431f)/.569f));
                    var lift=(.24f+.14f*Sin(i*13.612f))*jump;
                    p+=Vector3.up*(lift-.056f)+radial*.281f*e;
                    var tilt=Quaternion.LookRotation(radial)*Quaternion.Euler(12+614*e,38*i,17*Sin(8.7f*i));
                    float shard=s.height_m*rise*(.72f+.21f*Cos(i*41.947f))*force;
                    cameos.Add(Accent.Slag,p,tilt,shard,1.44f);
                }
                if(flash<.01f)continue;
                var target=g.hit+(radial*.92f+Vector3.up*Sin(i*712.12f))*(.46f+.37f*front);
                Bolt(g.hit,target,i+tick,.058f*force,flash,i%2==0?fire:trim,ink);
                if(i%2==0)Twinkle(target,(.15f+.11f*Sin(i))*flash,trim,flash*1.91f,direction);
                if(h<.223f)
                {
                    var a=g.hit+side*.046f;
                    var b=a+(side*Sin(i)+g.up*(i%2==0?.7f:-.61f)-g.axis*.31f)*front;
                    Thread(a,b,Bright(ink,flash*1.81f),Bright(fire,0),.179f*flash,0);
                }
            }
        }
    }
}
