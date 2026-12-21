using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Abyss
{
    enum Accent { IceBlade, Rime, Nectar, Husk, Slag, Leaf, Aid, Splint, Clasp, Facet }

    // One world-space mesh for all solid, depth-tested magical accents. Each
    // palette entry belongs to a face. Normals are reconstructed in Relic.
    sealed class Figures : System.IDisposable
    {
        sealed class Pattern
        {
            public Vector3[] source;
            public Color32[] color;
            public int[] indices;
        }
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Material enamel;
        readonly List<Vector3> position=new(8192);
        readonly List<Color32> color=new(8192);
        readonly List<Vector3> pulse=new(8192);
        readonly List<int> indices=new(16384);
        readonly Pattern[] forms;
        public Figures(Transform parent)
        {
            var binary=Resources.Load<TextAsset>("Look/Figures");
            using var reader=new BinaryReader(new MemoryStream(binary.bytes));
            int count=System.Enum.GetNames(typeof(Accent)).Length;
            if(reader.ReadInt32()!=0x11464D58 || reader.ReadInt32()!=count || reader.ReadInt32()!=1)
                throw new InvalidDataException("Figures.bytes");
            forms=new Pattern[count];
            for(int i=0;i<count;i++)
            {
                string name=reader.ReadString();
                if(name!=((Accent)i).ToString())throw new InvalidDataException(name);
                int v=reader.ReadUInt16(),t=reader.ReadUInt16();
                Pattern f=forms[i]=new Pattern{source=new Vector3[v],color=new Color32[v],indices=new int[t]};
                for(int j=0;j<v;j++)
                {
                    f.source[j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    f.color[j]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                }
                for(int j=0;j<t;j++)
                {
                    int slot=reader.ReadUInt16();
                    if(slot>=v)throw new InvalidDataException(name);
                    f.indices[j]=slot;
                }
            }
            var obj=new GameObject("Формы заклинаний",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            enamel=new Material(Resources.Load<Shader>("Look/Relic")){name=obj.name};
            mesh=new Mesh{name=obj.name};
            mesh.MarkDynamic();
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=enamel;renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;renderer.enabled=false;
        }
        public void Add(Accent id,Vector3 anchor,Quaternion turn,float height,float width=1,float power=.76f,Color? stone=null)
        {
            if(height<.003f || width<.001f)return;
            var form=forms[(int)id];
            int start=position.Count;
            if(start+form.source.Length>=65535)return;
            var matrix=Matrix4x4.TRS(anchor,turn,new Vector3(height*width,height,height*width));
            for(int i=0;i<form.source.Length;i++)
            {
                Vector3 p=form.source[i];
                position.Add(matrix.MultiplyPoint3x4(p));
                Color32 ink=form.color[i];
                if(stone.HasValue)
                {
                    Color cut=(Color)ink;
                    float gleam=Mathf.SmoothStep(0,.39f,Mathf.InverseLerp(.93f,1,cut.r));
                    Color t=Color.Lerp(stone.Value,Color.white,gleam);
                    ink=new Color(cut.r*t.r,cut.g*t.g,cut.b*t.b,cut.a);
                }
                color.Add(ink);pulse.Add(new Vector3(power,p.y,(float)id));
            }
            foreach(int i in form.indices)indices.Add(start+i);
        }
        public void Draw()
        {
            if(position.Count==0)
            {
                if(renderer.enabled)renderer.enabled=false;
                return;
            }
            mesh.Clear();
            mesh.SetVertices(position);mesh.SetColors(color);mesh.SetUVs(0,pulse);
            mesh.SetTriangles(indices,0,true);
            renderer.enabled=true;
            Clear();
        }
        void Clear(){position.Clear();color.Clear();pulse.Clear();indices.Clear();}
        public void Hide(){Clear();renderer.enabled=false;}
        public void Dispose()
        {
            Object.Destroy(mesh);Object.Destroy(enamel);Object.Destroy(renderer.gameObject);
        }
    }
}
