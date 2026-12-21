#if ABYSS_QA
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;
using Abyss.Core;
using Stopwatch=System.Diagnostics.Stopwatch;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    // One fixed 1/60 s of world motion per frame for paired comparisons. Timing always uses
    // real elapsed wall time. No capture, logging or CSV work inside the measured interval.
    public sealed partial class GameApp
    {
        const int Warm=96,Measured=480;
        readonly long[] ticks=new long[8],bytes=new long[8];
        readonly double[,] frameTimes=new double[Measured,9];
        readonly long[,] allocations=new long[Measured,7];
        int collections;
        long memoryAtStart;
        partial void SampleFrame(int boundary,ref float dt)
        {
            if(suite=="showcase" && boundary==0)dt=1f/ReelFPS;
            // Keep close-ups on consecutive action frames even when saving an
            // uncompressed 1080p buffer takes longer than the gesture itself.
            if(boundary==0 && suite is "sun" or "canes" or "grips" or "stations" or "observer" or "smith" or "press")dt=1f/Config.fpsLimit;
            if(suite!="bench")return;
            if(boundary==0)dt=1f/60;
            ticks[boundary]=Stopwatch.GetTimestamp();
            // Mono in Windows players reports 0 for GetAllocatedBytesForCurrentThread.
            // Heap growth is an estimate across threads. Exclude dips due to collections.
            bytes[boundary]=Profiler.GetMonoUsedSizeLong();
        }
        bool TestView(string label)
        {
            if(frame<=Warm)
            {
                if(frame==Warm)
                {
                    Stage.ResetDetail();
                    memoryAtStart=Profiler.GetTotalAllocatedMemoryLong();
                    collections=GC.CollectionCount(0);
                }
                return false;
            }
            int k=frame-Warm-1;
            if(k<Measured)
            {
                frameTimes[k,0]=interval;
                for(int j=0;j<7;j++)
                {
                    frameTimes[k,j+1]=(ticks[j+1]-ticks[j])*1000d/Stopwatch.Frequency;
                    allocations[k,j]=Math.Max(0,bytes[j+1]-bytes[j]);
                }
                frameTimes[k,8]=Math.Max(0,interval-(ticks[7]-ticks[0])*1000d/Stopwatch.Frequency);
                return false;
            }
            int collected=GC.CollectionCount(0)-collections;
            long allocated=Profiler.GetTotalAllocatedMemoryLong(),managed=Profiler.GetMonoUsedSizeLong();
            var data=new StringBuilder("frame\twall\tinput\tlogic\tstage\tsound\thud\tcanvas\tdraw\tother\tinputB\tlogicB\tstageB\tsoundB\thudB\tcanvasB\tdrawB\n");
            double[] span=new double[Measured];
            long total=0;
            for(int i=0;i<Measured;i++)
            {
                span[i]=frameTimes[i,0];
                data.Append(i+1);
                for(int j=0;j<9;j++)data.Append('\t').Append(frameTimes[i,j].ToString("F4",CultureInfo.InvariantCulture));
                for(int j=0;j<7;j++){data.Append('\t').Append(allocations[i,j]);total+=allocations[i,j];}
                data.Append('\n');
            }
            File.WriteAllText(Path.Combine(output,label+".tsv"),data.ToString());
            Stage.ReportDetail(label,Measured);
            Array.Sort(span);
            Debug.Log(FormattableString.Invariant($"ABYSS BENCH {label} n={Measured} fps={1000/span.Average():F2} p50={span[Measured/2]:F2} p95={span[(int)(Measured*.95)]:F2} p99={span[(int)(Measured*.99)]:F2} max={span[^1]:F2} gt33={span.Count(t=>t>33.333)} gt50={span.Count(t=>t>50)} mem={memoryAtStart>>20}/{allocated>>20}/{managed>>20} heapB={total/Measured} gc={collected}"));
            Shot(label);
            return true;
        }

        void ObserveBase()
        {
            if(frame==1)
            {
                Angle(chapter==1);
                if(chapter==1)Warp(new V(.45f,0,-1.81f),0);
                else
                {
                    Warp(new V(-.055f,Rules.layout.lower,7.58f),0);
                    Me.record.bag=new InventoryState();
                    var item=Sim.Run.New(Kind.Staff,3,School.Poison);item.weapon.level=30;
                    Me.Bag.Add(item,5);Me.record.charge=1;
                }
            }
            if(chapter==1)
            {
                float a=(frame-Warm)*Mathf.PI*2/Measured;
                injected.yaw=99*Mathf.Sin(a);
                injected.pitch=3.1f+7*Mathf.Sin(a*2);
                if(TestView("Tavern"))Next();
            }
            else
            {
                AimAt(World.enemies[0].Center);
                injected.held=Buttons.Fire;
                if(frame==Warm+105)injected.down=Buttons.Use;
                if(TestView("Practice"))
                {
                    injected.held=0;
                    // Enter the arena with a level 1 rare staff so the fight outlasts the sample.
                    Me.record.bag=new InventoryState();
                    Me.Bag.Add(Sim.Run.New(Kind.Staff,1,School.Poison),5);
                    Next();
                }
            }
        }
        void RaiseGroup()
        {
            for(int i=1;i<10;i++)
            {
                var player=Sim.Join(new Profile{id="party"+i,alias="Факел "+i});
                player.Warp(Sim.Layout.Berth(i+1),180);
            }
            Sim.Run.level=20;
        }
        void LiveCrew()
        {
            V center=Sim.Plan.Start.p;
            var squad=World.players;
            int k=0;
            foreach(var p in squad)
            {
                p.record.hp=10000;
                p.record.upgrades[1]=990;
                if(p==Me){Warp(center+V.Forward*5.16f,180,-6);continue;}
                p.Warp(center+V.Right*((k%5-2)*1.59f+.24f)+V.Forward*(3.28f-1.08f*(k/5)),180);
                k++;
            }
            k=0;
            foreach(var e in World.enemies)
            {
                e.p=center+V.Right*((k%8-3.5f)*1.27f)+V.Forward*(-5.82f+1.14f*(k/8));
                e.facing=V.Forward;e.Start(Mind.Chase);
                e.reconsider=0;e.target=Me.Id;
                k++;
            }
            Require(k==50 && World.Online()==10,"Число участников стресс-теста");
        }

        void Benchmark()
        {
            if(chapter==0)
            {
                if(frame==Warm)Debug.Log(FormattableString.Invariant($"ABYSS BENCH START {reviewTarget.width}x{reviewTarget.height} tier={Config.quality} limit={Application.targetFrameRate} vsync={QualitySettings.vSyncCount} scale={Config.scale:F2}"));
                if(TestView("Title")){NewQA(1,9174);Next();}
                return;
            }
            if(chapter<=2){ObserveBase();return;}
            if(chapter==3 || chapter==10)
            {
                if(frame<32 || Me.Busy)return;
                Angle();
                if(chapter==10)RaiseGroup();
                SkipLift();
                Require(Sim.Away && Sim.Lift.stage==Passage.Travel,"Отправление");
                foreach(var q in World.players)
                    if(q.Id!=LocalId)Sim.ReportLoaded(q.Id,World.levelSerial,1);
                Next();return;
            }
            if(chapter==4 || chapter==11)
            {
                if(!Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
                if(chapter==4)Isolate();
                Next();return;
            }
            if(chapter==9)
            {
                if(frame==20){NewQA(10,9174);Next();}
                return;
            }
            var plan=Sim.Plan;
            if(chapter==5 || chapter==6)
            {
                bool stacks=chapter==6;
                if(frame==1)
                {
                    if(stacks)Warp(plan.Stacks.p,plan.ToyLook.Heading+180,0);
                    else Warp(plan.Start.p+V.Forward*1.72f,180,-5);
                }
                float t=(frame-Warm)/(float)Measured;
                injected.yaw=(stacks?plan.ToyLook.Heading+180:180)+360*t;
                injected.pitch=4.32f+9.16f*Mathf.Sin(2*Mathf.PI*t);
                if(TestView(stacks?"Piles":"Entrance"))Next();
                return;
            }
            V axis=V.Look(plan.frame*90);
            if(chapter==7)
            {
                if(frame==1)
                {
                    Warp(plan.toy.WithY(0)+plan.ToyLook*1.41f,0);AimAt(plan.toy.WithY(.37f));
                    injected.down=Buttons.Interact;
                }
                if(frame==12)
                {
                    Require(Me.Held?.kind==Kind.Toy,"Игрушка");
                    Warp(plan.pedestal-axis*1.77f,0);AimAt(plan.pedestal+V.Up*1.17f);
                }
                if(frame==19)injected.down=Buttons.Interact;
                if(frame==76)
                {
                    Require(Sim.Beast!=null,"Пробуждение");
                    Me.record.hp=1000;Me.record.upgrades[1]=90;
                    Warp(plan.Arena.p-axis*5.25f+axis.Turn(90)*3.1f,0);
                    AimAt(Sim.Beast.Head);
                    Next();
                }
                return;
            }
            if(chapter==8)
            {
                var e=Sim.Beast;
                AimAt(e.Exposed?e.Chest:e.Head);injected.held=Buttons.Fire;
                V polar=(Me.p-plan.Arena.p).Flat;
                var strafe=(polar.Unit.Turn(90)+polar.Unit*(5.2f-polar.Length)).Turn(-injected.yaw).Unit;
                injected.strafe=strafe.x;injected.forward=strafe.z;
                if(TestView("Fight"))
                {
                    Require(Me.Alive && e.Alive && Me.dealt>0,$"Бой {Me.Alive} {e.Alive} {Me.dealt}");
                    active=false;ToTitle();Next();
                }
                return;
            }
            if(chapter==12)
            {
                if(frame==1)LiveCrew();
                for(int i=1;i<10;i++)
                {
                    var q=World.players[i];
                    Sim.Command(q.Id,new Intent{yaw=180+Mathf.Sin((frame+15*i)*.029f)*27,pitch=-6,held=Buttons.Fire});
                }
                injected.yaw=180+Mathf.Sin(.021f*frame)*31;
                injected.held=Buttons.Fire;
                if(TestView("Crowd"))Done();
            }
        }
    }

    public sealed partial class WorldView
    {
        readonly long[] probe=new long[6];
        readonly long[] duration=new long[6];
        bool showDetail;
        public void ResetDetail(){showDetail=true;Array.Clear(duration,0,duration.Length);}
        partial void Detail(int label,bool begin)
        {
            if(!showDetail)return;
            if(begin)probe[label]=Stopwatch.GetTimestamp();
            else duration[label]+=Stopwatch.GetTimestamp()-probe[label];
        }
        public void ReportDetail(string name,int frames)
        {
            showDetail=false;
            var totals=duration.Select(v=>v*1000d/Stopwatch.Frequency/(frames+1)).ToArray();
            int skins=0,all=0,skinParts=0,geoParts=0;
            long tri=0,skinTri=0;
            foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if(!r.enabled || !r.isVisible)continue;
                var m=r is SkinnedMeshRenderer x?x.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;
                if(!m)continue;
                int count=0;
                for(int i=0;i<m.subMeshCount;i++)count+=(int)m.GetIndexCount(i)/3;
                all++;geoParts+=m.subMeshCount;tri+=count;
                if(r is SkinnedMeshRenderer){skins++;skinParts+=m.subMeshCount;skinTri+=count;}
            }
            Debug.Log(FormattableString.Invariant($"ABYSS DETAIL {name} home={totals[0]:F3} eye={totals[1]:F3} effectsAndFactory={totals[2]:F3} clip={totals[3]:F3} ik={totals[4]:F3} enemy={totals[5]:F3} renderers={all}/{skins} parts={geoParts}/{skinParts} tris={tri}/{skinTri}"));
        }
    }
}
#endif
