using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        static Shader innShader;
        static Texture3D neighbours;
        static readonly List<Material> parquet=new();

        static void SetInn()
        {
            parquet.Clear();
            innShader=Get<Shader>("Assets/Resources/Look/Inn.shader");
            // Four brass lamps nearest to each half-metre cube. Only the indices
            // are stored here. Flame intensities and the view vector stay dynamic.
            var entries=JObject.Parse(File.ReadAllText("Assets/Resources/Data/Lanterns.json"))["sconces"];
            var at=entries.Select(l=>new Vector3((float)l["at"][0],(float)l["at"][1],(float)l["at"][2])).ToArray();
            if(at.Length>32 || at.Length<4)throw new InvalidDataException("Число ламп трактира");
            const int w=44,h=20,d=52;
            var grid=new Texture3D(w,h,d,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
                UnityEngine.Experimental.Rendering.TextureCreationFlags.None){
                name="Lantern atlas",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var cells=new Color32[w*h*d];
            var distances=new float[4];
            var indices=new byte[4];
            for(int z=0,j=0;z<d;z++)
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++,j++)
            {
                var p=new Vector3(x*.5f-10.75f,y*.5f-4.75f,z*.5f-6.75f);
                for(int k=0;k<4;k++)distances[k]=float.PositiveInfinity;
                for(int i=0;i<at.Length;i++)
                {
                    float q=(at[i]-p).sqrMagnitude;
                    // Upper and lower flames do not bleed through the ceiling.
                    if(p.y>-.15f != at[i].y>0 && !(p.z < -4 && p.x < -.27f && p.x > -8))q+=32;
                    if(q>=distances[3])continue;
                    int slot=3;
                    for(;slot>0 && q<distances[slot-1];slot--)
                    {
                        indices[slot]=indices[slot-1];distances[slot]=distances[slot-1];
                    }
                    indices[slot]=(byte)i;distances[slot]=q;
                }
                cells[j]=new Color32(indices[0],indices[1],indices[2],indices[3]);
            }
            grid.SetPixelData(cells,0);
            grid.Apply(false,false);
            neighbours=Write(Output+"Sconces.asset",grid);
        }
        static void DyeInn(Material m,string key)
        {
            m.shader=innShader;
            m.SetTexture("_Neighbours",neighbours);
            m.SetFloat("_Slate",key is "InnAshlar" or "InnMortar" or "InnGrout" or "InnBasalt" or "InnPaver" or "InnArch"?1:0);
            m.SetFloat("_Glass",key=="InnPane"?1:0);
            m.SetFloat("_Keystone",key=="InnArch"?1:0);
            m.SetFloat("_Parquet",key is "InnBoard" or "InnSeat" or "InnWax" or "InnTread" or "InnBasalt" or "InnPaver" or "InnArch"?1:0);
            m.SetFloat("_Wool",key=="rug"?1:0);
        }
        static void DressRug(GameObject obj)
        {
            var rugs=new Dictionary<string,Material>();
            Material Cover(Material original)
            {
                if(rugs.TryGetValue(original.name,out var known))return known;
                if(original.renderQueue>2500)return original;
                var m=new Material(original){name="Rug."+original.name};
                DyeInn(m,"rug");
                var keep=Write(Output+"Materials/"+m.name+".mat",m);
                parquet.Add(keep);
                return rugs[original.name]=keep;
            }
            foreach(var r in obj.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials=r.sharedMaterials.Select(Cover).ToArray();
        }

        // Orthographic raster of real furniture. The two storeys use separate
        // channels. The nearest dressings cast a smaller, darker contact mark.
        const int W=1000,H=1250;
        static void BakeFloors(GameObject[] models)
        {
            var layout=JObject.Parse(File.ReadAllText("Assets/Resources/Data/Layout.json"));
            var top=new float[W*H];var bottom=new float[W*H];
            foreach(var zone in ((JObject)layout["zones"]).Properties())
            {
                string key=zone.Name;
                if(key is "Carpet" or "Small" or "Large" or "Relics" or "Pot" or "Lift")continue;
                var p=zone.Value;
                float floor=(float)p[2];
                var parent=models.First(m=>m.name==key).transform;
                var placement=Matrix4x4.TRS(new Vector3((float)p[0],floor,(float)p[1]),Quaternion.Euler(0,180-(float)p[3],0),
                    parent.localScale)*parent.worldToLocalMatrix;
                foreach(var mf in parent.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(!mf.sharedMesh)continue;
                    var m=placement*mf.transform.localToWorldMatrix;
                    Project(m,mf.sharedMesh,floor,floor<0?bottom:top);
                }
            }
            // These fixed structural elements belong to a floor themselves.
            foreach(var key in new[]{"Hall","Vault","Stairs"})
            {
                var tr=models.First(o=>o.name==key).transform;
                var placement=Matrix4x4.TRS(Vector3.zero,Quaternion.Euler(0,180,0),tr.localScale)*tr.worldToLocalMatrix;
                foreach(var mf in tr.GetComponentsInChildren<MeshFilter>(true))
                {
                    if(mf.name.Contains(".Flags.") || mf.name.Contains(".Floor.") || !mf.sharedMesh)continue;
                    var m=placement*mf.transform.localToWorldMatrix;
                    if(key!="Vault")Project(m,mf.sharedMesh,0,top);
                    if(key!="Hall")Project(m,mf.sharedMesh,-4.4f,bottom);
                }
            }
            Feather(top);Feather(bottom);
            var tex=new Texture2D(W,H,TextureFormat.RG16,true,true){
                name="Floor shadows",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            var bytes=new byte[W*H*2];
            int pixels=0;
            for(int j=0;j<W*H;j++)
            {
                bytes[j*2]=(byte)RoundToInt(Clamp01(top[j])*255);
                bytes[j*2+1]=(byte)RoundToInt(Clamp01(bottom[j])*255);
                if(top[j]+bottom[j]>.12f)pixels++;
            }
            tex.SetPixelData(bytes,0);tex.Apply(true,false);
            var baked=Write(Output+"Footprints.asset",tex);
            foreach(var m in palette.Values.Concat(parquet))
                if(m.shader==innShader){m.SetTexture("_Footprints",baked);EditorUtility.SetDirty(m);}
            Debug.Log($"ABYSS contact shadows {pixels} texels at 2 cm, two storeys");
        }
        static void Project(Matrix4x4 m,Mesh shape,float y,float[] field,
            int width=W,int height=H,float density=50,float x=10,float z=7,float falloff=3.46f)
        {
            var points=shape.vertices;
            for(int k=0;k<points.Length;k++)
            {
                var v=m.MultiplyPoint3x4(points[k]);
                points[k]=new Vector3((v.x+x)*density,v.y-y,(v.z+z)*density);
            }
            var triangles=shape.triangles;
            for(int k=0;k<triangles.Length;k+=3)
            {
                var a=points[triangles[k]];var b=points[triangles[k+1]];var c=points[triangles[k+2]];
                if(Min(a.y,Min(b.y,c.y))>.88f || Max(a.y,Max(b.y,c.y))<-.012f)continue;
                int left=Max(0,FloorToInt(Min(a.x,Min(b.x,c.x)))),right=Min(width-1,CeilToInt(Max(a.x,Max(b.x,c.x))));
                int low=Max(0,FloorToInt(Min(a.z,Min(b.z,c.z)))),high=Min(height-1,CeilToInt(Max(a.z,Max(b.z,c.z))));
                var u=b-a;var v=c-a;
                float det=u.x*v.z-u.z*v.x;
                if(Abs(det)<.001f)continue;
                float inv=1/det;
                for(int iz=low;iz<=high;iz++)
                for(int ix=left;ix<=right;ix++)
                {
                    float dx=ix+.5f-a.x,dz=iz+.5f-a.z;
                    float s=(dx*v.z-dz*v.x)*inv,t=(dz*u.x-dx*u.z)*inv;
                    if(s<0 || t<0 || s+t>1)continue;
                    float d=a.y+s*u.y+t*v.y;
                    if(d<-.013f || d>.88f)continue;
                    int index=iz*width+ix;
                    field[index]=Max(field[index],1/(1+falloff*Max(d,0)));
                }
            }
        }
        static void Feather(float[] field,int width=W,int height=H,float radiusScale=1)
        {
            var blurred=(float[])field.Clone();var tmp=new float[width*height];
            for(int j=0;j<4;j++)
            {
                int radius=Max(1,RoundToInt(radiusScale*(j==0?2:j==1?4:j==2?9:17)));
                for(int i=0;i<height;i++)Sweep(blurred,tmp,i*width,1,width,radius);
                for(int i=0;i<width;i++)Sweep(tmp,blurred,i,width,height,radius);
                float weight=j==0?.33f:j==1?.26f:j==2?.27f:.32f;
                for(int i=0;i<field.Length;i++)field[i]=(j==0?.12f:1)*field[i]+weight*blurred[i];
            }
        }
        static void Sweep(float[] src,float[] dest,int start,int stride,int len,int r)
        {
            float sum=0;
            for(int i=-r;i<len;i++)
            {
                if(i+r<len)sum+=src[start+(i+r)*stride];
                if(i-r-1>=0)sum-=src[start+(i-r-1)*stride];
                if(i>=0)dest[start+i*stride]=sum/(2*r+1);
            }
        }
    }
}
