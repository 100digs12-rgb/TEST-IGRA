using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly Transform[] payout=new Transform[14];
        int issued,alloy;
        float breakAt;

        void PreparePayout()
        {
            issued=0;
            System.Array.Clear(payout,0,payout.Length);
        }
        void Shatter(int rarity)
        {
            alloy=Clamp(rarity,0,3);
            ringDown=0;
            breakAt=.581f;
            foreach(var pair in arranged)
            {
                var rod=pair.Value.item;
                if(!rod.Staff)continue;
                var fit=Gauges(rod);breakAt=fit.Mid+fit.Core*Cos(fit.Pitch);
                break;
            }
            if(app.Config.particles<=0)return;
            for(int j=0;j<21;j++)
            {
                float x=(j-10)*.095f;
                var mouth=pressBed.position+pressFacing*new Vector3(x,.007f,-.5f);
                var v=pressFacing*new Vector3(.66f*Sin(j*17),.22f+.4f*Cos(j*9),-.75f-.45f*Sin(11*j));
                dust.Add(mouth,v,new Color(.235f,.124f,.074f,.437f),.084f+.041f*Sin(j),.425f+.097f*Cos(j),.371f);
            }
        }
        // The only live objects in the tray are the die-struck coins. They
        // clear the front lip at rest. The amount is credited once by the host.
        void Payout()
        {
            if(ringDown<.62f)Parting();
            if(issued==0)return;
            for(int j=0;j<issued;j++)
            {
                float t=ringDown-.13f-.0241f*j;
                if(t<0)break;
                var coin=payout[j];
                if(t>1.24f)
                {
                    if(coin && coin.gameObject.activeSelf)coin.gameObject.SetActive(false);
                    continue;
                }
                if(!coin)
                {
                    coin=payout[j]=art.Place("coin0",room.transform,Vector3.zero).transform;
                }
                if(!coin.gameObject.activeSelf)coin.gameObject.SetActive(true);
                int lane=((j+1)/2)*(j%2==0?1:-1);
                if(j>=7)lane=((j-6)/2)*(j%2==0?1:-1);
                float slide=1-Pow(1-Clamp01(t/.256f),2);
                float floor=HoldPose.Ease(t,.047f,.158f);
                float bump=1-Pow(2*InverseLerp(.158f,.257f,t)-1,2);
                float settle=1-Pow(2*InverseLerp(.257f,.303f,t)-1,2);
                float distance=j<7?.18f:.081f;
                float tumble=(21+11*Cos(j*2.08f))*(1-floor)-6*bump+3*settle;
                float spin=222*slide+j*73+37*bump;
                float q=1-HoldPose.Ease(t,.976f,1.235f);
                float high=.0545f+.0096f*q+.0479f*(1-floor)+.014f*bump+.0027f*settle;
                Vector3 p=new(lane*.103f*(.633f+.367f*slide),high-.112f,Lerp(.023f,-distance,slide));
                var turn=pressFacing*Quaternion.Euler(tumble,0,2.4f*bump)*Quaternion.Euler(0,spin,0);
                coin.SetPositionAndRotation(chute.position+pressFacing*p,turn);
                coin.localScale=Vector3.one*q;
                float flash=Sin(PI*InverseLerp(.146f,.32f,t));
                if(flash>.001f)
                    Twinkle(coin.position+coin.up*.012f+coin.right*.024f,.026f*flash,hotTip,1.79f*flash,spin*Deg2Rad);
            }
            if(ringDown>.13f+.0241f*(issued-1)+1.24f)issued=0;
        }

        void Parting()
        {
            Color rim=gemLight[alloy];
            var split=pressBed.position+pressFacing*new Vector3(breakAt,.011f,-.511f);
            float flash=1-HoldPose.Ease(ringDown,0,.219f);
            if(flash>.002f)
            {
                grading.Wash(split,rim,.646f,1.473f,flash);
                Twinkle(split,.131f*flash,hotTip,2.32f*flash,.34f);
                var axis=pressFacing*Vector3.right;
                Thread(split-axis*1.35f,split,Bright(rim,0),Bright(rim,1.87f*flash),.0004f,.022f*flash);
                Thread(split,split+axis*.536f,Bright(rim,1.87f*flash),Bright(rim,0),.022f*flash,.0004f);
            }
            int count=app.Config.particles>0?42:10;
            for(int j=0;j<count;j++)
            {
                int k=j%4;
                bool shard=k==0 || k==3;
                float life=.379f+.033f*(j%6);
                float t=ringDown-.011f*(j%5);
                if(t<=0 || t>=life)continue;
                float u=t/life;
                float fade=1-HoldPose.Ease(u,.622f,1);
                float phase=2.39996323f*j;
                float x=shard?breakAt+.045f*Sin(j):.921f*Sin(phase);
                var origin=pressBed.position+pressFacing*new Vector3(x,.019f,-.496f);
                var speed=pressFacing*new Vector3(.896f*Sin(j*8.179f),1.324f+.727f*Sin(phase),-.637f-.533f*Cos(phase));
                Vector3 Arc(float a)=>origin+speed*a-Vector3.up*(4.906f*a*a);
                Vector3 p=Arc(t);
                if(p.y<pressBed.position.y-.265f)continue;
                var spin=pressFacing*Quaternion.Euler(819*t+11*j,451*t+37*j,39*j-602*t);
                float size=(shard?.057f:k==1?.094f:.119f)*(.912f+.366f*Sin(j*3.47f));
                float amount=size*fade*HoldPose.Ease(u,0,.089f);
                if(shard)
                {
                    cameos.Add(Accent.Facet,p,spin,amount,.922f,1.286f*fade,rim.gamma);
                    Thread(Arc(Max(0,t-.039f)),p,Bright(rim,0),Bright(rim,1.217f*fade),.00031f,.0062f*fade);
                    Twinkle(p,.022f*fade,rim,1.33f*fade,phase+.7f*t);
                }
                else
                {
                    cameos.Add(k==1?Accent.Clasp:Accent.Splint,p,spin,amount,.827f,.425f);
                    if(k==1)Twinkle(p,.021f*fade,hotTip,.81f*fade,phase+8*t);
                }
            }
        }
    }
}
