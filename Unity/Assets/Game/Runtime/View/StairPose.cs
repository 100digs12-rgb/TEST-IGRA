using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Geometry matches building.py. The controller and camera stay on the continuous slope.
    sealed class StairPose
    {
        readonly Transform hip,root;
        readonly Leg left,right;
        float moving,runMix;
        bool walking;
        public Transform Hip=>hip;
        public StairPose(GameObject model)
        {
            hip=model.Part("Hip");root=model.transform;
            left=new Leg(model,"L");right=new Leg(model,"R");
        }
        sealed class Leg
        {
            readonly Transform thigh,knee,boot;
            readonly Quaternion level;
            readonly float upper,lower;
            Vector3 goal,plant,previous;
            Quaternion facing;
            bool planted,wasInMotion;
            public Leg(GameObject model,string suffix)
            {
                thigh=model.Part("Thigh"+suffix);knee=model.Part("Shin"+suffix);boot=model.Part("Boot"+suffix);
                level=Quaternion.Inverse(model.transform.rotation)*boot.rotation;
                upper=Vector3.Distance(thigh.position,knee.position);
                lower=Vector3.Distance(knee.position,boot.position);
            }
            public float Aim(Vector3 target,Quaternion direction)
            {
                goal=target;facing=direction;
                var d=thigh.position-target;
                float reach=upper+lower-.004f;
                return d.y-Sqrt(Max(.01f,reach*reach-d.x*d.x-d.z*d.z));
            }
            public void Release(){planted=wasInMotion=false;}
            public float Floor(Transform root,PlayerState p,Gait gait,int side,float run,float blend,PoseMotion cfg)
            {
                float heading=gait.FootHeading(side,out float lift);
                var rotation=Quaternion.Euler(0,heading,0);
                var center=root.position+rotation*new Vector3(side*cfg.halfStance_m,cfg.ankle_m,-.037f-.048f*p.low);
                if(p.speed<=cfg.stop_m_s || gait.Stepping)
                {
                    if(!wasInMotion || gait.Stepping || gait.Reset)previous=center;
                    var stop=Vector3.Lerp(previous,center,SmoothStep(0,1,gait.Brake));
                    stop.y+=lift;
                    planted=false;
                    if(gait.Brake>=1)wasInMotion=false;
                    return Aim(stop,rotation);
                }
                wasInMotion=true;
                float phase=Repeat(p.stride+(side<0?0:.5f),1);
                float support=.5f-.112f*run;
                float swing=1-support;
                float u=Clamp01(phase/swing);
                float distance=Lerp(Lerp(cfg.stride_m[0],cfg.stride_m[1],run),cfg.stride_m[2],p.low);
                float height=Lerp(Lerp(cfg.swingHeight_m[0],cfg.swingHeight_m[1],run),cfg.swingHeight_m[2],p.low);
                float fraction=phase<swing?-Cos(PI*u):1-2*(phase-swing)/support;
                var travel=gait.Travel;
                float strafe=Vector3.Dot(travel,root.right);
                // Open a second lane on cross-steps, then catch the stance foot in world space.
                var offset=travel*(fraction*support*distance*.5f);
                offset+=root.forward*(side*strafe*.132f);
                offset.y=height*Sin(PI*u)*cfg.styles[p.record.skin].bounce;
                var target=center+offset*blend;
                target.y+=.014f*run;
                if(phase>=swing && blend>.84f)
                {
                    if(!planted || gait.Reset || (plant-target).sqrMagnitude>.046f)plant=target;
                    planted=true;
                    target=plant;
                }
                else planted=false;
                float toe=Sin(PI*u)*Lerp(19,-6,u)*blend;
                previous=target;
                return Aim(target,rotation*Quaternion.Euler(toe,strafe*14*blend,0));
            }
            public void Bend(Transform root,float weight)
            {
                var a=thigh.position;
                var to=goal-a;
                float distance=Clamp(to.magnitude,Abs(upper-lower)+.001f,upper+lower-.001f);
                Vector3 axis=to.normalized;
                Vector3 pole=Vector3.ProjectOnPlane(root.forward,axis).normalized;
                float along=(upper*upper-lower*lower+distance*distance)/(2*distance);
                Vector3 bend=axis*along+pole*Sqrt(Max(0,upper*upper-along*along));
                var before=boot.rotation;
                thigh.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(knee.position-a,bend),weight)*thigh.rotation;
                knee.rotation=Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(boot.position-knee.position,goal-knee.position),weight)*knee.rotation;
                boot.rotation=Quaternion.Slerp(before,facing*level,weight);
            }
        }

        public void Place(PlayerState p,Gait gait,Stair stair,Abyss.Core.Space factory,PoseMotion cfg,float dt)
        {
            if(gait.Reset || !p.grounded)
            {
                left.Release();right.Release();
                moving=0;runMix=0;
            }
            if(!p.grounded || !p.Alive || p.Seated || p.pose==Core.Pose.Pull || p.pose==Core.Pose.Dead)return;
            walking=p.speed>cfg.stop_m_s;
            float aim=walking?1:0;
            runMix=MoveTowards(runMix,p.running?1:0,dt/cfg.transition_s.move);
            moving=MoveTowards(moving,aim,dt/(aim>0?cfg.transition_s.move:cfg.transition_s.brake));
            if(factory==null)
            {
                var at=root.position;
                bool second=at.z>stair.top[1]+stair.width*.5f;
                int side=second?1:0;
                Vector3 axis=second?Vector3.forward:Vector3.right;
                float offset=second?at.z-stair.top[1]-stair.width*.5f:at.x-stair.top[0];
                float across=second?at.x-stair.top[0]-stair.run[0]-stair.width*.5f:at.z-stair.top[1];
                float top=second?-stair.steps[0]*stair.rise:0;
                if(Treads(axis,offset,across,stair.width,stair.run[side],stair.steps[side],top,-stair.rise,.5f,cfg))return;
            }
            else
            {
                var ramps=factory.Ramps;
                for(int i=0;i<ramps.Count;i++)
                {
                    var r=ramps[i];
                    float height=r.end.y-r.start.y;
                    if(Abs(height)<.01f)continue;
                    var d=p.p-r.start;
                    float count=Round(Abs(height)/GalleryLayout.Rise);
                    if(count>=1 && Treads(r.dir.U(),V.Dot(d,r.dir),d.x*r.dir.z-d.z*r.dir.x,
                        r.width,r.length,count,r.start.y,height/count,1,cfg))return;
                }
            }
            float blend=SmoothStep(0,1,moving);
            float down=Max(left.Floor(root,p,gait,-1,runMix,blend,cfg),right.Floor(root,p,gait,1,runMix,blend,cfg));
            Solve(down,1,.235f);
        }

        bool Treads(Vector3 axis,float offset,float across,float width,float span,float count,float top,
            float rise,float surface,PoseMotion cfg)
        {
            if(Abs(across)>width*.5f || offset<-.24f || offset>span+.24f)return false;
            float depth=span/count;
            float q=offset/depth;
            var at=root.position;
            if(Abs(at.y-(top+Clamp(q,0,count)*rise))>.102f)return false;
            left.Release();right.Release();
            float weight=SmoothStep(0,1,(Min(offset,span-offset)+.24f)/.38f);
            float alignment=Abs(Vector3.Dot(root.forward,axis));
            // Contact switches on the first step, even when the actor was just revealed
            // by the camera. A half-weight blend may put the ankle on the preceding tread.
            float stride=(walking?1:moving)*SmoothStep(0,1,(alignment-.54f)/.4f);
            float Height(float i)=>top+Clamp(i+surface,0,count)*rise;
            Vector3 Anchor(int parity)
            {
                // Invert the timeline for ascent. The swinging foot clears the higher edge first.
                float start=2*Floor((q-parity)/2)+parity;
                float t=Clamp01(q-start-1);
                float from=Height(start),to=Height(start+2);
                float progress=SmoothStep(0,1,t);
                float lift=Sin(PI*t);
                float arc=rise>0?t/.774f:(t-.226f)/.774f;
                float level=Lerp(from,to,SmoothStep(0,1,arc))+.132f*lift;
                var basePoint=at+root.right*(parity==0?-cfg.halfStance_m:cfg.halfStance_m)-root.forward*.042f;
                float along=offset+Vector3.Dot(basePoint-at,axis);
                float rest=Floor(along/depth);
                float target=Lerp(rest+.5f,start+.5f+2*progress,stride);
                basePoint+=axis*(target*depth-along-.043f*Vector3.Dot(root.forward,axis));
                basePoint.y=Lerp(Height(rest),level,stride)+cfg.ankle_m;
                return basePoint;
            }
            float down=Max(left.Aim(Anchor(0),root.rotation),right.Aim(Anchor(1),root.rotation));
            Solve(down,weight,.35f);
            return true;
        }

        void Solve(float down,float weight,float limit)
        {
            hip.position-=Vector3.up*(Clamp(down,0,limit)*weight);
            left.Bend(root,weight);right.Bend(root,weight);
        }
    }
}
