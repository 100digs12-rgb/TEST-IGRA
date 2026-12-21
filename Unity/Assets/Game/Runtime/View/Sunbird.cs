using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Abyss
{
    // Baked from the watched Blender pose, including secondary motion and the
    // release of individual flight feathers. All birds share this one mesh.
    sealed class Sunstream : IDisposable
    {
        public readonly Mesh shape;
        public readonly Material fire;
        public readonly int joints;
        readonly int first,last;
        readonly Key[] keys;
        readonly int[] ends=new int[6];
        readonly Vector3[] quills=new Vector3[6];
        readonly struct Key
        {
            public readonly Quaternion rotation;
            public readonly Vector3 position;
            public readonly float scale;
            public Key(BinaryReader r)
            {
                position=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                rotation=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                scale=r.ReadSingle();
            }
            public Matrix4x4 Tween(in Key other,float t)
            {
                return Matrix4x4.TRS(Vector3.LerpUnclamped(position,other.position,t),
                    Quaternion.LerpUnclamped(rotation,other.rotation,t),Vector3.one*LerpUnclamped(scale,other.scale,t));
            }
        }
        public Sunstream()
        {
            var text=Resources.Load<TextAsset>("Fire/Solar");
            using var stream=new MemoryStream(text.bytes,false);
            using var reader=new BinaryReader(new GZipStream(stream,CompressionMode.Decompress));
            if(reader.ReadUInt32()!=0x124e5553)throw new InvalidDataException("Версия феникса");
            int count=reader.ReadInt32(),n=reader.ReadInt32();
            joints=reader.ReadInt32();
            first=reader.ReadInt32();last=reader.ReadInt32();
            if(joints<3 || joints>168 || first!=12 || last!=93 || count>65535 || n%3!=0)
                throw new InvalidDataException("Сетка феникса");
            var p=new Vector3[count];var color=new Color32[count];var b=new Vector3[count];
            for(int i=0;i<count;i++)
            {
                p[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                color[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
                int parent=reader.ReadByte(),child=reader.ReadByte();
                if(parent>=joints || child>=joints)throw new InvalidDataException("Кости феникса");
                b[i]=new Vector3(parent,child,reader.ReadByte()/255f);
            }
            var triangles=new int[n];
            for(int i=0;i<n;i++)triangles[i]=reader.ReadUInt16();
            keys=new Key[joints*(last+1-first)];
            for(int i=0;i<keys.Length;i++)keys[i]=new Key(reader);
            for(int i=0;i<ends.Length;i++)
            {
                ends[i]=reader.ReadInt32();
                if((uint)ends[i]>=joints)throw new InvalidDataException("Перо феникса");
                quills[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            }
            shape=new Mesh{name="Солнечный феникс",vertices=p,colors32=color};
            shape.SetUVs(0,b);shape.triangles=triangles;
            shape.bounds=new Bounds(Vector3.zero,new Vector3(9,8,9));
            shape.UploadMeshData(true);
            fire=new Material(Resources.Load<Shader>("Fire/Solar")){name="Опахало феникса"};
        }
        public Vector3 WingTip(int i,float frame)
        {
            float t=Clamp(frame,first,last);
            int k=Min((int)t,last-1);
            int b=(k-first)*joints+ends[i];
            return keys[b].Tween(keys[b+joints],t-k).MultiplyPoint3x4(quills[i]);
        }
        public void Sample(Matrix4x4[] palette,float frame)
        {
            float t=Clamp(frame,first,last);
            int k=Min((int)t,last-1);
            int start=(k-first)*joints;
            for(int j=0;j<joints;j++)palette[j]=keys[start+j].Tween(keys[start+j+joints],t-k);
        }
        public void Dispose()
        {
            Object.Destroy(shape);
            Object.Destroy(fire);
        }
    }

    sealed class Sunbird : IDisposable
    {
        static readonly int Joints=Shader.PropertyToID("_Joints");
        static readonly int Age=Shader.PropertyToID("_Age");
        readonly Matrix4x4[] palette;
        readonly MaterialPropertyBlock block=new();
        readonly GameObject go;
        readonly MeshRenderer renderer;
        readonly Sunstream source;
        public bool reserved;
        public int charging;
        public bool Active=>go.activeSelf || reserved;
        public Sunbird(Transform parent,Sunstream track)
        {
            source=track;
            palette=new Matrix4x4[track.joints];
            go=FireSurface.Place(parent,source.shape,source.fire);
            renderer=go.GetComponent<MeshRenderer>();
            Hide();
        }
        public void Draw(Vector3 position,Vector3 direction,float frame,float size)
        {
            if(!go.activeSelf)go.SetActive(true);
            var heading=direction.sqrMagnitude<.00001f?Vector3.forward:direction.normalized;
            var rotation=Quaternion.LookRotation(heading,Abs(heading.y)>.99f?Vector3.forward:Vector3.up);
            go.transform.SetPositionAndRotation(position,rotation);
            go.transform.localScale=Vector3.one*size;
            source.Sample(palette,frame);
            block.SetMatrixArray(Joints,palette);
            block.SetFloat(Age,frame);
            renderer.SetPropertyBlock(block);
        }
        public Vector3 WingTip(int i,float frame,Vector3 position,float span)
            =>position+go.transform.rotation*(source.WingTip(i,frame)*span);
        public void Hide(){go.SetActive(false);charging=0;reserved=false;}
        public void Dispose(){if(go)Object.Destroy(go);}
    }
}
