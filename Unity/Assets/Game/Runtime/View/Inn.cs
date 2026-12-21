using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly Vector4[] wax=new Vector4[32];
        readonly List<(Light lamp,float power,int index)> tapers=new();
        static readonly int flamesID=Shader.PropertyToID("_InnFlames");
        static readonly int finishID=Shader.PropertyToID("_InnFinish");
        float nextShadowPick;
        static Vector3 PositionOf(JToken at)=>new Vector3((float)at[0],(float)at[1],(float)at[2]);

        // Positions shared with the authored FBX. Faint wall lamps illuminate
        // their own stone via the neighbour table, no second ceiling fill.
        void Illuminate()
        {
            tapers.Clear();
            int j=0;
            var settings=JObject.Parse(art.Table("Lanterns"));
            foreach(var record in settings["sconces"])
            {
                var glass=PositionOf(record["at"]);
                wax[j]=new Vector4(glass.x,glass.y,glass.z,1);
                if(record["aim"]!=null)
                {
                    var aim=(PositionOf(record["aim"])-glass).normalized;
                    float drop=(float)record["scale"]*.298f+.066f;
                    var bulb=glass+drop*aim;
                    var l=Lamp(room.transform,bulb,"ffae5d",(float)record["power"]*inn.lampGain,(float)settings["radius_m"]);
                    l.name="Lamp."+(string)record["tag"];
                    l.type=LightType.Spot;
                    l.transform.rotation=Quaternion.LookRotation(aim,Vector3.forward);
                    l.spotAngle=(float)record["angle"];
                    l.innerSpotAngle=l.spotAngle*.47f;
                    l.shadowNearPlane=.084f;
                    lights.Add(l);
                    tapers.Add((l,l.intensity,j));
                }
                j++;
            }
            var cfg=JObject.Parse(art.Table("Lighting"));
            foreach(var row in cfg["points"])
            {
                string key=(string)row[0];
                if(key is not ("Fire" or "Brew"))continue;
                bool main=key=="Fire";
                var at=new Vector3((float)row[1],(float)row[3],(float)row[2]);
                float power=Pow((float)row[4],.61f)*(main?.226f:.133f);
                var l=Lamp(room.transform,at,(string)row[5],power,main?5.83f:2.48f);
                l.name=key;
                // The coal bed lights the soffit of the arch as well as the rug.
                // Keep one unfocused source here. The lanterns supply shadow maps.
                lights.Add(l);
                tapers.Add((l,power,main?-1:-2));
            }
            nextShadowPick=0;
            Shader.SetGlobalVectorArray(flamesID,wax);
            Shader.SetGlobalVector(finishID,new Vector4((float)settings["bounce"]*inn.bounceGain,(float)settings["reflect"],0,0));
        }

        static float Glow(float clock,float offset)
        {
            float t=clock+offset*2.56631f;
            return .51f*Sin(t*2.531f+offset)+.32f*Sin(t*5.84f)+.17f*Sin(t*11.83f-offset);
        }
        void InnFrame(float dt)
        {
            grading.Shafts(lights,.065f,app.Config.lighting,dt);
            for(int j=0;j<wax.Length;j++)wax[j].w=1+.068f*Glow(elapsed,j);
            Shader.SetGlobalVectorArray(flamesID,wax);
            foreach(var flame in tapers)
            {
                int i=flame.index;
                float gain=i>=0?wax[i].w:1+(i==-1?.169f:.079f)*Glow(elapsed*1.72f,i);
                flame.lamp.intensity=flame.power*gain;
            }
            if(elapsed>=nextShadowPick)
            {
                SelectLamps(eye.transform.position);
                nextShadowPick=elapsed+.093f;
            }
            FadeShadows(dt);
        }
    }
}
