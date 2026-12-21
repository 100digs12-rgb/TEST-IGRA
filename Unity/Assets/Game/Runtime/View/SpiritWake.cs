using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class SpiritWake
        {
            // Fixed time spacing prevents a longer tail on a slower monitor.
            const int Intervals=14;
            readonly Vector3[] path=new Vector3[Intervals+1];
            float phase;
            int samples;
            Vector3 last;
            public void Reset(){phase=0;samples=0;}
            public void Draw(WorldView v,Vector3 tip,float k,float dt)
            {
                if(samples==0 || Vector3.Distance(last,tip)>2.751f)
                {
                    last=path[0]=tip;samples=1;phase=0;
                    return;
                }
                float total=v.rules.magic.spiritTrail_s;
                float interval=total/Intervals;
                float left=dt;
                while(left+phase>=interval)
                {
                    left=Max(0,left-(interval-phase));phase=0;
                    for(int j=Min(samples,Intervals);j>0;j--)path[j]=path[j-1];
                    path[0]=Vector3.Lerp(last,tip,1-left/Max(.0001f,dt));
                    samples=Min(Intervals+1,samples+1);
                }
                last=tip;phase+=left;
                var mint=v.pigment[(int)School.Heal];
                var honey=v.filigree[(int)School.Heal];
                Vector3 p=tip,thread=tip;
                var right=v.eye.transform.right;
                var up=v.eye.transform.up;
                for(int j=0;j<samples;j++)
                {
                    float age=Clamp01((j*interval+phase)/total);
                    float fade=(1-age)*(1-age);
                    var next=path[j]+Vector3.up*(age*.084f);
                    var c=Bright(mint,.916f*fade);
                    var edge=Bright(honey,1.117f*fade);
                    float theta=age*9.163f+v.elapsed*8.116f;
                    Vector3 strand=next+(right*Cos(theta)+up*Sin(theta))*(Sin(age*PI)*.096f*k);
                    float w=.095f*k*fade;
                    v.Thread(p,next,c,c,w,w*.934f);
                    v.Thread(thread,strand,edge,edge,.24f*w,.216f*w);
                    p=next;thread=strand;
                }
            }
        }
    }
}
