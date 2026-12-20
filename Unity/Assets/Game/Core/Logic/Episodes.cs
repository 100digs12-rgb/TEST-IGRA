using System;

namespace Abyss.Core
{
    public enum Episode { Rest=-1, Scratch, Broth, Shadow, Wisp, Bump, Greet, Screw }
    // The title has a private stream. Time spent in the menu never changes a run's loot or seed.
    public sealed class Episodes
    {
        static readonly float[] timing={3.86f,3.54f,2.7f,3.4f,2.25f,3.05f,3.65f};
        public static float Duration(Episode e)=>e==Episode.Rest?0:timing[(int)e];
        public Episode scene {get;private set;}=Episode.Rest;
        public float age {get;private set;}
        public float gap {get;private set;}
        Episode last=Episode.Rest;
        Dice clock;
        public Episodes(int seed)
        {
            clock=new Dice(seed);Wait();
        }
        void Wait(){gap=clock.Range(12,25);scene=Episode.Rest;age=0;}
        public void Advance(float dt)
        {
            if(dt<=0)return;
            if(scene==Episode.Rest)
            {
                gap-=dt;
                if(gap>0)return;
                int next=clock.Roll(last==Episode.Rest?7:6);
                if(last!=Episode.Rest && next>=(int)last)next++;
                scene=last=(Episode)next;
                age=-gap;
                gap=0;
            }
            else age+=dt;
            if(age>=Duration(scene))
            {
                float extra=age-Duration(scene);
                Wait();
                gap-=extra;
            }
        }
    }
}
