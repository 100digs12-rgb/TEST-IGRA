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
