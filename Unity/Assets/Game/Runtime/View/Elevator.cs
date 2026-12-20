using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Abyss.Core;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly Transform[] grilles=new Transform[2], irises=new Transform[2], shaft=new Transform[5];
        readonly Vector3[] irisRest=new Vector3[2];
        readonly List<(Renderer r,Material[] on,Material[] off)> bulbs=new List<(Renderer,Material[],Material[])>();
        Transform tunnel,arrow,button;
        Quaternion restAngle;
        Mesh dial;
        MeshRenderer scaleLight;
        Lettering liftDigits;
        bool lit=true;
        float offset,heightTravel,lastDial=-1;
        readonly Vector3[] radii=new Vector3[50];
        Light warningLight;

        partial void InitExtras()
        {
            for(int i=0;i<2;i++)
            {
                string side=i==0?"L":"R";
                grilles[i]=cabin.Part("Lift.Entrance.Gate"+side);
                irises[i]=cabin.Part("Lift.Entrance.Eye"+side+".Iris");
                irisRest[i]=irises[i].localPosition;
            }
            button=cabin.Part("Lift.Entrance.Button");
            var root=environment.transform;
            tunnel=new GameObject("Шахта").transform;
            tunnel.SetParent(root,false);
            for(int i=0;i<shaft.Length;i++)shaft[i]=art.Place("ShaftBay",tunnel,Vector3.zero).transform;
            tunnel.gameObject.SetActive(false);
            Vector3 center=layout.At("Lift",0,.43f,2.597f).U();
            var meter=art.Place("Gauge",root,center);
            arrow=meter.Part("Gauge.Needle");
            restAngle=arrow.rotation;
            var fan=new GameObject("Готовность всех участников",typeof(MeshFilter),typeof(MeshRenderer));
            fan.transform.SetParent(meter.transform,false);
            fan.transform.localPosition=Vector3.forward*.052f;
            int[] indices=new int[48*3];
            for(int i=0;i<48;i++){indices[i*3+1]=i+1;indices[i*3+2]=i+2;}
            dial=new Mesh{name="Деления загрузки",vertices=radii,triangles=indices};
            dial.MarkDynamic();
            dial.bounds=new Bounds(Vector3.zero,Vector3.one*1.17f);
            var normals=new Vector3[radii.Length];Array.Fill(normals,Vector3.forward);dial.normals=normals;
            fan.GetComponent<MeshFilter>().sharedMesh=dial;
            scaleLight=fan.GetComponent<MeshRenderer>();
            scaleLight.sharedMaterial=art.Mat("Base.Neon");scaleLight.shadowCastingMode=ShadowCastingMode.Off;
            liftDigits=new Lettering(art.font,root,layout.At("Lift",0,-.572f,2.978f).U(),
                Quaternion.identity,.919f,.419f);
            foreach(var model in new[]{cabin,meter})
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] on=r.sharedMaterials;
                bool changed=false;
                Material Dark(Material mat)
                {
                    if(!mat || !mat.IsKeywordEnabled("_EMISSION"))return mat;
                    changed=true;
                    return art.Mat(mat.name=="Base.Glow"?"Base.Bronze":"Base.Night");
                }
                var off=Array.ConvertAll(on,Dark);
                if(changed)bulbs.Add((r,on,off));
            }
            warningLight=Lamp(eye.transform,new Vector3(0,.31f,-.21f),"ff1909",0,6);
            warningLight.enabled=false;
            Grille(0);Dial(0);
        }

        void Grille(float t)
        {
            float k=V.Smooth(t);
            for(int i=0;i<2;i++)
            {
                var grill=grilles[i];
                grill.position=layout.At("Lift",(i==0?-1:1)*Lerp(1.53f,.863f,k),-.201f).U();
                grill.localScale=new Vector3(1+3.475f*k,1,1);
            }
        }
        void Dial(float t)
        {
            t=Clamp01(t);
            if(lastDial==t)return;
            lastDial=t;
            arrow.rotation=Quaternion.AngleAxis(-90+180*t,Vector3.forward)*restAngle;
            scaleLight.enabled=t>.001f;
            if(t<=0)return;
            for(int i=0;i<49;i++)
            {
                float a=i*t*PI/48;
                radii[i+1]=new Vector3(Cos(a),Sin(a),0)*.489f;
            }
            dial.vertices=radii;
        }
        void Current(bool value,float amplitude=1)
        {
            if(value!=lit)
            {
                lit=value;
                foreach(var (r,on,off) in bulbs)r.sharedMaterials=value?on:off;
            }
            cabinLights[0].intensity=value?5.5f*amplitude:0;
            cabinLights[1].intensity=value?3.9f*amplitude:0;
        }
        void ShaftMotion(float distance)
        {
            if(!tunnel.gameObject.activeSelf)tunnel.gameObject.SetActive(true);
            const float length=4.52f;
            offset=Repeat(offset+distance,length);
            for(int i=0;i<shaft.Length;i++)
                shaft[i].localPosition=layout.At("Lift",0,-1.34f,offset+(i-2)*length).U();
        }
        void Eyes(float dt)
        {
            var a=layout.At("Lift",0,-.62f,3.47f);
            float best=13;
            V focus=default;
            bool following=false;
            if(lit)foreach(var p in world.players)
            {
                if(!p.connected || !p.Alive || p.p.z>a.z)continue;
                V target=p.Eye(rules);
                float d=V.Distance(target,a);
                if(d>best || !app.Sim.map.Visible(a,target,"Lift"))continue;
                best=d;focus=target;following=true;
            }
            for(int i=0;i<2;i++)
            {
                var iris=irises[i];
                Vector3 where=irisRest[i];
                if(following)
                {
                    var n=(focus.U()-iris.position).normalized;
                    where+=new Vector3(-n.x*.088f,0,n.y*.079f);
                }
                iris.localPosition=Vector3.Lerp(iris.localPosition,where,1-Exp(-dt*8.46f));
            }
        }
        void CabinFrame(float dt)
        {
            CabinDust(dt);
            var ride=world.lift;
            bool inside=ride.stage==Passage.Travel;
            bool opening=ride.stage==Passage.Opening;
            bool counting=ride.stage==Passage.Countdown;
            bool alarm=counting && !world.Away && ride.Left<=3;
            float t=ride.time;
            Grille(opening?1-ride.Fraction:ride.stage==Passage.Closing?ride.Fraction:inside?1:0);
            liftDigits.Active(counting || ride.stage==Passage.Announcing || app.Sim.Power && !inside);
            string sign=counting?app.Sim.Counter.ToString():ride.stage==Passage.Announcing?"!":world.Run.level.ToString();
            liftDigits.Set(sign,ConvertSpace.Hex(alarm?"ff4f2e":"ffde73"));
            if(inside)
            {
                float hurry=ride.returning?0:V.Smooth((ride.Fraction-.71f)*3.49f);
                heightTravel=Lerp(4.321f,11.89f,hurry)*V.Smooth(t/.33f);
                ShaftMotion((ride.returning?-1:1)*heightTravel*dt);
                bool flicker=!app.Config.reduceFlash && (t<.167f || (t>2.171f && t<2.291f));
                Current(!flicker,.797f+.097f*Cos(13*t));
                Dial(ride.progress);
            }
            else
            {
                if(tunnel.gameObject.activeSelf)tunnel.gameObject.SetActive(false);
                Current(app.Sim.Power);
                Dial(0);
                Eyes(dt);
            }
            warningLight.enabled=alarm;
            warningLight.intensity=alarm?(app.Config.reduceFlash?1.412f:5.7f+4.82f*Sin(t*10.47f)):0;
            moon.color=alarm?Color.Lerp(ConvertSpace.Hex("e9deff"),ConvertSpace.Hex("ff3621"),
                app.Config.reduceFlash?.26f:.49f+.42f*Sin(t*10.47f)):ConvertSpace.Hex("e9deff");
        }
        partial void UpdateTravel(float dt)
        {
            CabinFrame(dt);
            float amount=0;
            foreach(var p in world.players)amount=Max(amount,p.liftHold/rules.factory.liftHold);
            if(world.lift.stage==Passage.Announcing || world.lift.stage==Passage.Countdown)amount=1;
            float pressure=V.Smooth(amount*10);
            button.position=layout.LiftButton.U()-Vector3.forward*.019f*pressure;
            if(amount>0)
            {
                var c=button.position+new Vector3(0,-.053f,.181f);
                float ring=FirstPerson && me.liftHold>0?Clamp(.194f*(eye.transform.position-c).magnitude,.189f,.292f):.172f;
                var tangent=FirstPerson && me.liftHold>0?-eye.transform.right:Vector3.right;
                DrawArc("Neon",c,tangent,Vector3.up,2*PI*amount,PI*.5f,.015f,ring,48);
                if(Chance(18,dt))
                {
                    float a=amount*2*PI+PI*.5f;
                    sparks.Add("Sky",c+ring*(tangent*Cos(a)+Vector3.up*Sin(a)),Scatter(.112f),.009f,.36f,-.29f);
                }
            }
            RescueFrame(dt);
        }
        partial void WhileLoading(float dt)
        {
            if(world==null || me==null || world.lift.stage!=Passage.Travel)return;
            elapsed+=dt;
            CabinFrame(dt);
            CameraFrame(dt);
            PersonFrame(dt);
            sparks.Tick(dt);
        }
        partial void ClearPassage()
        {
            warningLight.enabled=false;
            moon.color=ConvertSpace.Hex("e9deff");
            if(world?.lift.stage!=Passage.Travel)
            {
                Grille(0);Current(true);Dial(0);
                liftDigits.Active(false);
                tunnel.gameObject.SetActive(false);
                button.position=layout.LiftButton.U();
            }
            ResetRescue();
        }
        partial void ReleaseOther()
        {
            EmptyCabin();ClearPhantoms();
            if(dial)Object.Destroy(dial);
            FreeCast();
        }
        partial void FreeCast();
        partial void RescueFrame(float dt);
        partial void ResetRescue();

        partial void FurtherCamera(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov)
        {
            var l=world.lift;
            if(l.stage==Passage.Travel)
            {
                float t=l.time;
                float jolt=(1-V.Smooth(t/.481f))*.89f+.06f+.144f*Pow(Sin(t*3.06f),4);
                rot*=Quaternion.Euler(new Vector3(.94f*Sin(t*29),.673f*Sin(t*39),Cos(t*33))*(jolt*app.Config.shake));
                pos.y+=.024f*Sin(t*36)*jolt*app.Config.shake;
                fov=Lerp(fov,Max(fov,74),V.Smooth(t/.372f));
            }
            if(p.pose==Pose.Pull)
            {
                float k=HoldPose.Arch(p.Phase,.153f,.37f,.8f,1);
                if(p.handType==2)pos.y-=.91f*k;
                rot*=Quaternion.Euler(Sin(p.Phase*37)*4*k*app.Config.shake,0,(p.handType==2?38:9)*k*app.Config.shake);
            }
            FieldCamera(p,dt,ref pos,ref rot,ref fov);
        }
        partial void FieldCamera(PlayerState p,float dt,ref Vector3 pos,ref Quaternion rot,ref float fov);
    }
}
