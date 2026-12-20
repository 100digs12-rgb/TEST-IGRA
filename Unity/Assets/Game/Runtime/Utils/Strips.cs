#if ABYSS_QA
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Abyss
{
    public sealed partial class GameApp
    {
        Strips strips;
        // Full-speed motion checks. Read only the test camera at reduced resolution,
        // never the desktop. File encoding and writes happen off the game thread.
        sealed class Strips
        {
            readonly string folder;
            readonly int rate;
            readonly List<double> frames=new List<double>();
            readonly List<Task> writes=new List<Task>();
            RenderTexture preview;
            double prior,next;
            int sent,received,skipped,failed;
            bool finished;
            public Strips(string folder,int rate)
            {
                this.folder=folder;
                this.rate=Math.Clamp(rate,2,24);
            }
            public void Observe(RenderTexture source,double t,int chapter,int part,float age)
            {
                if(finished || sent>=1400)return;
                if(!preview)
                {
                    preview=new RenderTexture(512,Mathf.RoundToInt(source.height*512f/source.width),0,RenderTextureFormat.ARGB32);
                    preview.Create();
                    next=t;
                }
                if(prior>0 && chapter>0)frames.Add((t-prior)*1000);
                prior=t;
                if(t<next)return;
                next=Math.Max(next+1d/rate,t+.25/rate);
                for(int i=writes.Count-1;i>=0;i--)
                {
                    if(!writes[i].IsCompleted)continue;
                    if(writes[i].IsFaulted)failed++;
                    writes.RemoveAt(i);
                }
                if(writes.Count+sent-received>=6){skipped++;return;}
                int width=preview.width,height=preview.height;
                string path=Path.Combine(folder,$"c{chapter:00}p{part:00}-{sent++:0000}-{age*1000:00000}ms.jpg");
                var old=RenderTexture.active;
                Graphics.Blit(source,preview);
                RenderTexture.active=old;
                AsyncGPUReadback.Request(preview,0,TextureFormat.RGBA32,request=>{
                    received++;
                    if(request.hasError){failed++;return;}
                    byte[] data=request.GetData<byte>().ToArray();
                    writes.Add(Task.Run(()=>{
                        var jpg=ImageConversion.EncodeArrayToJPG(data,GraphicsFormat.R8G8B8A8_UNorm,(uint)width,(uint)height,0,91);
                        File.WriteAllBytes(path,jpg);
                    }));
                });
            }
            public void Finish()
            {
                if(finished)return;
                finished=true;
                AsyncGPUReadback.WaitAllRequests();
                Task.WaitAll(writes.ToArray());
                if(preview)preview.Release();
                frames.Sort();
                if(sent==0 || failed>0 || received<sent || frames.Count==0)
                    Debug.LogError($"ABYSS STRIPS failed {failed} events, frames {received}/{sent}");
                else Debug.Log(FormattableString.Invariant($"ABYSS STRIPS {received} images {skipped} skipped | {frames.Count} frames median={frames[frames.Count/2]:F2}ms p95={frames[(int)(frames.Count*.95)]:F2}ms"));
            }
        }
    }
}
#endif
