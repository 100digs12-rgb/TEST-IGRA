using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Newtonsoft.Json;
using Abyss.Core;
using Object=UnityEngine.Object;

namespace Abyss.Editor
{
    // Bake from the same imported meshes (and rotations) used for a loose weapon.
    // The server can load the resulting contacts with no graphics or Unity dependency.
    static class StaffContacts
    {
        const string FileName="Assets/Resources/Data/StaffContacts.json";
        const float tolerance=.006f;
        const int tipLimit=47;
        struct PlaneSample
        {
            public Vector3 n,tip;
            public float distance;
        }
        static IEnumerable<Vector3> Directions()
        {
            // Closely spaced directions around horizontal capture wide heads and low collars.
            yield return Vector3.up;
            yield return Vector3.down;
            for(int i=0;i<32;i++)
            {
                var outwards=Quaternion.Euler(0,11.25f*i,0)*Vector3.forward;
                foreach(float t in new[]{-3,-1.3f,-.58f,-.27f,-.17f,-.09f,-.045f,0,.045f,.09f,.17f,.27f,.58f,1.3f,3})
                    yield return (outwards+Vector3.up*t).normalized;
            }
        }
        static List<Vector3> Points(GameObject obj)
        {
            var points=new HashSet<Vector3>();
            foreach(var filter in obj.GetComponentsInChildren<MeshFilter>())
            {
                if(!filter.TryGetComponent<Renderer>(out var renderer)||!renderer.enabled)continue;
                var m=filter.transform.localToWorldMatrix;
                foreach(var p in filter.sharedMesh.vertices)points.Add(m.MultiplyPoint3x4(p));
            }
            return points.ToList();
        }
        static PlaneSample[] Supports(List<Vector3> points)
        {
            var result=new List<PlaneSample>();
            foreach(var d in Directions())
            {
                var sample=new PlaneSample{n=d,distance=float.NegativeInfinity};
                foreach(var p in points)
                {
                    float depth=Vector3.Dot(p,d);
                    if(depth>sample.distance){sample.distance=depth;sample.tip=p;}
                }
                result.Add(sample);
            }
            return result.ToArray();
        }
        static Vector4 Fit(PlaneSample[] planes,Vector3 tip,float r)
        {
            // Push a trial sphere below each support plane. Use the largest radius
            // that still matches the sampled point along its normal.
            var p=tip;
            for(int pass=0;pass<4;pass++)
            foreach(var plane in planes)
            {
                float overlap=Vector3.Dot(plane.n,p)+r-plane.distance;
                if(overlap>0)p-=plane.n*overlap;
            }
            return new Vector4(p.x,p.y,p.z,r);
        }
        static float Depth(Vector4 ball,Vector3 n)=>ball.x*n.x+ball.y*n.y+ball.z*n.z+ball.w;
        static float[] Model(GameObject obj,bool fire,out float gap)
        {
            var planes=Supports(Points(obj));
            var balls=new List<Vector4>();
            float foot=-planes[1].distance,head=fire?.79f:.7467f;
            if(foot>-.5f||foot<-.8f||planes[0].distance<.8f)throw new InvalidDataException(obj.name);
            // Maintain continuous contact along the shaft, even between narrow stairs.
            float baseR=fire?.048f:.044f;
            balls.Add(new Vector4(0,foot+baseR,0,baseR));
            int n=(int)Math.Ceiling((head-foot-baseR)/.083f);
            for(int i=1;i<=n;i++)balls.Add(new Vector4(0,Mathf.Lerp(foot+baseR,head,(float)i/n),0,.041f));
            balls.Add(Fit(planes,Vector3.up*head,.077f));
            gap=0;
            for(int i=0;i<=tipLimit;i++)
            {
                int worst=-1;
                gap=0;
                for(int j=0;j<planes.Length;j++)
                {
                    var p=planes[j];float top=float.NegativeInfinity;
                    foreach(var b in balls)top=Mathf.Max(top,Depth(b,p.n));
                    if(p.distance-top>gap){gap=p.distance-top;worst=j;}
                }
                if(gap<=tolerance||i==tipLimit)break;
                var target=planes[worst];
                float r=.065f;
                Vector4 ball;
                do
                {
                    ball=Fit(planes,target.tip,r);
                    if(target.distance-Depth(ball,target.n)<.003f)break;
                    r*=.68f;
                }while(r>.007f);
                if(target.distance-Depth(ball,target.n)>.004f)
                {
                    // A point on a very sharp ice or metal spike can be further away
                    // than the smallest fully inscribed ball. Use a rounded 5 mm tip.
                    var p=target.tip-.002f*target.n;
                    ball=new Vector4(p.x,p.y,p.z,.005f);
                }
                balls.Add(ball);
            }
            return balls.SelectMany(b=>new[]{b.x,b.y,b.z,b.w}).Select(x=>(float)Math.Round(x,5)).ToArray();
        }
        // The circular gem is convex on both sides. Sample the contact of the
        // small flat striker and the flat anvil face in the gem's own 24 mm radius, not
        // the wider wings or the general-purpose support hull for loose items.
        static float[] ToolContacts(GameObject obj)
        {
            var pts=Points(obj);
            var core=obj.Part(obj.name+".Core");
            if(!core)throw new InvalidDataException("Нет центра кристалла "+obj.name);
            Vector3 center=core.position;
            float face=float.MinValue,back=float.MinValue;
            foreach(var p in pts)
            {
                float dx=p.x-center.x,dy=p.y-center.y;
                if(dx*dx+dy*dy>.024f*.024f)continue;
                face=Mathf.Max(face,-p.z);
                back=Mathf.Max(back,p.z);
            }
            if(Mathf.Abs(center.x)>.0005f || face<.04f || face>.089f || back<.04f || back>.089f)
                throw new InvalidDataException("Кристалл вне оправы "+obj.name);
            // The last 32 mm of flat steel lie beyond the centre of the gem.
            // Check even the lowest side branches against that working edge.
            float yaw=-4f*Mathf.Deg2Rad;
            foreach(var p in pts)
            {
                float x=(p.y-center.y)*Mathf.Cos(yaw)-p.x*Mathf.Sin(yaw);
                if(x>-.974f && x<.032f && p.z>back+.0002f)
                    throw new InvalidDataException("Посох задевает плоскость наковальни "+obj.name);
            }
            // Equalise height at the two natural supports when the whole
            // weapon is lying face up on the recycling platform.
            float a=-.21f,b=.21f;
            for(int j=0;j<20;j++)
            {
                float slope=(a+b)*.5f,heel=float.MinValue,head=float.MinValue;
                foreach(var p in pts)
                {
                    float d=p.z-p.y*slope;
                    if(p.y<.264f)heel=Mathf.Max(heel,d);else head=Mathf.Max(head,d);
                }
                if(heel<head)a=slope;else b=slope;
            }
            float tilt=Mathf.Atan((a+b)*.5f);
            float sn=Mathf.Sin(tilt),cs=Mathf.Cos(tilt);
            float lo=float.MaxValue,hi=float.MinValue,zlo=lo,zhi=hi,ylo=lo,yhi=hi;
            foreach(var p in pts)
            {
                float x=p.y*cs+p.z*sn,y=p.y*sn-p.z*cs;
                lo=Mathf.Min(lo,x);hi=Mathf.Max(hi,x);
                ylo=Mathf.Min(ylo,y);yhi=Mathf.Max(yhi,y);
                zlo=Mathf.Min(zlo,-p.x);zhi=Mathf.Max(zhi,-p.x);
            }
            if(hi-lo>2.54f || zhi-zlo>.89f || yhi-ylo>.49f)
                throw new InvalidDataException("Оружие не входит в пресс "+obj.name);
            return new[]{center.y,face,back,tilt,-(hi+lo)*.5f,-ylo,-(zhi+zlo)*.5f,yhi-ylo,hi-lo,zhi-zlo}
                .Select(x=>(float)Math.Round(x,6)).ToArray();
        }
        public static void Bake(ArtBank art)
        {
            var profiles=new List<float[]>();
            var seats=new List<float[]>();
            var stamps=new Delivery.Imprints();
            art.Initialise();
            float maxGap=0;
            for(int i=-1;i<20;i++)
            {
                var it=new Item{kind=Kind.Staff,weapon=new WeaponInstance{school=(School)(i/4),rarity=i%4}};
                var obj=art.Place(ItemView.Key(it),null,Vector3.zero,it.weapon.FireStaff?0:180);
                try
                {
                    var data=Model(obj,it.weapon.FireStaff,out float gap);
                    if(data.Length>4*Rules.MaxStaffSupports)
                        throw new InvalidDataException(obj.name+" exceeds the support budget");
                    profiles.Add(data);
                    var support=ToolContacts(obj);
                    stamps.Add(i+1,obj,new ToolFit(support));
                    seats.Add(support);
                    maxGap=Mathf.Max(maxGap,gap);
                    if(gap>.009f)Debug.LogWarning($"ABYSS contact {obj.name} gap={gap:F4} m");
                }
                finally{Object.DestroyImmediate(obj);}
            }
            var json="[\n"+string.Join(",\n",profiles.Select(x=>"  "+JsonConvert.SerializeObject(x)))+"\n]\n";
            if(!File.Exists(FileName)||File.ReadAllText(FileName)!=json)
            {
                File.WriteAllText(FileName,json);
                AssetDatabase.ImportAsset(FileName,ImportAssetOptions.ForceSynchronousImport);
            }
            stamps.Save();
            const string toolFile="Assets/Resources/Data/ToolContacts.json";
            string toolJson="[\n"+string.Join(",\n",seats.Select(x=>"  "+JsonConvert.SerializeObject(x)))+"\n]\n";
            if(!File.Exists(toolFile)||File.ReadAllText(toolFile)!=toolJson)
            {
                File.WriteAllText(toolFile,toolJson);
                AssetDatabase.ImportAsset(toolFile,ImportAssetOptions.ForceSynchronousImport);
            }
            Debug.Log($"ABYSS contact bake {profiles.Count} staves, worst sample {maxGap:F5} m");
        }
    }
}
