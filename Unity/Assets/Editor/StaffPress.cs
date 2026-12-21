using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Abyss.Editor
{
    // One surface per moving piece, plus the two glass layers of a vial.
    // Keep repeated wood-grain coordinates and both hand-painted UV channels.
    public static partial class Delivery
    {
        const string Rods=Output+"Staves/";
        static readonly Dictionary<string,int> inlays=new();
        static Material goldsmith;
        static int stampBefore,stampAfter;

        static void LayOutStaves()
        {
            Directory.CreateDirectory(Rods);
            inlays.Clear();
            stampBefore=stampAfter=0;
            var files=new List<(string name,string path,int width,int height)>();
            foreach(var p in map.Properties().OrderBy(x=>x.Name,System.StringComparer.Ordinal))
            {
                if(!(p.Name.StartsWith("Cane") || p.Name.StartsWith("Rod")))continue;
                if((float?)p.Value["opacity"]<.99f)continue;
                string path=Art+(string)p.Value["texture"];
                using var f=File.OpenRead(path);
                f.Position=16;
                int Dimension()=>f.ReadByte()<<24|f.ReadByte()<<16|f.ReadByte()<<8|f.ReadByte();
                files.Add(("Base."+p.Name,path,Dimension(),Dimension()));
            }
            Texture2DArray Assemble(int w,int h,string key)
            {
                int count=files.Count(p=>p.width==w && p.height==h);
                var array=new Texture2DArray(w,h,count,TextureFormat.RGBA32,true,false){
                    name=key,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,anisoLevel=1};
                int slice=0;
                foreach(var tile in files)
                {
                    if(tile.width!=w || tile.height!=h)continue;
                    var png=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
                    try
                    {
                        if(!ImageConversion.LoadImage(png,File.ReadAllBytes(tile.path)) || png.width!=w || png.height!=h)
                            throw new InvalidDataException(tile.path);
                        array.SetPixels32(png.GetPixels32(),slice,0);
                    }
                    finally{Object.DestroyImmediate(png);}
                    inlays[tile.name]=h==w?slice:-1-slice;
                    slice++;
                }
                array.Apply(true,false);
                return Write(Rods+key+".asset",array);
            }
            var paint=new Material(Get<Shader>("Assets/Resources/Look/Cane.shader")){
                name="Goldsmith",enableInstancing=true};
            paint.SetTexture("_Paint",Assemble(128,128,"Inlay"));
            paint.SetTexture("_Grain",Assemble(64,512,"Heartwood"));
            if(inlays.Count!=files.Count)throw new InvalidDataException("Размер текстуры посоха");
            goldsmith=Write(Rods+"Goldsmith.mat",paint);
        }

        static void StampStaves(GameObject copy)
        {
            var list=copy.GetComponentsInChildren<MeshFilter>(true);
            var fixedParts=list.Where(o=>o.name==copy.name+".Geo" || o.name==copy.name+".Haft").ToArray();
            if(fixedParts.Length!=2)throw new InvalidDataException("Древко и навершие "+copy.name);
            StampPieces(fixedParts);
            foreach(var part in list)
                if(part && !fixedParts.Contains(part))StampPieces(new[]{part});
        }

        static void StampPieces(MeshFilter[] group)
        {
            var main=group[0];
            var parts=new List<Material>{goldsmith};
            var faces=new List<List<int>>{new()};
            var positions=new List<Vector3>();var normals=new List<Vector3>();
            var labels=new List<Vector4>();var dyes=new List<Vector2>();var polishes=new List<Color32>();
            foreach(var part in group)
            {
                var old=part.sharedMesh;
                var r=part.GetComponent<MeshRenderer>();
                var slots=r.sharedMaterials;
                if(old.subMeshCount!=slots.Length)throw new InvalidDataException(old.name);
                stampBefore+=slots.Length;
                var point=old.vertices;var normal=old.normals;var uv=old.uv;var dye=old.uv2;
                var keep=main.transform.worldToLocalMatrix*part.transform.localToWorldMatrix;
                var frame=keep.inverse.transpose;
                var remap=new Dictionary<(int slot,int index),int>();
                for(int s=0;s<slots.Length;s++)
                {
                    var mat=slots[s];
                    int dest=0;
                    bool opaque=inlays.TryGetValue(mat.name,out var slice);
                    Color32 surface=default;
                    float glow=0;
                    if(opaque)
                    {
                        surface=(Color32)new Color(mat.GetFloat("_Metallic"),mat.GetFloat("_Smoothness"),
                            mat.GetFloat("_Nap"),mat.GetFloat("_Vivid"));
                        glow=mat.GetColor("_EmissionColor").r;
                    }
                    else
                    {
                        if(mat.renderQueue<=2500)throw new InvalidDataException(part.name+" "+mat.name);
                        dest=parts.IndexOf(mat);
                        if(dest<0){dest=parts.Count;parts.Add(mat);faces.Add(new());}
                    }
                    var target=faces[dest];
                    foreach(int i in old.GetTriangles(s))
                    {
                        if(!remap.TryGetValue((s,i),out int id))
                        {
                            id=positions.Count;remap.Add((s,i),id);
                            positions.Add(keep.MultiplyPoint3x4(point[i]));
                            normals.Add(frame.MultiplyVector(normal[i]).normalized);
                            labels.Add(new Vector4(uv[i].x,uv[i].y,slice,glow));
                            dyes.Add(dye.Length==point.Length?dye[i]:Vector2.right);
                            polishes.Add(surface);
                        }
                        target.Add(id);
                    }
                }
                // Only the temporary instance changes. All pivots and the source FBX stay intact.
                if(part!=main){Object.DestroyImmediate(r);Object.DestroyImmediate(part);}
            }
            if(faces[0].Count==0){parts.RemoveAt(0);faces.RemoveAt(0);}
            var mesh=new Mesh{name=main.name,
                indexFormat=positions.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetColors(polishes);
            mesh.SetUVs(0,labels);mesh.SetUVs(1,dyes);mesh.subMeshCount=parts.Count;
            for(int i=0;i<parts.Count;i++)mesh.SetTriangles(faces[i],i,false);
            mesh.RecalculateBounds();
            main.sharedMesh=Write(Rods+main.name+".asset",mesh);
            main.GetComponent<MeshRenderer>().sharedMaterials=parts.ToArray();
            stampAfter+=parts.Count;
        }
    }
}
