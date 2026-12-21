using Abyss.Core;
using System;
using UnityEngine;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    // All coordinates here are expressed relative to the viewer's eyes. The body and the close-up
    // use exactly the same timing. Their different reaches are kept out of simulation.
    struct Palm
    {
        public Vector3 pos,touch;
        public Quaternion rot;
        public float flex,thumb,contact,spread;
        public bool visible,point,shaft;
        public Palm(Vector3 position,Quaternion orientation,float flex,float thumb=0)
        {
            pos=position;rot=orientation;this.flex=flex;this.thumb=thumb;visible=true;point=false;shaft=false;touch=default;contact=spread=0;
        }
        public Palm Local(Vector3 origin,Quaternion orientation,float scale) =>
            new Palm(origin+orientation*(pos*scale),orientation*rot,flex,thumb){visible=visible,spread=spread};
        public static Palm Blend(Palm a,Palm b,float t) => new Palm(
            Vector3.Lerp(a.pos,b.pos,t),Quaternion.Slerp(a.rot,b.rot,t),Lerp(a.flex,b.flex,t),Lerp(a.thumb,b.thumb,t))
            {spread=Lerp(a.spread,b.spread,t)};
    }

    sealed class HoldPose
    {
        public Vector3 pos,cork,aim,up;
        public Quaternion rot;
        public Palm left,right;
        public bool show,stream;
        public float scale,fill,beam;
        public Item item;
        public float time;
        public bool first;
        public Vector3 Point(Vector3 offset)=>pos+rot*(offset*scale);
        public Vector3 Neck=>Point(Vector3.up*.394f);
        public static float Ease(float t,float a,float b)=>V.Smooth((t-a)/(b-a));
        public static float Arch(float t,float a,float b,float c,float d)=>Ease(t,a,b)*(1-Ease(t,c,d));
        public static float Tilt(PlayerState p)
        {
            float t=p.poseTime;
            return p.pose switch {
                Pose.Drink=>7*Arch(t,.28f,.8f,.88f,1.22f),
                Pose.Toss when p.poseArg==1=>7*Arch(t+1,.28f,.8f,.88f,1.22f),
                Pose.Pour=> (p.poseArg==p.Id?68:7)*Arch(t,.21f,.54f,1.04f,1.37f),_=>0};
        }
        public static Palm Rest(int s,float wave,float height)
        {
            return new Palm(new Vector3(s*.347f,-.292f+wave+height,.478f),
                Quaternion.Euler(-17,-s*14,8*s),.27f,.15f);
        }
        public void Build(PlayerState p,Rules rules,bool near,float breath,float gait,float aspect,
            Vector3 otherHead,Delivery gesture)
        {
            first=near;beam=0;
            item=p.visual??p.Held;
            time=p.poseTime;
            show=item!=null && p.pose!=Pose.Tether && !p.Seated && p.pose!=Pose.Stand && !p.Emoting && p.pose!=Pose.Dress &&
                p.pose!=Pose.Press && p.pose!=Pose.Hammer && p.pose!=Pose.Pull && p.pose!=Pose.Pierce && p.liftHold<=0 &&
                !(p.pose==Pose.Toss && p.poseArg==0);
            scale=1;stream=false;fill=1;pos=aim=Vector3.zero;rot=Quaternion.identity;
            cork=Vector3.up*.389f;up=Vector3.up;
            float draw=Ease(p.itemTime,rules.test.switchSeconds,0);
            float step=Sin(p.stride*PI*2);
            float side=Cos(p.stride*PI*2);
            float aspectFix=Clamp(aspect/1.76f,.72f,1.06f);
            float lowered=p.running?.026f:0;
            left=right=default;
            if(show)
            {
                switch(item.kind)
                {
                    case Kind.Staff:Staff(p,aspectFix,gesture);break;
                    case Kind.Potion:Bottle(p,otherHead);break;
                    case Kind.Soup:Meal(p,rules);break;
                    default:Cradle(p);break;
                }
            }
            if(p.pose==Pose.Toss && p.poseArg==0 && near)
            {
                float thrust=Sin(p.Phase*PI);
                for(int s=-1;s<=1;s+=2)
                {
                    var a=new Palm(new Vector3(.24f*s,-.297f+.172f*thrust,.47f+.25f*thrust),
                        Quaternion.Euler(-14,-16*s,-12*s),.12f);
                    if(s<0)left=a;else right=a;
                }
            }
            if(!near)return;
            float lift=.6f-.6f*draw;
            if(p.pose==Pose.Catch)lift=.38f*(1-Ease(p.Phase,0,1));
            if(p.pose==Pose.Pour || p.pose==Pose.Drink || p.pose==Pose.Toss || !show)lift=0;
            Vector3 drift=new Vector3(.014f*gait*step,breath+.015f*gait*side-lift-lowered,0);
            if(p.pose==Pose.Pour || p.pose==Pose.Drink)drift*=.14f;
            pos+=drift;left.pos+=drift;right.pos+=drift;aim+=drift;
        }

        void Staff(PlayerState p,float aspect,Delivery gesture)
        {
            scale=first?.73f:1;
            var angle=gesture.angle;
            var displacement=gesture.grip;
            Vector3 grip;
            if(first)
            {
                grip=new Vector3(.457f*aspect,-.268f,.689f);
                grip+=Vector3.Scale(displacement,new Vector3(.65f,.50f,.65f));
                // Keep the butt behind the hand and the enamel bowl below
                // the top edge of the first-person lens during the backswing.
                float carry=angle.x-17;
                angle.x=13+carry*(carry<0?.29f:.85f);
                angle.y=-8+(angle.y+7)*.57f;
                angle.z=9+(angle.z+8)*.46f-9*gesture.Aim;
                float inward=Max(0,-angle.z-1)+Max(0,angle.y-1)*.52f;
                angle.z+=inward*.69f;
                angle.y-=inward*.32f;
                grip.x-=inward*.0025f;
                rot=Quaternion.Euler(angle);
            }
            else
            {
                grip=new Vector3(.356f,-.35f,.326f)+displacement;
                {
                    float moving=13*p.motion+(p.running?17:0)+20*p.low;
                    angle.x+=(5+moving)*(1-SmoothStep(0,1,gesture.guide.x*2.35f+gesture.Aim));
                }
                var aim=Quaternion.Euler(-Clamp(p.pitch,-74,74)*gesture.Aim,0,0);
                rot=aim*Quaternion.Euler(angle);
                grip=aim*(grip+Vector3.up*.218f)-Vector3.up*.218f;
                grip.x+=.151f*StaffPath.Lead(rot*Vector3.up,gesture.Aim);
                float lift=gesture.guide.x;
                if(lift>.001f)
                {
                    float open=gesture.guide.y;
                    Vector3 palm=new(-.322f+lift*.047f,-.561f+lift*.382f,.167f+lift*.193f);
                    left=new Palm(palm,Quaternion.Euler(-2-lift*43,9+lift*24,16+lift*43),
                        .28f-.18f*open,.27f-.19f*open){spread=open*1.35f};
                }
            }
            StaffPath.Set(this,grip,rot,first?11+49*gesture.Aim:0);
        }

        void Meal(PlayerState p,Rules rules)
        {
            float r=rules.layout.radii[item.variant];
            float height=.924f*r;
            float t=p.pose==Pose.Drink?time:p.pose==Pose.Toss && p.poseArg==1?1+time:0;
            float pull=Ease(t,.05f,.39f);
            float tip=Ease(t,.346f,.995f);
            float toss=Ease(t,1,1.235f);
            scale=first?Lerp(.99f,.8f,(r-.135f)/.065f):1;
            Vector3 idle=new Vector3(0,first?-.316f:-.362f,first?.582f:.374f);
            Vector3 lip=new Vector3(0,first?-.172f:-.071f,first?.234f:.276f);
            rot=Quaternion.Euler(-Lerp(first?5:0,first?46:61,tip),Lerp(first?5:0,0,pull),0);
            var held=lip-rot*new Vector3(0,height,-r)*scale;
            pos=Vector3.Lerp(idle,held,pull)+Vector3.right*.044f*Sin(pull*PI);
            if(toss>0)
            {
                pos+=new Vector3(.472f*toss,.263f*Sin(toss*PI)+.082f*toss,-.72f*toss*toss);
                rot*=Quaternion.Euler(132*toss,-33*toss,-40*toss);
                if(toss>.93f) show=false;
            }
            fill=1-Ease(t,.327f,.99f);
            var handrot=Quaternion.Euler(-5,-4,-7);
            right=new Palm(new Vector3(r+.048f,height*.38f,-.031f),handrot,.46f,-1).Local(pos,rot,scale);
            left=new Palm(new Vector3(-r-.048f,height*.38f,-.031f),Quaternion.Euler(-5,4,7),.46f,-1).Local(pos,rot,scale);
            float release=Ease(t,0,.19f);
            if(first)
            {
                left=Palm.Blend(left,Rest(-1,0,-.238f),release);
                right=Palm.Blend(right,Rest(1,0,-.185f),toss);
            }
            else
            {
                if(release>=.94f)left=default;
                if(toss>.65f)right=default;
            }
        }

        void Bottle(PlayerState p,Vector3 otherHead)
        {
            float t=p.pose==Pose.Pour?time:0;
            bool self=p.poseArg==p.Id;
            scale=first?.882f:1;
            float raise=Arch(t,.184f,.573f,1.036f,1.294f);
            float tilt=Arch(t,.345f,.64f,1.027f,1.249f);
            float view=first?Tilt(p):0;
            Quaternion frame=Quaternion.Euler(view,0,0);
            up=frame*Vector3.up;
            Vector3 rest=first?new Vector3(0,-.293f,.625f):new Vector3(0,-.424f,.387f);
            var mouth=rest+Vector3.up*.394f*scale;
            aim=self ? (first?new Vector3(.012f,.211f,.229f):new Vector3(-.106f,.213f,.035f)) : otherHead;
            var nozzle=aim+(self ? (first?new Vector3(.089f,.476f,-.062f):new Vector3(.127f,.165f,.046f)):
                new Vector3(.044f,.19f,-.047f));
            if(!first && !self) nozzle=new Vector3(.05f,.385f,.526f);
            if(first && !self)
                nozzle=Vector3.ClampMagnitude(aim,.704f)+new Vector3(.073f,.18f,-.014f);
            if(first && self)
            {
                nozzle=frame*nozzle;
                aim=frame*new Vector3(.012f,.106f,.247f);
            }
            var target=Vector3.Lerp(mouth,nozzle,raise);
            target.x+=.082f*Sin(raise*PI);
            rot=Quaternion.Euler(self?-8*tilt:18*tilt,-12*tilt,(first?129:94)*tilt+16*raise);
            if(first && self)rot=frame*rot;
            pos=target-rot*(Vector3.up*.394f*scale);
            if(first && !self)up=Vector3.up;
            stream=t>=.58f && t<1.035f;
            fill=1-Ease(t,.569f,1.039f);
            float fling=Ease(t,1.18f,1.45f);
            if(fling>0)
            {
                pos+=new Vector3(.78f*fling,fling*.13f-.67f*fling*fling,.67f*fling);
                rot*=Quaternion.Euler(-fling*173,11*fling,-fling*145);
            }
            // Slide to the outside of the glass as the bottle turns. Leave the neck visible.
            Vector3 bulb=Point(new Vector3(0,.13f,0));
            var palm=new Palm(bulb+new Vector3(.139f,-.021f*raise,-.056f)*scale,
                Quaternion.Euler(-10-18*raise,-13-22*raise,4-66*raise),.54f,.42f);
            if(first)
            {
                var hold=new Palm(bulb+new Vector3(.098f,-.026f,-.081f)*scale,
                    Quaternion.Euler(-7,-48,-32),.47f,.59f);
                palm=Palm.Blend(palm,hold,raise);
            }
            if(!first)
            {
                var grip=new Palm(Neck+new Vector3(.126f,.004f,-.051f),Quaternion.Euler(-79,13,-56),.82f,.81f);
                palm=Palm.Blend(palm,grip,raise);
            }
            right=palm;
            if(first)right=Palm.Blend(palm,Rest(1,0,-.19f),fling);
            else if(fling>.45f)right=default;
            var guide=new Palm(new Vector3(-.142f,.141f,-.049f),Quaternion.Euler(-8,12,6),.48f,.57f).Local(pos,rot,scale);
            var plug=new Palm(new Vector3(-.062f,.391f,-.019f),Quaternion.Euler(4,24,18),.86f,.79f).Local(pos,rot,scale);
            float grab=Ease(t,0,.103f), open=Ease(t,.099f,.213f),release=Ease(t,.21f,.39f);
            cork.y+=open*.118f;
            plug.pos.y+=open*.105f;
            left=Palm.Blend(guide,plug,grab);
            if(first)left=Palm.Blend(left,Rest(-1,0,-.27f),release);
            else if(release>.85f)left=default;
            if(t>.215f)cork.y=-1;
            if(t>=1.265f)show=false;
        }

        void Cradle(PlayerState p)
        {
            bool soul=item.kind==Kind.Soul,toy=item.kind==Kind.Toy;
            scale=first?(toy?.68f:.84f):toy?.82f:1;
            pos=new Vector3(0,first?(soul?-.19f:-.338f):soul?-.232f:-.402f,first?.652f:.41f);
            float h=soul?-.019f:toy?.206f:.118f;
            float x=soul?.166f:toy?.248f:.182f;
            left=new Palm(new Vector3(-x,h,-.052f),Quaternion.Euler(-6,13,22),.55f,.49f).Local(pos,rot,scale);
            right=new Palm(new Vector3(x,h,-.052f),Quaternion.Euler(-6,-13,-22),.55f,.49f).Local(pos,rot,scale);
        }
    }
}
