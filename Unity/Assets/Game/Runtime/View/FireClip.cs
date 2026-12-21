using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Abyss
{
    // Baked vertex tracks from Motion3. The topology, colour ramps and triangles stay fixed.
    sealed class FireClip
    {
        public readonly float seconds;
        readonly int frames,vertices;
        readonly Color32[] palette;
        readonly int[] faces;
        readonly Vector3[] samples;
        readonly Bounds bounds;
        public FireClip(byte[] packed)
        {
            using var source=new MemoryStream(packed,false);
            using var r=new BinaryReader(new GZipStream(source,CompressionMode.Decompress));
            if(r.ReadUInt32()!=0x33305846)throw new InvalidDataException("Версия анимации огня");
            frames=r.ReadInt32();vertices=r.ReadInt32();
            faces=new int[r.ReadInt32()];float unit=1f/r.ReadInt32();seconds=r.ReadSingle();
            palette=new Color32[vertices];
            var colors=r.ReadBytes(4*vertices);
            for(int j=0;j<vertices;j++)palette[j]=new Color32(colors[4*j],colors[4*j+1],colors[4*j+2],255);
            Buffer.BlockCopy(r.ReadBytes(4*faces.Length),0,faces,0,4*faces.Length);
            samples=new Vector3[frames*vertices];
            var xyz=new short[samples.Length*3];
            Buffer.BlockCopy(r.ReadBytes(xyz.Length*2),0,xyz,0,xyz.Length*2);
            var min=Vector3.one*float.MaxValue;
            var max=Vector3.one*float.MinValue;
            for(int j=0;j<samples.Length;j++)
            {
                samples[j]=new Vector3(xyz[3*j]*unit,xyz[3*j+1]*unit,xyz[3*j+2]*unit);
                min=Vector3.Min(min,samples[j]);max=Vector3.Max(max,samples[j]);
            }
            bounds=new Bounds((min+max)*.5f,max-min+Vector3.one*.001f);
        }
        public Mesh NewMesh(string name,out Vector3[] buffer)
        {
            buffer=new Vector3[vertices];
            var m=new Mesh{name=name};m.MarkDynamic();
            m.vertices=buffer;m.colors32=palette;m.triangles=faces;
            m.bounds=bounds;
            return m;
        }
        public void Sample(Mesh mesh,Vector3[] current,float normalized)
        {
            float t=Mathf.Clamp01(normalized)*(frames-1);
            int i=Mathf.Min((int)t,frames-2);
            int k=i*vertices;
            float w=t-i;
            for(int j=0;j<vertices;j++,k++)current[j]=Vector3.LerpUnclamped(samples[k],samples[k+vertices],w);
            mesh.SetVertices(current,0,vertices,MeshUpdateFlags.DontRecalculateBounds);
        }
    }

    sealed class FireSurface : IDisposable
    {
        public readonly Mesh mesh;
        public readonly GameObject go;
        public Transform T=>go.transform;
        public readonly Vector3[] buffer;
        public readonly FireClip clip;
        public float age;
        public int owner;
        public FireSurface(Transform parent,Material paint,string name,FireClip track)
        {
            clip=track;
            mesh=track.NewMesh(name,out buffer);
            go=Place(parent,mesh,paint);
        }
        public static GameObject Place(Transform parent,Mesh mesh,Material mat)
        {
            var obj=new GameObject(mesh.name);
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var draw=obj.AddComponent<MeshRenderer>();
            draw.sharedMaterial=mat;draw.shadowCastingMode=ShadowCastingMode.Off;
            draw.receiveShadows=false;draw.lightProbeUsage=LightProbeUsage.Off;
            draw.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            return obj;
        }
        public void Dispose()
        {
            if(go)Object.Destroy(go);
            if(mesh)Object.Destroy(mesh);
        }
    }
}
