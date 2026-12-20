using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Abyss.Core;

namespace Abyss
{
    // Размер UV повторяет плотность росписи в coats.py. Стыки листов совпадают
    // на соседних секциях стены, даже когда проём разрезает её на три части.
    internal sealed class HallMesh
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly Dictionary<string,List<int>> faces=new Dictionary<string,List<int>>();
        public void Box(string key, V middle,V size,int angle=0,float density=72f/384f)
        {
            if(!faces.TryGetValue(key,out var triangles))faces[key]=triangles=new List<int>();
            var yaw=Quaternion.Euler(0,angle,0);
            var x=yaw*Vector3.right;var y=Vector3.up;var z=yaw*Vector3.forward;
            var center=middle.U();
            void Side(Vector3 dir,Vector3 u,Vector3 v,float depth,float width,float height)
            {
                var c=center+dir*(depth*.5f);
                var a=u*(width*.5f);var b=v*(height*.5f);
                int start=vertices.Count;
                vertices.Add(c-a-b);vertices.Add(c+a-b);vertices.Add(c+a+b);vertices.Add(c-a+b);
                for(int i=start;i<start+4;i++)
                {
                    normals.Add(dir);
                    uv.Add(new Vector2(Vector3.Dot(vertices[i],u),Vector3.Dot(vertices[i],v))*density);
                }
                triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
                triangles.Add(start+2);triangles.Add(start+3);triangles.Add(start);
            }
            Side(z,x,y,size.z,size.x,size.y);Side(-z,-x,y,size.z,size.x,size.y);
            Side(x,-z,y,size.x,size.z,size.y);Side(-x,z,y,size.x,size.z,size.y);
            Side(y,x,-z,size.y,size.x,size.z);Side(-y,x,z,size.y,size.x,size.z);
        }

        public Mesh Finish(ArtBank art,Transform parent)
        {
            var mesh=new Mesh{name="Кладка и каркас"};
            var palette=new List<Material>();
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.subMeshCount=faces.Count;
            foreach(var pair in faces)
            {
                mesh.SetTriangles(pair.Value,palette.Count,false);
                palette.Add(art.Mat("Base."+pair.Key));
            }
            mesh.RecalculateBounds();mesh.RecalculateTangents();
            var model=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            model.transform.SetParent(parent,false);
            model.GetComponent<MeshFilter>().sharedMesh=mesh;
            model.GetComponent<MeshRenderer>().sharedMaterials=palette.ToArray();
            return mesh;
        }
    }
}
