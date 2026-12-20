#if ABYSS_QA
using System;
using UnityEngine;
using UnityEngine.Profiling;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        const int RoutesForMemory=12;
        bool measuringRide;
        int capturedStops;
        double rideStart,ridePeak,loadEnd;

        void AtStop()
        {
            long managed=GC.GetTotalMemory(false),native=Profiler.GetTotalAllocatedMemoryLong(),
                reserved=Profiler.GetTotalReservedMemoryLong();
            var objects=Resources.FindObjectsOfTypeAll<GameObject>();
            int materials=Resources.FindObjectsOfTypeAll<Material>().Length,meshes=Resources.FindObjectsOfTypeAll<Mesh>().Length;
            int textures=Resources.FindObjectsOfTypeAll<Texture2D>().Length,clips=Resources.FindObjectsOfTypeAll<AudioClip>().Length;
            int scene=0;
            foreach(var go in objects)if(go.scene.IsValid())scene++;
            Debug.Log(FormattableString.Invariant($"ABYSS TRIPS {Sim.Run.trips} {(Sim.Away?"Field":"Home")} allocated={native} managed={managed} reserved={reserved} material={materials} mesh={meshes} texture={textures} clips={clips} scene={scene} all={objects.Length} maxRideFrame={ridePeak:F1} sceneMs={loadEnd:F1}"));
        }
        void CrossingTest()
        {
            if(IsMenu){if(frame==15)NewQA(1,604522);return;}
            if(Sim.Lift.stage!=Passage.Ground)return;
            if(measuringRide){frame=0;measuringRide=false;return;}
            if(frame==1)
            {
                if(Sim.Away)Warp(Sim.Plan.Start.p,180);
                else Warp(new V(.45f,0,-1.81f),0);
            }
            if(frame==78)
            {
                AtStop();
                if(Sim.Run.trips>=RoutesForMemory && !Sim.Away)
                {
                    Require(Sim.Run.level==RoutesForMemory+1 && capturedStops==2*RoutesForMemory,"Все поездки");
                    Done();return;
                }
            }
            if(frame==92)
            {
                // Isolate loads and unloads from combat and reward variance. The full route is a separate suite.
                if(Sim.Away){Isolate();Sim.Raid.powered=true;}
                SkipLift();
                Require(Sim.Lift.stage==Passage.Travel,"Поездка "+Sim.Lift.stage);
                rideStart=Now;ridePeak=loadEnd=0;measuringRide=true;
                capturedStops++;
            }
        }
        void CrossingInterval()
        {
            if(!measuringRide)return;
            if(loadEnd<=0 && Ready)loadEnd=(Now-rideStart)*1000;
            // Do not attribute the time jump used to trigger the trip to the actual scene loader.
            if(Now-rideStart>interval*.001+.001)ridePeak=Math.Max(ridePeak,interval);
        }
    }
}
#endif
