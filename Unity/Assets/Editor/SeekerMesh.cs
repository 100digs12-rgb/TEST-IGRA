using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        // The separate imported FBX is always kept. Only the derived prefab may be consolidated.
        static void CombineSeeker(GameObject obj)
        {
            if (Arg("-releaseTag","")=="baseline") return;
            var pieces=obj.GetComponentsInChildren<Renderer>(true);
            var parts=pieces.Where(r=>r is SkinnedMeshRenderer sk && sk.sharedMesh.blendShapeCount>0).ToArray();
            var group=pieces.Except(parts).ToArray();
            var positions=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();var relief=new List<Vector2>();
            var weights=new List<BoneWeight>();
            var bones=new List<Transform>();
            var bindings=new List<Matrix4x4>();
            var submesh=new Dictionary<Material,List<int>>();
            int Index(Transform bone,Matrix4x4 bind)
            {
                for(int i=0;i<bones.Count;i++)
                {
                    if (bones[i]!=bone)continue;
                    bool match=true;
                    for(int j=0;j<16;j++)if(Mathf.Abs(bindings[i][j]-bind[j])>.000001f){match=false;break;}
                    if(match)return i;
                }
                bones.Add(bone);
                bindings.Add(bind);
                return bones.Count-1;
            }
            foreach (var r in group)
            {
                var sk=r as SkinnedMeshRenderer;
                var mesh=sk?sk.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;
                var tr=obj.transform.worldToLocalMatrix*r.localToWorldMatrix;
                int offset=positions.Count;
                var p=mesh.vertices;var n=mesh.normals;var tex=mesh.uv;var dye=mesh.uv2;
                var w=mesh.boneWeights;
                // The exported actor is posed. The original bind transforms differ from that pose.
                var bind=mesh.bindposes;
                var remap=sk ? sk.bones.Select((b,i)=>Index(b,bind[i]*tr.inverse)).ToArray()
                    :new[]{Index(r.transform.parent,r.transform.parent.worldToLocalMatrix*obj.transform.localToWorldMatrix)};
                int Bone(int source) => source>=0 && source<remap.Length ? remap[source] : remap[0];
                for(int v=0;v<p.Length;v++)
                {
                    positions.Add(tr.MultiplyPoint3x4(p[v]));
                    normals.Add(tr.MultiplyVector(n[v]).normalized);
                    uv.Add(tex.Length>v?tex[v]:Vector2.zero);
                    relief.Add(dye.Length>v?dye[v]:Vector2.zero);
                    var weight=w.Length>v?w[v]:new BoneWeight{weight0=1};
                    weight.boneIndex0=Bone(weight.boneIndex0);weight.boneIndex1=Bone(weight.boneIndex1);
                    weight.boneIndex2=Bone(weight.boneIndex2);weight.boneIndex3=Bone(weight.boneIndex3);
                    weights.Add(weight);
                }
                var list=r.sharedMaterials;
                for(int i=0;i<mesh.subMeshCount;i++)
                {
                    var mat=list[i];
                    if(!submesh.TryGetValue(mat,out var tris)) submesh[mat]=tris=new List<int>();
                    foreach(int j in mesh.GetTriangles(i)) tris.Add(offset+j);
                }
            }
            var body=new Mesh{name="Refit3",indexFormat=IndexFormat.UInt32};
            body.SetVertices(positions);body.SetNormals(normals);body.SetUVs(0,uv);body.SetUVs(1,relief);body.boneWeights=weights.ToArray();
            body.bindposes=bindings.ToArray();
            body.subMeshCount=submesh.Count;
            int k=0;
            foreach(var pair in submesh) body.SetTriangles(pair.Value,k++,false);
            body.RecalculateBounds();body.RecalculateTangents();
            body=Write(Output+"SeekerMesh.asset",body);
            var merged=new GameObject("Refit3").AddComponent<SkinnedMeshRenderer>();
            merged.transform.SetParent(obj.transform,false);merged.bones=bones.ToArray();
            merged.sharedMaterials=submesh.Keys.ToArray();merged.sharedMesh=body;
            merged.localBounds=new Bounds(Vector3.up, new Vector3(3.2f,2.7f,3.2f));
            CheckMerge(obj,group,merged);
            foreach(var r in group)
            {
                if(r.transform.childCount==0 && !bones.Contains(r.transform)) Object.DestroyImmediate(r.gameObject);
                else Object.DestroyImmediate(r);
            }
            Debug.Log($"ABYSS Seeker {group.Length} renderers merged into {body.subMeshCount} sections, {parts.Length} facial elements retained, {bones.Count} bones");
        }

        static void CheckMerge(GameObject root,Renderer[] source,SkinnedMeshRenderer combined)
        {
            var original=root.GetComponentsInChildren<Transform>().Select(t=>(t,t.localPosition,t.localRotation,t.localScale)).ToList();
            var bake=new Mesh();var target=new Mesh();
            float worst=0;
            string where="";
            foreach(var name in new[]{"Idle","Run","Jump","Carry","Sit"})
            {
                var clip=AssetDatabase.LoadAllAssetsAtPath(Art+"Animations/Seeker_"+name+".fbx")
                    .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
                clip.SampleAnimation(root,clip.length*.53f);
                combined.BakeMesh(target);
                Vector3[] now=target.vertices;
                int offset=0;
                foreach(var renderer in source)
                {
                    Vector3[] before;
                    if(renderer is SkinnedMeshRenderer sk){sk.BakeMesh(bake);before=bake.vertices;}
                    else before=renderer.GetComponent<MeshFilter>().sharedMesh.vertices;
                    Matrix4x4 tr=combined.transform.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
                    foreach(var v in before)
                    {
                        float delta=Vector3.Distance(tr.MultiplyPoint3x4(v),now[offset++]);
                        if(delta>worst){worst=delta;where=name+" "+renderer.name;}
                    }
                }
                if(offset!=now.Length) throw new InvalidDataException("Потеряны вершины Искателя");
            }
            foreach(var (t,p,q,s) in original){t.localPosition=p;t.localRotation=q;t.localScale=s;}
            Object.DestroyImmediate(bake);Object.DestroyImmediate(target);
            Debug.Log($"ABYSS merge drift {worst:F7} m at {where}");
            if(!(worst<.003f))throw new InvalidDataException("Смещение сетки "+where+" "+worst);
        }
    }
}
