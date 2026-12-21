using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Abyss
{
    // One instance per actor for animation, one shared skin mesh for all actors.
    sealed class ExpressionInk
    {
        readonly Renderer face;
        readonly int slot;
        readonly MaterialPropertyBlock block=new();
        static readonly int Expression=Shader.PropertyToID("_Expression");
        public ExpressionInk(Renderer face,int slot){this.face=face;this.slot=slot;}
        public void Set(float voice,float pain,float laugh,float yawn,float roundness)
        {
            block.SetFloat("_Roundness",roundness);
            block.SetVector(Expression,new Vector4(voice,pain,laugh,yawn));
            face.SetPropertyBlock(block,slot);
        }
    }

    public sealed partial class WorldView
    {
        Mesh inkFace;
        Material inkSmile;
        internal ExpressionInk DrawSmile(SkinnedMeshRenderer[] original)
        {
            var face=Array.Find(original,r=>r.name=="Face");
            if(!face)return null;
            var materials=face.sharedMaterials;
            int smile=Array.FindIndex(materials,m=>m.name=="Smile");
            if(smile<0)return null;
            if(!inkFace)
            {
                int skin=Array.FindIndex(materials,m=>m.name=="Complexion");
                var shader=Resources.Load<Shader>("Look/Smile");
                if(!shader || skin<0 || !(inkFace=RestoreCheeks(face.sharedMesh,skin,smile)))
                {
                    Debug.LogError("Не найден контур щёк Refit3");
                    return null;
                }
                inkSmile=new Material(shader){name="Рисованная улыбка"};
            }
            materials[smile]=inkSmile;
            face.sharedMesh=inkFace;face.sharedMaterials=materials;
            foreach(var r in original)
                if(r.name.StartsWith("Upper tooth") || r.name.StartsWith("Lower tooth") || r.name=="Tongue")
                    r.forceRenderingOff=true;
            return new ExpressionInk(face,smile);
        }

        // Wide affects all seven oral rings and nothing else in Refit3. Remove them
        // down to the original 10 x 4 opening in the cranium grid (expression.py).
        // Restore continuous cheek sections, including the original complexion UVs.
        internal static Mesh RestoreCheeks(Mesh source,int skin,int smile)
        {
            var v=source.vertices;
            var uv=source.uv;
            var weights=source.boneWeights;
            var delta=new Vector3[v.Length];
            int wide=-1;
            for(int i=0;i<source.blendShapeCount;i++)
                if(source.GetBlendShapeName(i).EndsWith("Wide"))wide=i;
            if(wide<0)return null;
            source.GetBlendShapeFrameVertices(wide,0,delta,null,null);
            var border=new Dictionary<Vector3,int>();
            var spare=new Queue<int>();
            for(int i=0;i<v.Length;i++)if(delta[i].sqrMagnitude>0)spare.Enqueue(i);
            var parts=new List<int>[source.subMeshCount];
            for(int k=0;k<parts.Length;k++)
            {
                var old=source.GetTriangles(k);
                var kept=parts[k]=new List<int>(old.Length);
                if(k==smile)continue;
                for(int i=0;i<old.Length;i+=3)
                {
                    int a=old[i],b=old[i+1],c=old[i+2];
                    if(delta[a].sqrMagnitude+delta[b].sqrMagnitude+delta[c].sqrMagnitude==0)
                    {kept.Add(a);kept.Add(b);kept.Add(c);}
                    else if(k==skin)
                        for(int j=i;j<i+3;j++)
                            if(delta[old[j]].sqrMagnitude==0)border[v[old[j]]]=old[j];
                }
            }
            if(border.Count!=28 || spare.Count<27)
            {
                Debug.LogError($"Refit3: периметр {border.Count}, вершины {spare.Count}");
                return null;
            }
            var rim=new List<int>(border.Values);
            rim.Sort((a,b)=>Mathf.Abs(v[a].z-v[b].z)>.00001f?v[b].z.CompareTo(v[a].z):v[a].x.CompareTo(v[b].x));
            var grid=new int[5,11];
            var paint=new Vector2[v.Length];
            float[] front={60,60.3f,59.7f,59.72f,57.6f};
            const float units=252;
            int index=0;
            for(int row=0;row<5;row++)
            {
                int left=rim[index],right=rim[index+(row==0 || row==4?10:1)];
                for(int col=0;col<=10;col++)
                {
                    int id;
                    if(row==0 || row==4 || col==0 || col==10)id=rim[index++];
                    else
                    {
                        id=spare.Dequeue();
                        float t=v[grid[0,col]].x/v[grid[0,10]].x;
                        float d=Mathf.Lerp(-front[row]/units,(v[left].y+v[right].y)*.5f,t*t);
                        v[id]=new Vector3(Mathf.Lerp(v[left].x,v[right].x,.5f+.5f*t),d,v[left].z);
                    }
                    grid[row,col]=id;
                    weights[id]=weights[left];
                    // Blender's right/down coordinates. No discontinuity between atlas rows.
                    var xy=paint[id]=new Vector2(-v[id].x*units,482-v[id].z*units);
                    uv[id]=new Vector2((xy.x+50)/100,(6.015f+.97f*(142-xy.y)/105)/8);
                }
            }
            for(int row=0;row<4;row++)
            for(int col=0;col<10;col++)
            {
                int a=grid[row,col],b=grid[row+1,col],c=grid[row,col+1],d=grid[row+1,col+1];
                parts[smile].AddRange(new[]{a,b,c,b,d,c});
            }
            parts[skin].AddRange(parts[smile]);
            var mesh=Object.Instantiate(source);
            mesh.name="Искатель • цельное лицо";
            mesh.ClearBlendShapes();
            mesh.vertices=v;mesh.uv=uv;mesh.uv2=paint;mesh.boneWeights=weights;
            for(int k=0;k<parts.Length;k++)mesh.SetTriangles(parts[k],k,false);
            var normals=source.normals;
            // Blend normals across the duplicated vertices at the material seams.
            for(int j=0;j<v.Length;j++)
            {
                if(!border.ContainsKey(v[j]) && paint[j].sqrMagnitude==0)continue;
                float y=482-v[j].z*units;
                float slope=Mathf.Lerp(.022f,.033f,Mathf.InverseLerp(118,134,y));
                normals[j]=new Vector3(v[j].x*units*slope,-1,-Mathf.SmoothStep(0,.39f,(y-125)/11)).normalized;
            }
            mesh.normals=normals;
            // Only the eyelids should deform this surface. Oral motion is drawn on it.
            var dn=new Vector3[v.Length];
            for(int j=0;j<source.blendShapeCount;j++)
            {
                string key=source.GetBlendShapeName(j);
                if(!key.Contains("Blink") && !key.EndsWith("Squint"))continue;
                source.GetBlendShapeFrameVertices(j,0,delta,dn,null);
                for(int k=0;k<v.Length;k++)
                    if(paint[k].sqrMagnitude>0 || border.ContainsKey(v[k]))delta[k]=dn[k]=Vector3.zero;
                mesh.AddBlendShapeFrame(key,source.GetBlendShapeFrameWeight(j,0),delta,dn,null);
            }
            return mesh;
        }
        void ReleaseSmile()
        {
            if(inkFace)Object.Destroy(inkFace);
            if(inkSmile)Object.Destroy(inkSmile);
            if(terminal)Object.Destroy(terminal);
        }
    }
}
