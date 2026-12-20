using Abyss.Core;
using System;
using UnityEngine;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        public PlayerState PointOfView {get;private set;}
        public bool FirstPerson {get;private set;}
        public float CameraMode {get;private set;}
        int watching;
        float seatHeight;
        public void Spectate(int direction=1)
        {
            var alive=world.players.FindAll(p=>p.Alive&&p.connected);
            if(alive.Count==0){watching=0;return;}
            int current=alive.FindIndex(p=>p.Id==watching);
            int next=current<0?(direction>0?0:alive.Count-1):(current+direction+alive.Count)%alive.Count;
            watching=alive[next].Id;
        }
        void CameraFrame(float dt)
        {
            if(me.Alive)watching=0;
            else if(world.Player(watching)?.Alive!=true || world.Player(watching)?.connected!=true)Spectate();
            var p=PointOfView=me.Alive?me:world.Player(watching)??me;
            bool local=p==me && me.Alive;
            var mode=app.Input.view;
            CameraMode=local?mode.value:-1f;
            float factor=local?mode.distance:1f,orbit=local?mode.orbit:0;
            if(world.lift.stage==Passage.Travel && p.Alive) CameraMode=factor=orbit=0;
            float sit=p.Seated?1:0;
            if(p.pose==Pose.Sit) sit=V.Smooth(p.Phase);
            if(p.pose==Pose.Stand) sit=1-V.Smooth(p.Phase);
            seatHeight=sit*.39f;
            V head=p.p+V.Up*(rules.player.body_m[3]-.394f*p.low-seatHeight);
            if(p.pose==Pose.Dress && factor>.04f)
                head=p.from+V.Up*rules.player.body_m[3];
            float yaw=app.IsClient && p==me && app.CanPlay ? app.Input.yaw:p.yaw;
            float pitch=app.IsClient && p==me && app.CanPlay ? app.Input.pitch:p.pitch;
            var look=Quaternion.Euler(-pitch,yaw,0);
            var rot=Quaternion.Euler(Mathf.Lerp(-pitch,pitch*.45f+6,orbit),yaw+180*orbit,0);
            float rear=1-orbit;
            float shoulder=(local?-.94f:-.59f)*(1-sit);
            // Raise the spring arm over the backrest without changing the first-person eye position.
            V anchor=head+V.Up*(((.78f-.24f*orbit)*sit-.23f*orbit)*factor);
            var offset=(rot*new Vector3(shoulder*rear,.14f+.286f*rear,-rules.test.baseCameraDistance)*factor).Sim();
            float max=offset.Length;
            float allowed=max>0?Clearance(p,anchor,offset.Unit,max):0;
            var candidate=anchor+offset.Unit*Mathf.Max(0,allowed-.035f);
            var axis=head.WithY(Mathf.Clamp(candidate.y,p.p.y+.25f,head.y-.099f));
            FirstPerson=factor==0 || allowed<.88f || (candidate-axis).Sqr<.49f*.49f ||
                local && orbit<.09f && allowed<max-.01f && allowed<1.38f-.33f*sit;
            var pos=candidate.U();
            if(FirstPerson)
            {
                if(allowed<max-.01f || factor==0){pos=head.U();rot=look;}
            }
            else if(p.Seated)
            {
                float down=Mathf.Atan2(.87f+.426f*allowed/max,Mathf.Max(1.02f,allowed))*Mathf.Rad2Deg;
                rot*=Quaternion.Euler(down*sit*rear*factor*Mathf.Clamp01(1-Mathf.Abs(pitch)/81),0,0);
            }
            else if(local && rear>0 && p.pose!=Pose.Dress)
            {
                // A shoulder offset must not turn a correctly aimed straight shot into a miss.
                // Converge both sight lines at the first contact including nearby switches.
                float depth=app.Sim.Aim(p)?.distance ?? app.Sim.Trace(p,45,false).range;
                var target=head.U()+look*Vector3.forward*Mathf.Max(.27f,depth);
                var sight=Quaternion.LookRotation(target-pos);
                rot=Quaternion.Slerp(rot,sight,1-HoldPose.Ease(orbit,0,.28f));
            }
            float gait=Mathf.Sin(p.stride*Mathf.PI*2);
            pos.y+=(FirstPerson?.016f:.005f)*gait*p.motion*app.Config.shake;
            float fov=app.Config.fov;
            CameraEffects(p,dt,ref pos,ref rot,ref fov);
            eye.fieldOfView=fov;
            eye.transform.SetPositionAndRotation(pos,rot);
        }

        float Clearance(PlayerState owner,V anchor,V direction,float distance)
        {
            float radius=rules.test.cameraRadius;
            var d=app.Sim.map.CameraDistance(anchor,direction,distance,radius);
            if(world.lift.stage>=Passage.Closing && world.lift.Locked)
            {
                var gate=new Solid("Gate",layout.At("Lift",0,-.2f,1.38f),new V(3.46f,2.76f,.114f));
                d=Mathf.Min(d,gate.Ray(anchor,direction,d,radius));
            }
            foreach(var q in world.players)
            {
                if(q==owner || !q.connected || !q.Alive || (q.p-anchor).Sqr>28)continue;
                float height=app.Sim.Height(q)-(q.Seated?.39f:0);
                var actor=new Solid("Ally",q.p+V.Up*(height*.5f),new V(.69f,height,.69f),q.yaw);
                d=Mathf.Min(d,actor.Ray(anchor,direction,d,.088f));
            }
            return d;
        }

        void PersonFrame(float dt)
        {
            obsolete.Clear();
            foreach(var pair in bodies)if(world.Player(pair.Key)==null)obsolete.Add(pair.Key);
            foreach(var id in obsolete) {
                if(bodies[id])Object.Destroy(bodies[id]);
                bodies.Remove(id);rigs.Remove(id);
            }
            foreach(var p in world.players)
            {
                if(!bodies.TryGetValue(p.Id,out var model))
                {
                    if(!p.connected)continue;
                    model=art.Place("Seeker",environment.transform,p.p.U(),p.yaw);
                    bodies[p.Id]=model;
                }
                bool show=p.connected && (p.Alive || p.pose==Pose.Dead && p.Phase<1) && (p!=PointOfView||!FirstPerson);
                if(model.activeSelf!=show)model.SetActive(show);
                if(!show)continue;
                Detail(3,true);
                model.transform.SetPositionAndRotation(p.p.U(),Quaternion.Euler(0,p.Seated?p.seatYaw:p.yaw,0));
                string motion=p.pose==Pose.Sit?"Seeker_Sit":p.pose==Pose.Stand?"Seeker_Stand":
                    p.Seated?"Seeker_Seated":!p.grounded?"Seeker_Jump":p.low>.55f?"Seeker_Crouch":
                    p.motion<.1f?"Seeker_Idle":p.running?"Seeker_Run":"Seeker_Walk";
                var clip=art.Clip(motion);
                if(clip)
                {
                    float t=p.pose==Pose.Sit||p.pose==Pose.Stand?p.Phase*clip.length:
                        !p.grounded?Mathf.Clamp01(.5f-p.velocityY*.067f)*clip.length:
                        p.Seated||p.motion<.1f?Mathf.Repeat(elapsed,clip.length):Mathf.Repeat(p.stride,1)*clip.length;
                    clip.SampleAnimation(model,t);
                }
                Detail(3,false);
                Detail(4,true);
                PoseBody(p,model,dt);
                Detail(4,false);
            }
            HandsFrame(dt);
        }
        partial void PoseBody(PlayerState p,GameObject actor,float dt);
        partial void HandsFrame(float dt);
        partial void CameraEffects(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov);
    }
}
