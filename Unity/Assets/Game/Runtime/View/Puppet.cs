using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Rig helpers work in metres in the actor frame. Imported FBX parent rotations stay in the bind pose.
    sealed class Puppet
    {
        public sealed class Pivot
        {
            public readonly Transform bone;
            readonly Quaternion bind,basis,undoBasis,axes;
            readonly Vector3 pos,scale;
            readonly float units;
            public readonly Vector3 at;
            public Pivot(Transform t,Transform root)
            {
                bone=t;bind=t.localRotation;pos=t.localPosition;scale=t.localScale;
                basis=Quaternion.Inverse(t.parent.rotation)*root.rotation;undoBasis=Quaternion.Inverse(basis);
                axes=Quaternion.Inverse(t.rotation)*root.rotation;
                at=root.InverseTransformPoint(t.position);
                units=root.lossyScale.x/t.parent.lossyScale.x;
            }
            public Quaternion Rotation=>bone.rotation*axes;
            public float Factor=>bone.localScale.x/scale.x;
            public Vector3 Offset(Vector3 metres)=>bone.position+Rotation*metres;
            public void Rotate(float x=0,float y=0,float z=0)=>Turn(Quaternion.Euler(x,y,z));
            public void Turn(Quaternion q)=>bone.localRotation=basis*q*undoBasis*bind;
            public void Direct(Quaternion frame,Vector3 original,Vector3 goal,float weight=1)
            {
                Quaternion rotation=frame*Quaternion.FromToRotation(original,goal)*Quaternion.Inverse(axes);
                bone.rotation=weight>=.999f?rotation:Quaternion.Slerp(bone.rotation,rotation,weight);
            }
            public void Move(Vector3 p)=>bone.localPosition=pos+basis*(p*units);
            public void Set(Vector3 p)=>Move(p-at);
            public void Size(float s)=>bone.localScale=scale*s;
            public void Scale(float x,float y,float z)
            {
                Vector3 v=axes*new Vector3(x,y,z);
                bone.localScale=Vector3.Scale(scale,new Vector3(Abs(v.x),Abs(v.y),Abs(v.z)));
            }
            public void Segment(Vector3 start,Vector3 end,Vector3 rest,float width=1)
            {
                Vector3 d=end-start;
                Set(start);Turn(Quaternion.FromToRotation(rest,d));
                float amount=Max(.001f,d.magnitude/Max(.001f,rest.magnitude));
                var axis=rest.normalized;
                Scale(Abs(axis.x)>.7f?amount:width,Abs(axis.y)>.7f?amount:width,Abs(axis.z)>.7f?amount:width);
            }
        }

        public readonly GameObject go;
        public readonly GroundPoints soles;
        public readonly Transform root;
        public readonly SkinnedMeshRenderer skin;
        public readonly Dictionary<string,Pivot> joints=new Dictionary<string,Pivot>(StringComparer.Ordinal);
        public Pivot this[string key]=>joints[key];
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly Material[] original;
        Material[] fading;
        readonly Color[] dyes;
        readonly int eye=-1;
        float lastOpacity=1,lastHit,lastFrost,lastEye;
        bool ghost;
        public float clock,unfold;
        public Vector3 reach;
        public Quaternion extension;
        public float grasp;
        public int serial;
        static readonly int Dye=Shader.PropertyToID("_BaseColor"),Tint=Shader.PropertyToID("_EmissionColor");
        public Puppet(GameObject obj,float extent=0)
        {
            go=obj;root=go.transform;
            soles=obj.GetComponent<GroundPoints>();
            foreach(var t in obj.GetComponentsInChildren<Transform>(true))
            {
                if(t.name.StartsWith("J.",StringComparison.Ordinal))
                    joints.Add(t.name.Substring(2),new Pivot(t,root));
            }
            skin=go.GetComponentInChildren<SkinnedMeshRenderer>(true);
            skin.skinnedMotionVectors=false;
            skin.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            if(extent>0)skin.localBounds=new Bounds(Vector3.zero,Vector3.one*extent*2);
            original=skin.sharedMaterials;
            dyes=new Color[original.Length];
            for(int i=0;i<original.Length;i++)
            {
                dyes[i]=original[i].GetColor(Dye);
                if(original[i].name is "Base.Hex" or "Base.EmbroideredX")eye=i;
            }
        }
        public void Replace(string name,Material replacement)
        {
            for(int i=0;i<original.Length;i++)if(original[i].name==name)
            {
                original[i]=replacement;dyes[i]=replacement.GetColor(Dye);
            }
            skin.sharedMaterials=original;
        }
        public void Place(Vector3 at,float yaw)
        {
            root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            root.localScale=Vector3.one;
        }
        public void Shade(WorldView scene,float alpha,float hit,float frost,float glare)
        {
            if(lastOpacity==alpha && lastHit==hit && lastFrost==frost && lastEye==glare)return;
            bool faded=alpha<.995f;
            if(faded!=ghost)
            {
                ghost=faded;
                if(faded && fading==null)
                {
                    fading=new Material[original.Length];
                    for(int i=0;i<original.Length;i++)fading[i]=scene.Phantom(original[i]);
                }
                skin.sharedMaterials=faded?fading:original;
                skin.shadowCastingMode=faded?ShadowCastingMode.Off:ShadowCastingMode.On;
            }
            bool common=lastOpacity!=alpha || lastHit!=hit || lastFrost!=frost;
            lastOpacity=alpha;lastHit=hit;lastFrost=frost;lastEye=glare;
            for(int i=0;i<original.Length;i++)
            {
                if(!common && i!=eye)continue;
                if(!faded && hit<=0 && frost<=0 && (i!=eye || glare<=0))
                {
                    skin.SetPropertyBlock(null,i);continue;
                }
                var color=dyes[i];
                if(frost>0)color=Color.Lerp(color,new Color(.58f,1,1.4f),frost);
                if(hit>0)color=Color.Lerp(color,new Color(2.4f,.42f,.31f),hit);
                color.a*=alpha;
                block.Clear();
                block.SetColor(Dye,color);
                Color light=original[i].GetColor(Tint)*alpha;
                if(i==eye)light+=new Color(4,.13f,.043f)*glare*alpha;
                if(hit>0)light+=new Color(.72f,.08f,.026f)*hit;
                if(faded)light+=new Color(.09f,.48f,.74f)*(alpha*(1-alpha));
                block.SetColor(Tint,light);
                skin.SetPropertyBlock(block,i);
            }
        }
    }

    public sealed partial class WorldView
    {
        readonly Dictionary<Material,Material> phantoms=new Dictionary<Material,Material>();
        internal Material Phantom(Material mat)
        {
            if(phantoms.TryGetValue(mat,out var copy))return copy;
            copy=new Material(art.Mat("Base.Smoke"));
            copy.SetTexture("_BaseMap",mat.GetTexture("_BaseMap"));
            copy.SetColor("_BaseColor",mat.GetColor("_BaseColor"));
            copy.SetTexture("_EmissionMap",mat.GetTexture("_EmissionMap"));
            copy.EnableKeyword("_EMISSION");
            copy.SetFloat("_Metallic",0);
            copy.SetFloat("_Smoothness",.09f);
            copy.SetFloat("_SpecularHighlights",0);
            phantoms.Add(mat,copy);
            return copy;
        }
        void ClearPhantoms()
        {
            foreach(var copy in phantoms.Values)Object.Destroy(copy);
            phantoms.Clear();
        }
    }
}
