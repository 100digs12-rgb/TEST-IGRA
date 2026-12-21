using System;
using System.Linq;
using Abyss.Core;
using NUnit.Framework;
using UnityEngine;
using Pose=Abyss.Core.Pose;

namespace Abyss.Tests
{
    [TestFixture]
    public sealed class FireTests
    {
        ArtBank art;
        Rules rules;
        Simulation s;
        PlayerState p;
        Enemy target;
        Profile owner;
        [OneTimeSetUp]
        public void ReadCollection()
        {
            art=Resources.Load<ArtBank>("Collection");
            art.Initialise();rules=Rules.Load(art.Table);
        }
        [SetUp]
        public void Create()
        {
            owner=new Profile{id="studio",alias="Проверка"};
            s=new Simulation(rules,true);s.New("Огонь",1,22,owner);
            p=s.Players[0];
            s.Test(Trial.Range);
            target=s.state.enemies[0];
        }
        [Test]
        public void SoloTrialCanInspectMirrorAndChooseABoss()
        {
            void Ride()
            {
                s.Test(Trial.Ride);
                s.Advance(2);
                Assert.That(s.Lift.Riding,Is.True);
                s.ReportLoaded(p.Id,s.state.levelSerial,1);
                s.Advance(13);
                Assert.That(s.Lift.stage,Is.EqualTo(Passage.Ground));
            }
            s.Test(Trial.Mirror);
            Assert.That(s.Layout.InCabin(p.p),Is.True);
            s.Test(Trial.Slow);
            Assert.That(s.SlowMotion,Is.True);
            Ride();
            Assert.That(s.Away && !s.SlowMotion,Is.True);
            s.Test(Trial.Freeze);
            Assert.That(s.FrozenAI,Is.True);
            s.Test(Trial.Boss,2);
            Assert.That(s.Beast,Is.Not.Null);
            Assert.That(s.Beast.variant,Is.EqualTo(2));
            s.Advance(1);
            Assert.That(s.Beast.age,Is.Zero);
            s.Test(Trial.Freeze);
            s.Advance(.1);
            Assert.That(s.Beast.age,Is.GreaterThan(0));
            Ride();
            Assert.That(s.Away,Is.False);
        }
        [Test]
        public void TwentyOneDistinctStaffModels()
        {
            s.Test(Trial.Cursed);
            var keys=new System.Collections.Generic.HashSet<string>();
            void Current()
            {
                string key=ItemView.Key(p.Held);
                Assert.That(keys.Add(key) && art.Contains(key),Is.True,key);
                var model=art.Place(key,null,Vector3.zero);
                try
                {
                    var names=model.GetComponentsInChildren<Transform>(true).Select(t=>t.name).ToArray();
                    Assert.That(names,Does.Contain(key+".Cast"));
                    Assert.That(names,Does.Contain(key+".Core"));
                    Assert.That(names,Does.Contain(key+".Grip"));
                    var grip=model.Part(key+".Grip");
                    Assert.That(Vector3.Distance(grip.position,Vector3.up*.264f),Is.LessThan(.0001f),key+" хват");
                    var spiral=model.Part(key+".Core");
                    Assert.That(spiral.position.y-grip.position.y,Is.InRange(.47f,.49f),key+" расстояние над рукой");
                    Assert.That(model.Part(key+".Cast").position.y-grip.position.y,Is.GreaterThan(.71f),key+" выпуск");
                    if(!p.Held.weapon.FireStaff)
                    {
                        Assert.That(grip.position.y-model.Part(key+".Heel").position.y,Is.EqualTo(1.00577f).Within(.001f));
                        var high=model.Part(key+".WrapTop").position.y;
                        var low=model.Part(key+".WrapBase").position.y;
                        Assert.That(Mathf.Abs((low+high)*.5f-grip.position.y),Is.LessThan(.002f),key+" середина кожи");
                    }
                    if(p.Held.Cursed)
                    {
                        Assert.That(names,Does.Contain(key+".Tie"));
                        Assert.That(names,Does.Contain(key+".Ember"));
                    }
                    if(p.Held.weapon.school==School.Poison)
                    {
                        var pool=model.Part(key+".Venom");
                        Assert.That(pool,Is.Not.Null);
                        var fluid=pool.GetComponentInChildren<MeshRenderer>();
                        Assert.That(fluid,Is.Not.Null,"Геометрия жидкости должна следовать узлу Venom");
                        var local=model.transform.InverseTransformPoint(fluid.bounds.center);
                        Assert.That(local.y,Is.InRange(.897f,1.019f),"Жидкость в колбе, выше рукояти");
                        Assert.That(Mathf.Abs(local.x)+Mathf.Abs(local.z),Is.LessThan(.015f));
                        var view=new ItemView(art,rules,p.Held,null);
                        try
                        {
                            var liquid=view.venom.GetComponentInChildren<MeshRenderer>();
                            for(int t=0;t<=60;t++)
                            {
                                view.T.rotation=Quaternion.Euler(t*2.35f,-19,t*-1.94f);
                                view.Swirl(t/30f);
                                var c=view.T.InverseTransformPoint(liquid.bounds.center);
                                Assert.That(c.y,Is.InRange(.878f,1.052f),key+" наклон колбы");
                                Assert.That(new Vector2(c.x,c.z).magnitude,Is.LessThan(.075f));
                            }
                        }
                        finally{UnityEngine.Object.DestroyImmediate(view.root);}
                    }
                }
                finally{UnityEngine.Object.DestroyImmediate(model);}
            }
            Current();
            for(int i=0;i<5;i++)for(int j=0;j<4;j++)
            {
                s.Test(Trial.Give,1,(School)i,j);
                Current();
            }
            Assert.That(keys.Count,Is.EqualTo(21));
        }
        [Test]
        public void ThrownStaffRestsOnItsVisibleTrim()
        {
            s=new Simulation(rules);s.New("Опора",1,15,owner);
            float worst=0;
            for(int i=-1;i<20;i++)
            {
                var item=s.Run.New(Kind.Staff,i%4,(School)(i/4));
                var key=ItemView.Key(item);
                var view=new ItemView(art,rules,item,null);
                try
                {
                    var balls=rules.Contacts(item.weapon);
                    var unique=new System.Collections.Generic.HashSet<Vector4>();
                    for(int j=0;j<balls.Length;j+=4)
                    {
                        Assert.That(balls[j+3],Is.InRange(.004f,.2f));
                        Assert.That(unique.Add(new Vector4(balls[j],balls[j+1],balls[j+2],balls[j+3])),key+" повтор опоры");
                    }
                    var d=s.Scatter(item,new V(-.82f,1.12f,-2.36f),new V(.51f,.64f,.89f),null,i*16);
                    for(int step=0;step<80 && !d.resting;step++)s.Advance(.1);
                    Assert.That(d.resting,key+" предмет ещё движется");
                    var rotation=Quaternion.LookRotation(d.ahead.U(),d.axis.U());
                    view.T.SetPositionAndRotation(d.p.U()-rotation*Vector3.up*Simulation.ItemPivot(item),rotation);
                    float lowest=float.PositiveInfinity;
                    foreach(var f in view.shape.GetComponentsInChildren<MeshFilter>())
                    {
                        var matrix=f.transform.localToWorldMatrix;
                        foreach(var p in f.sharedMesh.vertices)
                            lowest=Mathf.Min(lowest,matrix.MultiplyPoint3x4(p).y);
                    }
                    worst=Mathf.Max(worst,Mathf.Abs(lowest));
                    Assert.That(lowest,Is.InRange(-.011f,.011f),key+" опора при броске в "+d.p);
                    s.Drops.Remove(d);
                }
                finally{UnityEngine.Object.DestroyImmediate(view.root);}
            }
            Debug.Log($"ABYSS contact after 21 drops max {worst:F5} m");
        }
        void Equip(int tier=0,int level=1)
        {
            s.Test(Trial.Give,level,School.Fire,tier);
            Assert.That(p.Held.weapon.FireStaff);
            V aim=target.Center-p.Eye(rules);
            s.Command(p.Id,new Intent{yaw=aim.Heading,pitch=aim.Pitch});
            s.Advance(.32);
        }
        void Action(Buttons held,Buttons down=0)
        {
            s.Command(p.Id,new Intent{held=held,down=down,yaw=p.yaw,pitch=p.pitch});
        }
        [TestCase(0),TestCase(1),TestCase(2),TestCase(3)]
        public void EveryModelHasPaintSocketsAndMatchingSkill(int tier)
        {
            Equip(tier);
            string key=ItemView.Key(p.Held);
            Assert.That(key,Is.EqualTo("StaffFire"+tier));
            var obj=art.Place(key,null,Vector3.zero);
            try
            {
                var mat=obj.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(mat.shader.name,Is.EqualTo("Abyss/Fire Staff"));
                Assert.That(mat.HasTexture("_Paint"),Is.True);
                var binding=new MaterialPropertyBlock();
                obj.GetComponent<MeshRenderer>().GetPropertyBlock(binding);
                var paint=binding.GetTexture("_Paint") as Texture2DArray;
                Assert.That(paint,Is.Not.Null,mat.name+" / "+mat.shader.name+" / "+string.Join(",",Resources.LoadAll("Fire/"+key).Select(x=>x.GetType().Name+" "+x.name)));
                Assert.That(paint.name,Is.EqualTo(key+" Albedo"));
                Assert.That(paint.depth,Is.GreaterThan(1));
                foreach(string socket in new[]{".Cast",".Bowl",".Core"})Assert.That(obj.transform.Find(key+socket),Is.Not.Null);
                Assert.That(Resources.Load<TextAsset>("Fire/Impact"+tier).bytes.Length,Is.GreaterThan(5000));
                Assert.That(rules.staff.Ultimate(p.Held.weapon),Is.EqualTo(rules.staff.stream.ultimates[tier]));
            }
            finally{UnityEngine.Object.DestroyImmediate(obj);}
        }
        [TestCase(30),TestCase(60),TestCase(120)]
        public void TimedDamageAndExhaustion(int fps)
        {
            Equip(2);
            int starts=0;s.Sound+=cue=>{if(cue.name=="flameStart")starts++;};
            Action(Buttons.Fire,Buttons.Fire);
            for(int i=0;i<fps;i++)s.Advance(1d/fps);
            Assert.That(starts,Is.EqualTo(1));
            Assert.That(p.Streaming);
            Assert.That(target.series,Is.EqualTo(4*new Shot(rules,p.Held.weapon).PulseDamage).Within(.0001));
            Assert.That(p.mana,Is.InRange(86.1,86.9));
            for(int i=0;i<fps*5;i++)s.Advance(1d/fps);
            Assert.That(p.mana,Is.Zero);
            Assert.That(p.Streaming,Is.False);
            s.Advance(2);
            Assert.That(starts,Is.EqualTo(1),"Нельзя автоматически перезапускать после истощения");
            Assert.That(p.mana,Is.InRange(40,44));
            Action(0);s.Advance(.04);
            Action(Buttons.Fire,Buttons.Fire);s.Advance(.4);
            Assert.That(starts,Is.EqualTo(2));
        }
        [Test]
        public void TapNoManaAndSwapCancelCleanly()
        {
            Equip();
            Action(Buttons.Fire,Buttons.Fire);s.Advance(.17);
            Action(0);s.Advance(.47);
            Assert.That(target.series,Is.Zero);Assert.That(p.mana,Is.EqualTo(100));
            p.mana=0;p.manaRest=s.Now+200;
            Action(Buttons.Fire,Buttons.Fire);s.Advance(.43);
            Assert.That(p.pose,Is.EqualTo(Pose.Idle));Assert.That(target.series,Is.Zero);
            Action(0);s.Advance(.01);s.Test(Trial.Replenish);
            Action(Buttons.Fire,Buttons.Fire);s.Advance(.36);
            Assert.That(p.Streaming);
            Action(Buttons.Fire,Buttons.Slot1);s.Advance(.51);
            Assert.That(p.Held.Cursed && !p.Streaming && p.pose==Pose.Idle);
            double mana=p.mana;
            Action(0);s.Advance(.14);
            Assert.That(p.mana,Is.EqualTo(mana));
        }
        [TestCase(0),TestCase(1),TestCase(2),TestCase(3)]
        public void UltimateOnlyAfterUnlockAndFlight(int tier)
        {
            Equip(tier,19);p.record.charge=1;
            Action(0,Buttons.Use);s.Advance(.1);Assert.That(p.record.charge,Is.EqualTo(1));
            s.Test(Trial.Level,20);
            int launch=0,impact=0;
            s.Sound+=e=>{if(e.name=="fireCast" && e.number==tier)launch++;if(e.name=="fireImpact" && e.number==tier)impact++;};
            Action(0,Buttons.Use);s.Advance(.48);
            Assert.That(launch,Is.Zero);s.Advance(.05);
            Assert.That(launch,Is.EqualTo(1));Assert.That(impact,Is.Zero);Assert.That(target.series,Is.Zero);
            s.Advance(.09);
            if(tier==3)
            {
                Assert.That(impact,Is.Zero);
                s.Advance(.5);
            }
            Assert.That(impact,Is.EqualTo(1));
            Assert.That(target.series,Is.EqualTo(4*new Shot(rules,p.Held.weapon).Power).Within(.001));
            Assert.That(p.mana,Is.EqualTo(100));
        }
        [Test]
        public void FlightTimesAndSimultaneousCasts()
        {
            var fire=rules.staff.stream;
            Assert.That(fire.Flight(3,0,14),Is.EqualTo(.2f));
            Assert.That(fire.Flight(3,7,14),Is.EqualTo(.4f).Within(.00001));
            Assert.That(fire.Flight(3,20,14),Is.EqualTo(.6f).Within(.00001));
            var sim=new Simulation(rules);
            sim.New("Два выпуска",2,123,owner);
            var second=sim.Join(new Profile{id="guest",alias="Второй"});
            var hits=new System.Collections.Generic.List<int>();
            sim.Sound+=e=>{if(e.name=="fireImpact")hits.Add(e.number);};
            foreach(var q in sim.Players)
            {
                var staff=sim.Run.New(Kind.Staff,q==second?0:3,School.Fire);
                staff.weapon.level=30;q.Bag.Add(staff,5);q.record.charge=1;
            }
            sim.Advance(.41);
            sim.Command(sim.Players[0].Id,new Intent{down=Buttons.Use});
            sim.Advance(.04);
            sim.Command(second.Id,new Intent{down=Buttons.Use});
            sim.Advance(.63);
            CollectionAssert.AreEqual(new[]{0},hits);
            sim.Advance(1.2);
            CollectionAssert.AreEqual(new[]{0,3},hits);
        }
        [Test]
        public void PrivateControlsAndBagHaveNoNetworkShortcut()
        {
            foreach(var sim in new[]{new Simulation(rules),new Simulation(rules,true)})
            {
                sim.New("Сеть",sim.Testing?1:2,37,owner);
                int before=sim.Run.coins;
                sim.Test(Trial.Coins,100);sim.Test(Trial.Protection);
                Assert.That(sim.Run.coins,Is.EqualTo(before));Assert.That(sim.Invulnerable,Is.False);
            }
            var normal=new Simulation(rules);normal.New("Личный",1,33,owner);
            Assert.That(normal.Testing,Is.False);
            int money=s.Run.coins;
            s.Test(Trial.Coins,10000);s.Test(Trial.Seals,100);
            Assert.That(s.Run.coins,Is.EqualTo(money+10000));Assert.That(p.record.seals,Is.EqualTo(100));
            for(int k=0;k<20;k++)
            {
                s.Test(Trial.Give,30,(School)(k/4),k%4);
                Assert.That(p.Held.weapon.level,Is.EqualTo(30));
                Assert.That(p.Held.weapon.school,Is.EqualTo((School)(k/4)));
                Assert.That(p.Held.weapon.rarity,Is.EqualTo(k%4));
            }
            Assert.That(s.Drops.Count,Is.EqualTo(18));Assert.That(p.Bag.HasStarter);
            Assert.That(s.Drops.Select(d=>d.item.id).Distinct().Count(),Is.EqualTo(18));
            s.Test(Trial.Level,0);Assert.That(p.Held.weapon.level,Is.EqualTo(30));
            s.Test(Trial.Level,11);Assert.That(p.Held.weapon.level,Is.EqualTo(11));
            s.Test(Trial.Magic);s.Test(Trial.Stamina);s.Test(Trial.Protection);
            Assert.That(s.Limitless && s.Endurance && s.Invulnerable);
            SaveIntegrity.Check(s.state.game,rules);
        }
        [Test]
        public void StreamSurvivesSnapshot()
        {
            Equip();Action(Buttons.Fire,Buttons.Fire);s.Advance(.67);
            var wire=new Wire();
            var state=new Wire().OpenSnapshot(wire.Snapshot(s.state,17,0,out _),out int mark);
            Assert.That(mark,Is.EqualTo(17));
            var clone=state.Player(p.Id);
            Assert.That(clone.Streaming);Assert.That(clone.mana,Is.EqualTo(p.mana));
            Assert.That(clone.aimTarget,Is.EqualTo(p.aimTarget));
        }
    }
}
