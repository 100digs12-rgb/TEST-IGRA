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

        // Clerestory glazed in the same blue glass as the roof. Built into the room mesh.
        public void Clerestory(Cell c,int side,float center,int seed)
        {
            void Part(string key,float x,float y,float inset,float w,float h,float depth)
                =>Box(key,c.Rim(side,center+x,y,inset),new V(w,h,depth),side*90,.66f);
            Part("Soot",0,4.27f,.045f,3.54f,1.98f,.078f);
            for(int i=-1;i<=1;i++)
            {
                float x=i*1.1f;
                Part("Twilight",x,4.27f,.094f,1.02f,1.73f,.028f);
                Part("Rafter",x,4.27f,.125f,.054f,1.79f,.067f);
                for(int sign=-1;sign<=1;sign+=2)
                    Part("Rafter",x,4.27f+sign*.29f,.119f,1.06f,.057f,.079f);
                if((seed+i)%3==0)
                {
                    Part("Oxide",x,3.74f,.182f,1.14f,.297f,.069f);
                    Part("Rust",x,4.01f,.174f,1.12f,.181f,.064f);
                }
            }
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*1.1f;
                Part("Patina",x,4.27f,.132f,.096f,1.89f,.163f);
                Part("Rust",x,3.13f,.176f,.08f,.52f,.245f);
            }
            Part("Oxide",0,5.24f,.157f,3.69f,.175f,.32f);
            Part("Glaze",0,3.33f,.203f,3.71f,.132f,.41f);
            Part("Rust",0,3.17f,.249f,3.62f,.093f,.122f);
            Part("Patina",0,2.994f,.219f,3.62f,.154f,.145f);
        }

        // Same deck height, post spacing and material family as the modular iron stairs.
        public void Landing(Block b)
        {
            void Piece(string material,float x,float y,float z,float w,float h,float d)
                =>Box(material,b.Bottom+new V(x,y,z).Turn(b.angle),new V(w,h,d),b.angle,.75f);
            float span=b.size.x,top=b.size.y;
            Piece("Rafter",0,top-.175f,0,span,.29f,b.size.z);
            for(int panel=0;panel<5;panel++)
                Piece("Oxide",(panel-2)*span/5,top-.03f,0,span/5-.008f,.06f,b.size.z);
            for(int side=-1;side<=1;side+=2)
            {
                float edge=side*(b.size.z*.5f-.034f);
                Piece("Rust",0,top-.09f,edge,span,.085f,.115f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float x=sign*(span*.5f-.32f),z=edge*.88f;
                    Piece("Rafter",x,top*.45f,z,.21f,top*.9f,.22f);
                    Piece("Rust",x,.11f,z,.37f,.22f,.39f);
                    Piece("Oxide",x,top-.39f,z,.34f,.19f,.32f);
                }
            }
        }

        public Mesh Finish(ArtBank art,Transform parent)
        {
            var mesh=new Mesh{name="Кладка и каркас"};
            var palette=new List<Material>();
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            var neutral=new Vector2[vertices.Count];
            mesh.SetUVs(1,neutral);mesh.SetUVs(2,neutral);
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
