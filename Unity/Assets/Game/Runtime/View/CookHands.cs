using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Cook's animated fingers remain the source pose. Align the spread of the
    // knuckles along the handle (or up the side of the bowl), then close each link.
    sealed class CookHand
    {
        readonly int side;
        readonly ContactLimb arm;
        readonly Transform[,] fingers=new Transform[5,3];
        readonly Quaternion gripBasis;
        readonly float palmLength;
        public float Error {get;private set;}
        public CookHand(GameObject obj,int s)
        {
            side=s;
            string suffix=s>0?".L":".R";
            arm=new ContactLimb(obj.Part("Arm"+suffix),obj.Part("Forearm"+suffix),obj.Part("Hand"+suffix));
            int i=0;
            foreach(string finger in new[]{"Index","Middle","Ring","Little","Thumb"})
            {
                for(int j=0;j<(i==4?2:3);j++)fingers[i,j]=obj.Part(finger+suffix+j);
                i++;
            }
            var line=(fingers[0,0].position+fingers[3,0].position)*.5f-arm.end.position;
            palmLength=line.magnitude;
            gripBasis=Quaternion.Inverse(Quaternion.LookRotation(line,
                fingers[0,0].position-fingers[3,0].position))*arm.end.rotation;
        }
        public void Place(Vector3 contact,Vector3 fingerAxis,Vector3 along,Vector3 forward,float weight,bool ladle)
        {
            Error=0;
            if(weight<.001f)return;
            // Keep the thumb on the upper end of the handle and the heel of the hand
            // outside the dish. Its curvature depends on the object being held.
            var aim=Vector3.ProjectOnPlane(forward+along*(side*(ladle?.19f:-.27f)),fingerAxis);
            if(aim.sqrMagnitude<.01f)aim=Vector3.ProjectOnPlane(Vector3.up,fingerAxis);
            aim.Normalize();
            var facing=Quaternion.LookRotation(aim,fingerAxis);
            var toward=side*(facing*Vector3.right);
            var knuckleOffset=aim*palmLength+toward*(ladle?.043f:.021f);
            var wrist=contact-knuckleOffset;
            arm.Place(wrist,facing*gripBasis,side*along*.78f-Vector3.up-forward*.32f,weight,.059f);
            Error=Vector3.Distance((fingers[0,0].position+fingers[3,0].position)*.5f+
                toward*(ladle?.043f:.021f),contact);
            for(int i=0;i<5;i++)
            for(int j=0;j<(i==4?2:3);j++)
            {
                var joint=fingers[i,j];
                if(i==4)
                {
                    float turn=(j==0?18:32)*weight;
                    joint.rotation=Quaternion.AngleAxis(-side*turn,fingerAxis)*joint.rotation;
                }
                else
                {
                    float degrees=ladle?(j==0?33:j==1?47:54):(j==0?-9:j==1?4:6);
                    joint.rotation=Quaternion.AngleAxis(side*degrees*weight,fingerAxis)*joint.rotation;
                }
            }
        }
    }

    sealed class CookFeet
    {
        sealed class Foot
        {
            public ContactLimb leg;
            public Quaternion rest;
            public float anchor,from,goal,progress=1;
        }
        readonly Foot[] feet=new Foot[2];
        int moving;
        float last;
        public float Stride {get;private set;}
        public float Speed {get;private set;}
        public int Steps {get;private set;}
        public CookFeet(GameObject actor)
        {
            for(int i=0;i<2;i++)
            {
                string side=i==0?".L":".R";
                var f=feet[i]=new Foot{leg=new ContactLimb(actor.Part("Thigh"+side),actor.Part("Shin"+side),actor.Part("Boot"+side))};
                f.rest=f.leg.end.rotation;
            }
        }
        public void Prepare(float x,float step,float dt)
        {
            float dx=x-last;
            last=x;
            float speed=dt>0?Clamp(dx/dt,-3.3f,3.3f):0;
            Speed=Lerp(Speed,speed,1-Exp(-23*dt));
            Stride+=Abs(dx)*PI/step;
        }
        public void Stand(Vector3 origin,Vector3 along,Vector3 forward,float x,float dt)
        {
            var next=feet[moving];
            float pace=Abs(Speed);
            if(next.progress>=1)
            {
                float a=Abs(x-feet[0].anchor),b=Abs(x-feet[1].anchor);
                if(Max(a,b)>(pace>.15f?.069f:.024f))
                {
                    if(Abs(a-b)<.001f)moving=Speed>0?0:1;
                    else moving=a>b?0:1;
                    next=feet[moving];
                    next.from=next.anchor;
                    next.goal=x+Clamp(Speed*.175f,-.313f,.313f);
                    next.progress=0;
                }
            }
            if(next.progress<1)
            {
                next.progress=Min(1,next.progress+dt/Clamp(.242f/(1+.53f*pace),.09f,.225f));
                if(next.progress<.72f)
                    next.goal=Lerp(next.goal,x+Clamp(Speed*.114f,-.272f,.272f),1-Exp(-13*dt));
                next.anchor=Lerp(next.from,next.goal,next.progress*next.progress*(3-2*next.progress));
                if(next.progress>=1)Steps++;
            }
            for(int i=0;i<2;i++)
            {
                int side=i==0?1:-1;
                var f=feet[i];
                float lift=Sin(f.progress*PI);
                Vector3 p=origin+along*(f.anchor+side*.175f)+Vector3.up*(.149f+.076f*lift);
                f.leg.Place(p,Quaternion.AngleAxis(side*Speed*lift*4,Vector3.up)*f.rest,forward+side*.23f*along);
            }
        }
    }
}
