using Abyss.Core;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class WorldView
    {
        public PlayerState PointOfView {get;private set;}
        public bool FirstPerson {get;private set;}
#if ABYSS_QA
        internal GameObject TestActor(int id)=>bodies[id];
#endif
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
        Vector3 inspectionOrigin,inspectionPosition;
        float inspectionYaw,inspectionPitch;
        internal void BeginInspection()
        {
            inspectionOrigin=inspectionPosition=eye.transform.position;
            inspectionYaw=eye.transform.eulerAngles.y;
            inspectionPitch=Mathf.DeltaAngle(0,eye.transform.eulerAngles.x);
            // Start clear of the player's head even if F1 was opened in first person.
            if(FirstPerson)inspectionPosition-=eye.transform.forward*1.65f;
        }
        internal void Fly(Vector3 motion,Vector2 look,float dt)
        {
            inspectionYaw+=look.x*app.Config.sensitivity;
            inspectionPitch=Mathf.Clamp(inspectionPitch+look.y*app.Config.sensitivity*(app.Config.invert?1:-1),-89,89);
            var rot=Quaternion.Euler(inspectionPitch,inspectionYaw,0);
            var delta=rot*new Vector3(motion.x,0,motion.z)+Vector3.up*motion.y;
            inspectionPosition+=delta*dt;
            inspectionPosition=inspectionOrigin+Vector3.ClampMagnitude(inspectionPosition-inspectionOrigin,65);
            eye.transform.SetPositionAndRotation(inspectionPosition,rot);
        }
        void InspectionFrame()
        {
            FirstPerson=false;CameraMode=1;
            eye.fieldOfView=app.Config.fov;
            var k=Keyboard.current;
            if(k==null || !app.Focused || app.IsQA){Fly(default,default,0);return;}
            int Axis(Key plus,Key minus)=>(k[plus].isPressed?1:0)-(k[minus].isPressed?1:0);
            var input=new Vector3(Axis(Key.D,Key.A),Axis(Key.E,Key.Q),Axis(Key.W,Key.S));
            Fly(input.normalized*(k.leftShiftKey.isPressed?9f:2.6f),Mouse.current?.delta.ReadValue()??Vector2.zero,
                Mathf.Min(.1f,Time.unscaledDeltaTime));
        }
        void CameraFrame(float dt)
        {
            if(me.Alive)watching=0;
            else if(world.Player(watching)?.Alive!=true || world.Player(watching)?.connected!=true)Spectate();
            var p=PointOfView=me.Alive?me:world.Player(watching)??me;
            if(app.Inspecting){InspectionFrame();return;}
            bool local=p==me && me.Alive;
            var mode=app.Input.view;
            CameraMode=local?mode.value:-1f;
            float factor=local?mode.distance:1f,orbit=local?mode.orbit:0;
            if(local && app.VoicePreview){factor=1;orbit=1;}
            float sit=p.Seated?1:0;
            if(p.pose==Pose.Sit) sit=V.Smooth(p.Phase);
            if(p.pose==Pose.Stand) sit=1-V.Smooth(p.Phase);
            seatHeight=sit*.39f;
            V head=p.p+V.Up*(rules.player.body_m[3]-.394f*p.low-seatHeight);
            if(p.pose==Pose.Dress && factor>.04f)
                head=p.from+V.Up*rules.player.body_m[3];
            float yaw=app.IsClient && p==me && app.CanPlay ? app.Input.yaw:p.yaw;
            float pitch=app.IsClient && p==me && app.CanPlay ? app.Input.pitch:p.pitch;
            if(local && app.VoicePreview)pitch=-5;
            var look=Quaternion.Euler(-pitch,yaw,0);
            var rot=Quaternion.Euler(Mathf.Lerp(-pitch,pitch*.45f+6,orbit),yaw+180*orbit,0);
            float rear=1-orbit;
            float shoulder=(local?-.94f:-.59f)*(1-sit);
            // Raise the spring arm over the backrest without changing the first-person eye position.
            V anchor=head+V.Up*(((.78f-.24f*orbit)*sit-.23f*orbit)*factor);
            var offset=(rot*new Vector3(shoulder*rear,.14f+.286f*rear,local && app.VoicePreview?-1.35f:-rules.test.baseCameraDistance)*factor).Sim();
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
                float depth=p.pose==Pose.Tether?V.Distance(head,p.aimTarget):
                    app.Sim.BeamAim(p)?.distance ?? app.Sim.Aim(p)?.distance ?? app.Sim.Trace(p,45,false).range;
                var target=head.U()+look*Vector3.forward*Mathf.Max(.27f,depth);
                var sight=Quaternion.LookRotation(target-pos);
                rot=Quaternion.Slerp(rot,sight,1-HoldPose.Ease(orbit,0,.28f));
            }
            float gait=Mathf.Sin(p.stride*Mathf.PI*2);
            pos.y+=(FirstPerson?.016f:.005f)*gait*p.motion*app.Config.shake;
            float fov=local && app.VoicePreview && !FirstPerson?43:app.Config.fov;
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
            MirrorFrame();
            obsolete.Clear();
            foreach(var pair in bodies)if(world.Player(pair.Key)==null)obsolete.Add(pair.Key);
            foreach(var id in obsolete) {
                if(bodies[id])Object.Destroy(bodies[id]);
                bodies.Remove(id);rigs.Remove(id);casts.Remove(id);
            }
            foreach(var p in world.players)
            {
                Performance(p.Id).Advance(p,scores,dt);
                if(!bodies.TryGetValue(p.Id,out var model))
                {
                    if(!p.connected)continue;
                    model=art.Place("Seeker",environment.transform,p.p.U(),p.yaw);
                    bodies[p.Id]=model;
                }
                bool show=p.connected && (p.Alive || p.pose==Pose.Dead && p.Phase<1) && (p!=PointOfView||!FirstPerson||Reflecting);
                if(model.activeSelf!=show)model.SetActive(show);
                if(!show)continue;
                Detail(3,true);
                if(!rigs.TryGetValue(p.Id,out var rig))rigs[p.Id]=rig=new Rig(this,model,art,p.Id);
                var gait=rig.gait;
                float heading=gait.Follow(p,rules.motion,dt);
                model.transform.SetPositionAndRotation(p.p.U(),Quaternion.Euler(0,heading,0));
                string motion=p.pose==Pose.Sit?"Seeker_Sit":p.pose==Pose.Stand?"Seeker_Stand":
                    p.Seated?"Seeker_Seated":!p.grounded?"Seeker_Jump":p.low>.55f?"Seeker_Crouch":
                    p.motion<.1f?"Seeker_Idle":p.running?"Seeker_Run":"Seeker_Walk";
                var clip=art.Clip(motion);
                if(clip)
                {
                    bool still=p.grounded && p.low>.55f && p.speed<rules.motion.stop_m_s && !p.Seated;
                    float t=p.pose==Pose.Sit||p.pose==Pose.Stand?p.Phase*clip.length:
                        !p.grounded?Mathf.Clamp01(.5f-p.velocityY*.067f)*clip.length:
                        p.Seated||motion=="Seeker_Idle"?Mathf.Repeat(elapsed,clip.length):Mathf.Repeat(p.stride,1)*clip.length;
                    gait.Sample(model,clip,t,still,dt);
                }
                Detail(3,false);
                Detail(4,true);
                PoseBody(p,model,dt);
                BodyVisibility(model,p==PointOfView && FirstPerson);
                Detail(4,false);
            }
            HandsFrame(dt);
        }
        partial void PoseBody(PlayerState p,GameObject actor,float dt);
        partial void HandsFrame(float dt);
        partial void CameraEffects(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov);
    }
}
