using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abyss.Editor
{
    // One draw per visible staff. Texture array slices preserve independently tiled Blender UVs.
    [ScriptedImporter(4,"staffmesh")]
    public sealed class StaffMesh : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            const string shader="Assets/Resources/Fire/Staff.shader";
            context.DependsOnArtifact(shader);
            string key=Path.GetFileNameWithoutExtension(context.assetPath);
            using var filestream=File.OpenRead(context.assetPath);
            using var input=new BinaryReader(new GZipStream(filestream,CompressionMode.Decompress));
            if(input.ReadUInt32()!=0x31465453)throw new InvalidDataException(key);
            int count=input.ReadInt32(),n=input.ReadInt32(),slices=input.ReadInt32();
            const string coating="Assets/Art/Textures/Canes/FireSurfaces.json";
            context.DependsOnSourceAsset(coating);
            var trim=JObject.Parse(File.ReadAllText(coating))[key]?.ToObject<string[]>();
            if(trim==null || trim.Length!=slices)throw new InvalidDataException(key+" покрытия");
            var alloy=new Color32[slices];
            var emission=new float[slices];
            for(int i=0;i<slices;i++)
            {
                string name=trim[i];
                bool plate=name is "Gold" or "Brass" or "Bronze" or "Steel" or "SteelEdge" or "Shade" or "RubyEdge";
                bool gem=name.StartsWith("Gem") || name.StartsWith("Rim") || name=="Glint";
                emission[i]=gem?(name.StartsWith("Rim")?1.03f:name=="GemDeep"?.24f:.65f):0;
                alloy[i]=(Color32)new Color((plate?.56f:gem?.14f:.028f)*.75f,
                    plate?.51f:gem?.65f:.25f,name.StartsWith("Hide")?.43f:.037f,0);
            }
            var root=new GameObject(key);
            Vector3 V3()=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            foreach(string part in new[]{".Core",".Bowl",".Cast"})
            {
                var socket=new GameObject(key+part).transform;
                socket.SetParent(root.transform,false);socket.localPosition=V3();
            }
            // Tools/ExportFire.py offsets all Motion3 meshes to this grip before writing STF1.
            var grip=new GameObject(key+".Grip").transform;
            grip.SetParent(root.transform,false);
            grip.localPosition=Vector3.up*.264f;
            var verts=new Vector3[count];var normals=new Vector3[count];
            var uv=new List<Vector4>(count);
            var colours=new Color32[count];
            for(int i=0;i<count;i++)
            {
                verts[i]=V3();normals[i]=V3();
                var tile=new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                int slot=(int)tile.z;
                colours[i]=alloy[slot];
                tile.w=emission[slot];
                uv.Add(tile);
            }
            var faces=new int[n];
            for(int i=0;i<n;i++)faces[i]=input.ReadInt32();
            var mesh=new Mesh{name=key,indexFormat=count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.vertices=verts;mesh.normals=normals;mesh.SetUVs(0,uv);mesh.colors32=colours;mesh.triangles=faces;
            mesh.RecalculateBounds();
            var atlas=new Texture2DArray(128,512,slices,TextureFormat.RGBA32,true,false){
                name=key+" Albedo",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear,anisoLevel=2};
            for(int i=0;i<slices;i++)atlas.SetPixelData(input.ReadBytes(128*512*4),0,i);
            atlas.Apply(true,false);
            var material=new Material(AssetDatabase.LoadAssetAtPath<Shader>(shader)){name=key+" Surface"};
            material.SetTexture("_Paint",atlas);
            root.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial=material;
            context.AddObjectToAsset("palette",atlas);
            context.AddObjectToAsset("surface",material);
            context.AddObjectToAsset("mesh",mesh);
            context.AddObjectToAsset("staff",root);
            context.SetMainObject(root);
        }
    }
}
