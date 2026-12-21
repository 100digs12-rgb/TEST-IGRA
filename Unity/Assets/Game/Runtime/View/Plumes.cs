using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Wind and cloth dust are separate from physical debris. A plume expands
    // and curls slowly even after the surface fragments have fallen back.
    sealed class Plumes : System.IDisposable
    {
        struct Puff
        {
            public Vector3 start,speed;
            public Color pigment;
            public float size,age,seconds,buoyancy,roll,spin,flat;
            public int id;
        }
        readonly Brushwork clouds;
        readonly Puff[] puffs=new Puff[248];
        int count,serial;
        public Plumes(Transform parent)=>clouds=new Brushwork(parent,"Ворс и пыль","Look/Lint");
        public void Add(Vector3 position,Vector3 velocity,Color tint,float size,float life,float up,float flat=1)
        {
            if(count==puffs.Length || size<=0 || life<.01f)return;
            int id=serial++&255;
            puffs[count++]=new Puff{start=position,speed=velocity,pigment=tint,size=size,
                seconds=life,buoyancy=up,roll=flat>.93f?2.3794f*id:Sin(id)*.11f,spin=Sin(id*1.72f),
                id=id,flat=flat};
        }
        public void Draw(Camera eye,float dt)
        {
            var viewer=eye.transform.position;
            var up=eye.transform.up;
            var right=eye.transform.right;
            for(int j=0;j<count;j++)
            {
                ref var f=ref puffs[j];
                f.age+=dt;
                if(f.age>=f.seconds){f=puffs[--count];j--;continue;}
                float t=f.age/f.seconds;
                float expansion=Sqrt(t);
                Vector3 p=f.start+f.speed*(f.age*(1-.35f*t))+Vector3.up*(f.buoyancy*f.age*f.age);
                float distance=(p-viewer).magnitude;
                if(distance<.245f || Vector3.Dot(p-viewer,eye.transform.forward)<-.19f)continue;
                float opacity=Clamp01((distance-.245f)/(.48f+f.size*2.7f))*Clamp01(t*14.1f)*(1-t)*(1-t);
                var color=f.pigment;color.a*=opacity;
                float tilt=f.roll+f.spin*t*f.flat;
                float x=Sin(tilt),y=Cos(tilt);
                float radius=f.size*(.42f+.91f*expansion);
                var v=radius*(right*y+up*x);
                var h=radius*f.flat*(up*y-right*x);
                float key=f.id%32;
                clouds.Span(p-v,p+v,h,h,color,color,key+.0001f,key+.9999f);
            }
            clouds.Draw();
        }
        public void Clear(){count=0;clouds.Hide();}
        public void Dispose()=>clouds.Dispose();
    }

    public sealed partial class WorldView
    {
        void Stomp(Vector3 center,Vector3 facing,float strength,bool embers)
        {
            int amount=9+app.Config.particles*6;
            float radius=.46f*strength;
            var side=Vector3.Cross(Vector3.up,facing);
            for(int i=0;i<amount;i++)
            {
                float t=2*PI*i/amount+Random(-.17f,.17f);
                var d=Sin(t)*side+Cos(t)*facing;
                var p=center+(d+facing*(.41f*Cos(t)))*radius+Vector3.up*.053f;
                var color=Color.Lerp(new Color(.116f,.089f,.104f,.51f),
                    embers?new Color(.73f,.16f,.028f,.71f):new Color(.489f,.234f,.089f,.60f),Random(.18f,.89f));
                dust.Add(p,d*Random(.63f,1.67f)*strength+Vector3.up*Random(.05f,.52f),color,
                    Random(.167f,.36f)*strength,Random(.36f,.776f),.205f,Random(.45f,.68f));
                if(i%2==0)
                {
                    var speed=(d*Random(1.0f,2.25f)+Vector3.up*Random(.7f,1.671f))*strength;
                    sparks.Add(embers?"CoalTip":"Rust",p,speed,.024f*strength,.416f,7.991f,1.649f);
                }
            }
        }
        void StrikeFlare(Vector3 at,Vector3 outward,float radius,bool red)
        {
            // Fly away from the contact and break up into two sizes of ember.
            var sun=red?new Color(1.774f,.161f,.018f,.67f):new Color(.636f,.338f,.185f,.564f);
            for(int i=0;i<8;i++)
            {
                Vector3 p=at+Scatter(.113f*radius);
                dust.Add(p,outward*Random(.24f,1.34f)+Scatter(radius),sun,Random(.132f,.417f)*radius,
                    Random(.18f,.62f),.759f);
            }
            for(int i=0;i<20+app.Config.particles*6;i++)
            {
                bool near=i%3==0;
                var speed=outward*Random(.69f,4.36f)+Vector3.up*Random(.548f,2.982f)+Scatter(2.42f);
                sparks.Add(red?near?"EmbroideredX":"HotWelt":near?"Filament":"Rust",
                    at+Scatter(.125f),speed*radius,Random(.008f,.026f)*radius,Random(.184f,.462f),6.02f,near?1.671f:3.47f);
            }
        }
    }
}
