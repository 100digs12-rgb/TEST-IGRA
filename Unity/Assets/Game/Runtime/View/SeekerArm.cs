using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Abyss
{
    // First person uses the actual skinned Seeker mesh and bind poses. The camera only
    // needs triangles belonging to this arm, never the head, clothing on the torso or legs.
    sealed class SeekerArm
    {
        readonly GameObject model;
        readonly Transform frame,upper,forearm,wrist;
        readonly SkinnedMeshRenderer surface;
        readonly Mesh mesh;
        readonly Material[] original;
        readonly ArtBank art;
        readonly int side;
        readonly string suffix;
        readonly Transform[,] fingers=new Transform[5,3];
        readonly Quaternion[,] rest=new Quaternion[5,3];
        readonly Transform[] suitParts=new Transform[3];
        CostumeHand costumeHand;
        readonly Quaternion baseArm,baseFore,baseWrist;
        readonly Vector3 armAxis,foreAxis;
        readonly float knuckle;
        internal GameObject Glove=>model;
        public bool Visible=>model.activeInHierarchy;
        public Vector3 PalmDirection
        {
            get
            {
                var index=fingers[0,0].position;var little=fingers[3,0].position;
                return side*Vector3.Cross((index+little)*.5f-wrist.position,index-little).normalized;
            }
        }
        public SeekerArm(ArtBank art,Transform parent,int sign)
        {
            this.art=art;
            side=sign;suffix=side>0?"R":"L";
            model=art.Place("Seeker",parent,Vector3.zero);
            model.name="Искатель • "+suffix;
            if(model.TryGetComponent<Animator>(out var animator))animator.enabled=false;
            frame=model.transform;
            upper=model.Part("Arm"+suffix);forearm=model.Part("Sleeve"+suffix);wrist=model.Part("Hand"+suffix);
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))r.enabled=false;
            surface=model.Part("Refit3").GetComponent<SkinnedMeshRenderer>();
            mesh=Extract(surface,upper,forearm,out original);
            surface.sharedMesh=mesh;
            surface.sharedMaterials=original;
            surface.updateWhenOffscreen=true;
            surface.localBounds=new Bounds(Vector3.zero,Vector3.one*6);
            surface.shadowCastingMode=ShadowCastingMode.Off;surface.receiveShadows=false;
            int k=0;
            foreach(string name in new[]{"Index","Middle","Ring","Little","Thumb"})
            {
                for(int j=0;j<(k==4?2:3);j++)
                {
                    var joint=model.Part(name+"."+suffix+j);
                    fingers[k,j]=joint;rest[k,j]=joint.localRotation;
                }
                k++;
            }
            Vector3 Local(Transform bone)=>frame.InverseTransformPoint(bone.position);
            var index=Local(fingers[0,0]);var last=Local(fingers[3,0]);
            var aim=(index+last)*.5f-Local(wrist);
            knuckle=aim.magnitude*.68f;
            var basis=Quaternion.LookRotation(aim,index-last);
            baseWrist=Quaternion.Inverse(basis)*Quaternion.Inverse(frame.rotation)*wrist.rotation;
            baseArm=Quaternion.Inverse(frame.rotation)*upper.rotation;
            baseFore=Quaternion.Inverse(frame.rotation)*forearm.rotation;
            armAxis=Local(forearm)-Local(upper);foreAxis=Local(wrist)-Local(forearm);
            // Solve each segment independently. Stretch in the sleeve must not scale the fingers.
            wrist.SetParent(frame,true);forearm.SetParent(frame,true);upper.SetParent(frame,true);
            model.SetActive(false);
        }

        static Mesh Extract(SkinnedMeshRenderer source,Transform arm,Transform sleeve,out Material[] materials)
        {
            var data=source.sharedMesh;
            var bones=source.bones;
            var selected=Array.ConvertAll(bones,b=>b && (b==arm || b.IsChildOf(arm)));
            var weights=data.boneWeights;
            // Cut at an entire cross section, below the shoulder patch. The
            // shoulder seam itself has partial torso weights. Cutting triangles
            // by weights alone left a thin strip and an open hole in the sleeve.
            var vertices=data.vertices;
            int upperIndex=Array.IndexOf(bones,arm),sleeveIndex=Array.IndexOf(bones,sleeve);
            var bind=data.bindposes;
            var armSpace=bind[upperIndex];
            var segment=armSpace.MultiplyPoint3x4(bind[sleeveIndex].inverse.MultiplyPoint3x4(Vector3.zero));
            var length=segment.sqrMagnitude;
            var step=armSpace.inverse.MultiplyVector(segment);
            float Along(int i)=>Vector3.Dot(armSpace.MultiplyPoint3x4(vertices[i]),segment)/length;
            bool ArmWeight(BoneWeight w)=>w.boneIndex0==upperIndex || w.boneIndex1==upperIndex && w.weight1>0;
            var from=new List<int>();
            var sub=new List<int[]>();
            var map=new Dictionary<int,int>();
            var surfaces=new List<Material>();
            var palette=source.sharedMaterials;
            bool Member(int i)
            {
                var w=weights[i];
                if(ArmWeight(w) && Along(i)<.406f)return false;
                return selected[w.boneIndex0] && (w.weight1<=0 || selected[w.boneIndex1]) &&
                    (w.weight2<=0 || selected[w.boneIndex2]) && (w.weight3<=0 || selected[w.boneIndex3]);
            }
            int Copy(int i)
            {
                if(!map.TryGetValue(i,out int v)){map.Add(i,v=from.Count);from.Add(i);}
                return v;
            }
            for(int part=0;part<data.subMeshCount;part++)
            {
                var idx=data.GetTriangles(part);
                var kept=new List<int>();
                for(int i=0;i<idx.Length;i+=3)
                {
                    if(!Member(idx[i]) || !Member(idx[i+1]) || !Member(idx[i+2]))continue;
                    for(int j=0;j<3;j++)kept.Add(Copy(idx[i+j]));
                }
                if(kept.Count==0)continue;
                sub.Add(kept.ToArray());surfaces.Add(palette[part]);
            }
            if(from.Count==0)throw new InvalidOperationException("В Refit3 нет геометрии "+arm.name);
            T[] Gather<T>(T[] input)=>from.ConvertAll(i=>input[i]).ToArray();
            // The camera is farther back than the third-person shoulder. Taper
            // the yoke out of shot while keeping the wrist, elbow and glove intact.
            foreach(int i in from)
            {
                if(!ArmWeight(weights[i]))continue;
                float s=Along(i);
                if(s>=.971f)continue;
                float q=s<.69f?Lerp(-.087f,.168f,InverseLerp(.417f,.688f,s)):
                    s<.79f?Lerp(.168f,.438f,InverseLerp(.688f,.771f,s)):
                    Lerp(.438f,.971f,InverseLerp(.771f,.971f,s));
                if(s<.708f)weights[i]=new BoneWeight{boneIndex0=upperIndex,weight0=1};
                vertices[i]+=(q-s)*step;
            }
            var mesh=new Mesh{name="Refit3 • "+arm.name,vertices=Gather(vertices),uv=Gather(data.uv),
                normals=Gather(data.normals),bindposes=data.bindposes,boneWeights=Gather(weights),subMeshCount=sub.Count};
            if(data.uv2.Length==data.vertexCount)mesh.uv2=Gather(data.uv2);
            if(data.tangents.Length==data.vertexCount)mesh.tangents=Gather(data.tangents);
            for(int i=0;i<sub.Count;i++)mesh.SetTriangles(sub[i],i,false);
            mesh.RecalculateBounds();
            materials=surfaces.ToArray();
            return mesh;
        }
        public void SetColors(WorldView view,int team,int skin)
        {
            foreach(var part in suitParts)if(part){part.gameObject.SetActive(false);Object.Destroy(part.gameObject);}
            costumeHand=null;
            surface.enabled=skin==0;
            if(skin==0)
            {
                surface.sharedMaterials=original;
                view.Dress(surface.gameObject,team,0);
                return;
            }
            string key="Skin"+skin;
            var suit=art.Place(key,frame,Vector3.zero);
            view.Trim(suit,team);
            var joints=new[]{upper,forearm,wrist};
            for(int i=0;i<3;i++)
            {
                var part=suit.Part(key+"."+joints[i].name);
                part.SetParent(joints[i],false);
                part.localPosition=Vector3.zero;
                part.localRotation=Quaternion.LookRotation(Vector3.right*side,Vector3.forward);
                suitParts[i]=part;
                foreach(var t in part.GetComponentsInChildren<Transform>(true))t.gameObject.layer=frame.gameObject.layer;
                foreach(var renderer in part.GetComponentsInChildren<Renderer>(true))
                {renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
            }
            costumeHand=new CostumeHand(suitParts[2],key,suffix);
            suit.SetActive(false);Object.Destroy(suit);
        }

        public void Apply(Palm pose,float size,float extend=0)
        {
            bool visible=pose.visible && size>.01f;
            if(visible!=model.activeSelf)model.SetActive(visible);
            if(!visible)return;
            frame.localScale=Vector3.one*size;
            frame.localPosition=Vector3.zero;
            var hand=pose.pos/size-pose.rot*Vector3.forward*(pose.shaft?.061f:knuckle);
            // Pull the elbow outwards as the wrist rises. Keep the sleeve's open end
            // outside the lens even while pouring a vial for a tall ally.
            var shoulder=new Vector3(side*.481f,Min(-.454f,hand.y-.152f),Min(.047f,hand.z-.205f));
            var mid=Vector3.Lerp(shoulder,hand,.535f);
            var elbow=mid+new Vector3(side*(.065f+.214f*extend),-.086f-.088f*extend,-.024f+.051f*extend);
            // Preserve a round cuff at the wrist even when the close camera
            // puts the shoulder further back than the real shoulder bone.
            if(pose.shaft)elbow+=new Vector3(side*.151f,-.061f,.026f);
            var direction=(hand-elbow).normalized;
            if(costumeHand==null)
            {
                float armLength=Clamp((hand-elbow).magnitude,foreAxis.magnitude*.972f,foreAxis.magnitude*1.213f);
                elbow=hand-direction*armLength;
            }
            var reach=(elbow-shoulder).normalized;
            upper.localScale=new Vector3(1,(elbow-shoulder).magnitude/armAxis.magnitude,1);
            forearm.localScale=new Vector3(1,(hand-elbow).magnitude/foreAxis.magnitude,1);
            upper.SetPositionAndRotation(frame.TransformPoint(shoulder),
                frame.rotation*Quaternion.FromToRotation(armAxis,reach)*baseArm);
            forearm.SetPositionAndRotation(frame.TransformPoint(elbow),
                frame.rotation*Quaternion.FromToRotation(foreAxis,direction)*baseFore);
            wrist.SetPositionAndRotation(frame.TransformPoint(hand),frame.rotation*pose.rot*baseWrist);
            // Start from the bind pose every frame. Flex around the character's own knuckle axis.
            for(int i=0;i<5;i++)
            {
                float flex=Clamp01(i==4?pose.thumb:i==0 && pose.point?0:pose.flex);
                for(int j=0;j<(i==4?2:3);j++)
                {
                    Transform joint=fingers[i,j];
                    if(pose.shaft)
                    {
                        StaffPath.Wrap(joint,rest[i,j],frame.rotation*pose.rot,i,j,side);
                        continue;
                    }
                    joint.localRotation=rest[i,j];
                    if(j==0 && pose.spread>0)
                    {
                        float roll=i==4?-8:(i-1.42f)*6.8f;
                        joint.rotation=Quaternion.AngleAxis(roll*pose.spread,frame.rotation*pose.rot*Vector3.right)*joint.rotation;
                    }
                    float angle=i==4?(j==0?69:-21)*flex:(j==0?17:j==1?52:46)*flex;
                    joint.rotation=Quaternion.AngleAxis(-side*angle,frame.rotation*pose.rot*Vector3.up)*joint.rotation;
                }
            }
            costumeHand?.Close(pose,0);
            if(pose.contact>0)
            {
                var tip=costumeHand?.Tip??fingers[0,2].TransformPoint(0,.037f,0);
                frame.localPosition=(pose.touch-frame.parent.InverseTransformPoint(tip))*pose.contact;
            }
        }
        public void Release(){if(mesh)Object.Destroy(mesh);}
    }
}
