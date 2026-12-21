using System;
using System.Collections.Generic;
using System.Linq;
using Abyss.Core;
using NUnit.Framework;
using UnityEngine;

namespace Abyss.Tests
{
    [TestFixture]
    public sealed class FactoryTests
    {
        Rules rules;
        [OneTimeSetUp]
        public void SetUp()
        {
            rules=Rules.Load(key=>Resources.Load<TextAsset>("Data/"+key).text);
        }

        // Each batch uses a distinct, reproducible sequence of 100 random map seeds.
        [TestCase(141),TestCase(2718),TestCase(31415),TestCase(81)]
        [TestCase(1123),TestCase(134),TestCase(287),TestCase(343)]
        [TestCase(114),TestCase(2048),TestCase(2037),TestCase(53)]
        public void EvacuationRemainsReachableThroughCollapse(int sequence)
        {
            var seeds=new System.Random(sequence);
            var team=new List<PlayerState>();var drops=new List<Drop>();var monsters=new List<Enemy>();
            var path=new List<V>();var variants=new HashSet<int>();
            for(int batch=0;batch<100;batch++)
            {
                int seed=seeds.Next();
                var f=Architect.Generate(rules,seed,out var space);
                Assert.That(f.fallback,Is.False,"Запасная планировка при зерне "+seed);
                Assert.That(f.cells.Length,Is.EqualTo(16));
                Assert.That(f.Start.Degree(),Is.GreaterThanOrEqualTo(2));
                Assert.That(f.Connected(),Is.True,"Разрыв при создании "+seed);
                variants.Add(f.beast);
                var routes=new Walkways(space,f,rules.layout);
                Assert.That(routes.Covers(f),Is.True,"Нет пути к цели "+seed);
                foreach(var room in f.cells)
                {
                    bool found=routes.Find(room.p,rules.layout.Cabin,path);
                    if(!found || path.Count==0 || V.Distance(path.Last(),rules.layout.Cabin)>1)
                        Assert.Fail("Нет обратного пути из "+room.p+" при зерне "+seed);
                }
                int fallen=0;
                for(int j=0;j<f.links.Length && fallen<rules.test.collapseCount;j++)
                {
                    if(!f.CanCollapse(j,team,drops,monsters))continue;
                    f.links[j].blocked=true;fallen++;
                    Assert.That(f.Connected(),Is.True,"Разрыв при обвале "+seed);
                }
                Assert.That(fallen,Is.EqualTo(rules.test.collapseCount));
            }
            Assert.That(variants.Count,Is.EqualTo(3));
        }

        [TestCase(3),TestCase(4),TestCase(5),TestCase(6)]
        public void GalleriesHaveTwoWayTravelAndAccessibleLoot(int side)
        {
            bool upstairs=false;
            for(int seed=1;seed<=20;seed++)
            {
                var plan=Architect.Generate(rules,seed,out var space,side);
                Assert.That(plan.side,Is.EqualTo(side));
                Assert.That(plan.cells.Count(c=>c.hall==Hall.Gallery),Is.EqualTo(GalleryLayout.Count(side)));
                var bridge=plan.cells.Single(plan.ThroughGallery);
                var s=bridge.ClosedSide(bridge.design);
                var passage=new Walkways(space,plan,rules.layout);
                Assert.That(passage.Covers(plan),Is.True,"Патруль до размещения добычи "+seed);
                Assert.That(passage.Project(bridge.Rim(s,0,Architect.DeckHeight,GalleryLayout.Inset),.4f,out _),
                    Is.True,"Проход через будку мастера "+seed);
                var a=bridge.Rim(s,-8,0,GalleryLayout.Inset);
                var b=bridge.Rim(s,8,0,GalleryLayout.Inset);
                Assert.That(V.Distance(space.Slide(a,b-a,2.55f,.56f),b),Is.LessThan(.05f));
                Assert.That(V.Distance(space.Slide(b,a-b,2.55f,.56f),a),Is.LessThan(.05f));
                Assert.That(plan.cells.Count(plan.SortingGallery),Is.EqualTo(side>3?1:0));
                if(side>3)
                {
                    var store=plan.cells.Single(plan.SortingGallery);
                    int wall=store.ClosedSide(store.design);
                    V Top(int k)=>store.Rim(wall,k*GalleryLayout.Aisle,Architect.DeckHeight,GalleryLayout.Inset);
                    V Foot(int k)=>store.Rim(wall,k*GalleryLayout.Aisle,0,GalleryLayout.Inset+
                        GalleryLayout.Width*.5f+GalleryLayout.ShortRun+.67f);
                    var path=new[]{Foot(-1),Top(-1),Top(1),Foot(1),Top(1),Top(-1),Foot(-1)};
                    for(int i=1;i<path.Length;i++)
                    {
                        var reached=space.Slide(path[i-1],path[i]-path[i-1],2.55f,.56f);
                        Assert.That(V.Distance(reached,path[i]),Is.LessThan(.05f),"Поворот на складе "+seed+" / "+i);
                        Assert.That(passage.Project(path[i],.699f,out _),Is.True);
                    }
                }
                var raid=new ExpeditionState{plan=plan,dice=new Dice(seed)};
                Assert.That(Loot.Furnish(raid,space,rules.factory,5),Is.True);
                Assert.That(raid.boxes.Count,Is.EqualTo(5));
                foreach(var box in raid.boxes.Where(t=>t.p.y>0))
                {
                    upstairs=true;
                    Assert.That(box.p.y,Is.EqualTo(Architect.DeckHeight));
                    var nav=new Walkways(space,plan,rules.layout);
                    Assert.That(nav.Covers(plan),Is.True,"Патруль после размещения сундука "+seed);
                    Assert.That(nav.Project(box.p+box.Front*1.35f,.655f,out _),Is.True);
                }
            }
            Assert.That(upstairs,Is.True);
        }

        [Test]
        public void ResetOnlyRemovesEnemiesCreatedByTheTestPanel()
        {
            var sim=new Simulation(rules,true);
            sim.New("Повтор боя",1,194,new Profile{id="tester"});
            var p=sim.Players[0];
            sim.Test(Trial.Ride);
            for(int i=0;i<200 && sim.Lift.stage!=Passage.Ground;i++)
            {
                if(sim.Lift.Riding)sim.ReportLoaded(p.Id,sim.state.levelSerial,1);
                sim.Advance(.1);
            }
            Assert.That(sim.Away && sim.Lift.stage==Passage.Ground,Is.True);
            int population=sim.state.enemies.Count;
            var floor=sim.Plan;
            var held=p.Held;
            for(int variant=0;variant<3;variant++)
            {
                sim.Test(Trial.Boss,variant);
                Assert.That(sim.Beast?.variant,Is.EqualTo(variant));
                p.record.charge=0;
                sim.Test(Trial.ResetCombat);
                Assert.That(sim.Power,Is.False);
                Assert.That(sim.Beast,Is.Null);
                Assert.That(sim.Plan,Is.SameAs(floor));
                Assert.That(p.Held,Is.SameAs(held));
                Assert.That(p.record.charge,Is.EqualTo(1));
                Assert.That(sim.state.enemies.Count,Is.EqualTo(population));
            }
            sim.Raid.powered=true;
            sim.Test(Trial.ResetCombat);
            Assert.That(sim.Power,Is.True);
        }

        [Test]
        public void VoiceShapeTracksFrequenciesAndSilence()
        {
            float[] Tone(int hz)=>Enumerable.Range(0,Speech.Samples)
                .Select(i=>.2f*MathF.Sin(i*2*MathF.PI*hz/Speech.Hz)).ToArray();
            Assert.That(Speech.Roundness(Tone(0)),Is.Zero);
            Assert.That(Speech.Roundness(Tone(240)),Is.GreaterThan(Speech.Roundness(Tone(2800))+.5f));
        }

        [Test]
        public void TravelAllowsWalkingButNotDroppingOrOpeningDoors()
        {
            var sim=new Simulation(rules);
            sim.New("Кабина",2,194,new Profile{id="driver"});
            var p=sim.Players[0];
            var second=sim.Join(new Profile{id="passenger"});
            p.Warp(sim.Layout.At("Lift",-.076f,1.976f),0);
            second.Warp(sim.Layout.Berth(11),180);
            var dir=sim.Layout.LiftButton-p.Eye(rules);
            sim.Command(p.Id,new Intent{yaw=dir.Heading,pitch=dir.Pitch,down=Buttons.Interact,held=Buttons.Interact});
            sim.Advance(3);sim.Command(p.Id,new Intent{yaw=45});sim.Advance(14.2);
            Assert.That(sim.Lift.Riding,Is.True);
            var start=p.p;var item=p.Held;
            sim.Command(p.Id,new Intent{yaw=180,pitch=13,forward=1,held=Buttons.Crouch|Buttons.Fire,
                down=Buttons.Drop|Buttons.Jump|Buttons.Interact|Buttons.Fire});
            sim.Advance(1.7);
            Assert.That(p.p.z,Is.LessThan(start.z-.24f));
            Assert.That(p.p.z,Is.GreaterThanOrEqualTo(sim.Layout.Gate.z+sim.Radius));
            Assert.That(p.low,Is.EqualTo(1));
            Assert.That(p.grounded && p.pose==Abyss.Core.Pose.Idle && p.Held==item,Is.True);
            sim.ReportLoaded(p.Id,sim.state.levelSerial,1);
            sim.ReportLoaded(second.Id,sim.state.levelSerial,.45f);
            sim.Command(p.Id,new Intent{yaw=73,pitch=-16,choice=Choice.Gesture,arg=0});
            sim.Advance(.22);
            Assert.That(p.Emoting,Is.True);
            sim.Advance(6);
            Assert.That(sim.Lift.Riding,Is.True);
            Assert.That(sim.Lift.progress,Is.EqualTo(.45f).Within(.001f));
            var last=p.p;
            sim.ReportLoaded(second.Id,sim.state.levelSerial,1);sim.Advance(1.3);
            Assert.That(sim.Lift.stage,Is.EqualTo(Passage.Ground));
            Assert.That(p.yaw,Is.EqualTo(73).Within(.01f));
            Assert.That(p.pitch,Is.EqualTo(-16).Within(.01f));
            Assert.That(V.Distance(last,p.p),Is.LessThan(.01f));
        }

        [Test]
        public void ReservePlanUsesTheSameValidation()
        {
            var plan=Architect.Generate(rules,10,out var space,attempts:0);
            Assert.That(plan.fallback,Is.True);
            Assert.That(plan.Connected(),Is.True);
            Assert.That(new Walkways(space,plan,rules.layout).Covers(plan),Is.True);
        }
    }
}
