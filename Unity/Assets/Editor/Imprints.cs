using UnityEngine;
using static UnityEngine.Mathf;
using Abyss.Core;
namespace Abyss.Editor
{
    public static partial class Delivery
    {
        // Same rasteriser as the room surfaces, sampled at one centimetre.
        // Red is a weapon resting on its two supports, green is a horizontal
        // one resting only on its gem. Guard room around each slot for mipmaps.
        internal sealed class Imprints
        {
            const int w=320,h=128,columns=4,rows=6;
            readonly byte[] pixels=new byte[w*h*columns*rows*2];
            readonly float[] coverage=new float[w*h];
            public void Add(int slot,GameObject staff,ToolFit fit)
            {
                var up=Quaternion.LookRotation(Vector3.down,Vector3.right);
                var rigid=staff.GetComponentsInChildren<MeshFilter>();
                for(int pass=0;pass<2;pass++)
                {
                    System.Array.Clear(coverage,0,coverage.Length);
                    var turn=Quaternion.AngleAxis(pass==0?fit.Pitch*Rad2Deg:0,Vector3.forward)*up;
                    var at=new Vector3(fit.Mid,pass==0?fit.Foot:fit.Back,fit.Side);
                    var project=Matrix4x4.TRS(at,turn,Vector3.one);
                    foreach(var f in rigid)
                    {
                        if(!f.TryGetComponent<Renderer>(out var r) || !r.enabled)continue;
                        Project(project*f.transform.localToWorldMatrix,f.sharedMesh,0,coverage,w,h,100,1.6f,.64f,8.681f);
                    }
                    Feather(coverage,w,h,.84f);
                    for(int j=0;j<h;j++)
                    for(int i=0;i<w;i++)
                    {
                        int k=(slot/columns*h+j)*columns*w+slot%columns*w+i;
                        pixels[k*2+pass]=(byte)RoundToInt(Clamp01(1.153f*coverage[j*w+i])*255);
                    }
                }
            }
            public void Save()
            {
                var map=new Texture2D(w*columns,h*rows,TextureFormat.RG16,true,true){
                    name="Imprints",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                map.SetPixelData(pixels,0);map.Apply(true,false);
                Write("Assets/Resources/Look/Imprints.asset",map);
            }
        }
    }
}
