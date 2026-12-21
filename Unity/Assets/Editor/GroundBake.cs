using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Abyss.Editor
{
    public static partial class Delivery
    {
        static void BakeGround(GameObject obj)
        {
            var skin=obj.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if(!skin)throw new InvalidDataException("Нет скелета "+obj.name);
            var mesh=skin.sharedMesh;
            var raw=mesh.vertices;
            var pose=mesh.bindposes;
            var weights=mesh.boneWeights;
            var bones=skin.bones;
            var cloud=new List<Vector3>[bones.Length];
            for(int j=0;j<bones.Length;j++)cloud[j]=new List<Vector3>();
            for(int j=0;j<raw.Length;j++)
            {
                if(weights[j].weight0<.999f)
                {
                    // The rabbit ears, trunk and chest edges have a two-joint
                    // fabric transition. Their true positions are convex blends
                    // of these two points. Feet and hands stay rigid.
                    int neighbour=weights[j].boneIndex1;
                    if(!(obj.name is "Bear" or "Hare" or "Elephant") ||
                        weights[j].weight0+weights[j].weight1<.999f)
                        throw new InvalidDataException("Смешанные веса "+obj.name);
                    cloud[neighbour].Add(pose[neighbour].MultiplyPoint3x4(raw[j]));
                }
                int bone=weights[j].boneIndex0;
                cloud[bone].Add(pose[bone].MultiplyPoint3x4(raw[j]));
            }
            var directions=new List<Vector3>();
            int side=obj.name=="Mouse"?6:3;
            for(int x=-side;x<=side;x++)for(int y=-side;y<=side;y++)for(int z=-side;z<=side;z++)
                if(Mathf.Max(Mathf.Max(Mathf.Abs(x),Mathf.Abs(y)),Mathf.Abs(z))==side)
                    directions.Add(new Vector3(x,y,z));
            var sections=new List<GroundPoints.Section>();
            for(int j=0;j<cloud.Length;j++)
            {
                if(cloud[j].Count==0)continue;
                var extreme=new HashSet<Vector3>();
                var group=cloud[j].Distinct().ToArray();
                foreach(var axis in directions)
                {
                    float best=float.NegativeInfinity;
                    Vector3 candidate=Vector3.zero;
                    foreach(var v in group)
                    {
                        float d=Vector3.Dot(axis,v);
                        if(d>best){best=d;candidate=v;}
                    }
                    extreme.Add(candidate);
                }
                sections.Add(new GroundPoints.Section{anchor=bones[j],points=extreme.ToArray()});
            }
            obj.AddComponent<GroundPoints>().sections=sections.ToArray();
            Debug.Log($"ABYSS floor {obj.name} {sections.Count} sections {sections.Sum(a=>a.points.Length)} of {raw.Length} points");
        }
    }
}
