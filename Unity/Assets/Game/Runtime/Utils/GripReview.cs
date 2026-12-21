#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal Transform StudyGrip(bool near,out GameObject player)
        {
            if(near)
            {
                if(!close || !close.activeSelf){player=null;return null;}
                close.transform.SetParent(environment.transform,true);
                player=right.Glove;
                return hands.piece?.T;
            }
            player=Principal?.model;
            return Principal?.gear?.piece?.T;
        }
        internal void RestoreGrip()
        {
            if(close && close.transform.parent!=eye.transform)
            {
                close.transform.SetParent(eye.transform,true);
                close.transform.localPosition=Vector3.zero;
            }
        }
    }

    public sealed partial class GameApp
    {
        Vector3 viewer;
        Quaternion orientation;
        float studyFov;
        void PoseGloves()
        {
            Camera c=Stage.eye;
            viewer=c.transform.position;
            orientation=c.transform.rotation;
            studyFov=c.fieldOfView;nearClip=c.nearClipPlane;
            if(chapter<=0 || n>=5 || age<.176f)return;
            bool near=chapter==1;
            var T=Stage.StudyGrip(near,out var model);
            if(!T || !model)return;
            if(!near)ObserveRod();
            var center=T.TransformPoint(Vector3.up*.264f);
            float a=age<.56f?0:age<.86f?146:age<1.416f?-75:age<1.6f?20:70;
            Vector3 offset=Quaternion.AngleAxis(a,Vector3.up)*new Vector3(-.32f,.107f,-.89f);
            bool all=!near && age>1.246f;
            if(all)
            {
                center=Me.p.U()+Vector3.up*.637f+Vector3.right*.13f+Vector3.forward*.29f;
                offset=new Vector3(3.21f,.31f,-.328f);
            }
            else offset=T.TransformVector(offset);
            c.nearClipPlane=Max(.005f,offset.magnitude*.41f);
            c.transform.position=center+offset;
            c.transform.LookAt(center,all?Vector3.up:T.up);
            c.fieldOfView=all?45:22;
            if(frame==24 && age>.21f)MeasureGlove(model,T);
            if(n!=0 || frame!=24 || age>.7f)return;
            string key=near?"Close":"Body";
            var wrist=model.Part("HandR");
            if(!wrist)return;
            Vector3 Joint(Transform f)=>(T.InverseTransformPoint(f.position)-Vector3.up*.264f)*1000;
            foreach(string digit in new[]{"Index","Middle","Ring","Little","Thumb"})
            {
                var a0=wrist.gameObject.Part(digit+".R0");var a1=wrist.gameObject.Part(digit+".R1");
                var a2=wrist.gameObject.Part(digit+".R2");
                if(!a0||!a1)continue;
                Debug.Log($"ABYSS Fingers {key} {digit} {Joint(wrist):F1} {Joint(a0):F1} {Joint(a1):F1} {(a2?Joint(a2):Vector3.zero):F1}");
            }
        }
        static void MeasureGlove(GameObject model,Transform staff)
        {
            System.Collections.Generic.Dictionary<string,float> nearest=new();
            void Sample(string joint,Vector3 position)
            {
                if(joint.Length==0)return;
                float r=Sqrt(position.x*position.x+position.z*position.z)*1000;
                if(nearest.TryGetValue(joint,out float old) && old<r)return;
                nearest[joint]=r;
            }
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(r.name!="Refit3" || !r.enabled || r.forceRenderingOff)continue;
                var mesh=r.sharedMesh;
                var links=mesh.boneWeights;var bones=r.bones;
                var world=mesh.bindposes;var coords=mesh.vertices;
                // Both the camera rig and the visible weapon are scaled in close
                // view. Transform from the same bind pose for the two cameras.
                for(int j=0;j<world.Length;j++)
                    world[j]=staff.worldToLocalMatrix*bones[j].localToWorldMatrix*world[j];
                for(int i=0;i<links.Length;i++)
                {
                    var w=links[i];
                    var joint=bones[w.boneIndex0].name;
                    if(!joint.Contains(".R") && joint!="HandR")continue;
                    var p=coords[i];
                    var at=world[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0;
                    if(w.weight1>0)at+=world[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1;
                    if(w.weight2>0)at+=world[w.boneIndex2].MultiplyPoint3x4(p)*w.weight2;
                    if(w.weight3>0)at+=world[w.boneIndex3].MultiplyPoint3x4(p)*w.weight3;
                    Sample(joint,at);
                }
            }
            foreach(var r in model.GetComponentsInChildren<MeshFilter>())
            {
                if(!r.name.Contains(".HandR.Digit") || !r.sharedMesh)continue;
                foreach(var p in r.sharedMesh.vertices)Sample(r.name,staff.InverseTransformPoint(r.transform.TransformPoint(p)));
            }
            if(nearest.Count==0)return;
            var details=new System.Text.StringBuilder("ABYSS Contact ");
            foreach(var pair in nearest)details.Append($"{pair.Key}={pair.Value:F1} ");
            Debug.Log(details.ToString());
        }
        void RestoreGloves()
        {
            Stage.RestoreGrip();Stage.eye.transform.SetPositionAndRotation(viewer,orientation);
            Stage.eye.nearClipPlane=nearClip;Stage.eye.fieldOfView=studyFov;
        }
        void GripReview()
        {
            if(IsMenu){if(frame==15)NewQA(1);return;}
            if(chapter==0)
            {
                if(frame<16)return;
                Warp(new V(-.055f,Rules.layout.lower,7.58f),0);
                Angle();Next();return;
            }
            bool first=chapter==1;
            if(n>=5)
            {
                if(!first){Done();return;}
                Angle(true);Next();return;
            }
            if(frame==1)
            {
                Me.record.skin=n;
                var w=Sim.Run.New(Kind.Staff,3,School.Rage);
                w.weapon.level=30;
                Me.record.bag=new InventoryState();Me.Bag.Add(w,5);
                Me.record.charge=1;Me.attackCooldown=0;
                injected.pitch=first?-2:-53;
                age=0;
            }
            if(!first)injected.held=Buttons.Crouch;
            if(age>.98f && stepIndex==3)injected.down=Buttons.Use;
            Frames((first?"Palm":"Crouch")+n,.473f,.712f,.971f,1.31f,1.494f,1.611f,1.838f);
            if(age>2.153f)
            {
                if(!first)ReportRod();
                Phase();
            }
        }
    }
}
#endif
