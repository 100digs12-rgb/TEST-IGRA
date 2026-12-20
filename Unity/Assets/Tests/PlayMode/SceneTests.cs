#if UNITY_EDITOR
using System.Collections;
using Abyss.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Abyss.Tests
{
    [TestFixture]
    public sealed class SceneTests
    {
        GameApp app;
        [UnitySetUp]
        public IEnumerator StartBoot()
        {
            GameApp.InSceneTest=true;
            yield return SceneManager.LoadSceneAsync("Boot",LoadSceneMode.Additive);
            app=Object.FindFirstObjectByType<GameApp>();
            Assert.That(app,Is.Not.Null);
            yield return Await("Shaft");
            Assert.That(app.IsQA && app.IsMenu,Is.True);
        }
        IEnumerator Await(string expected,string unloaded=null)
        {
            var limit=Time.realtimeSinceStartupAsDouble+25;
            while(!app.Ready && Time.realtimeSinceStartupAsDouble<limit)yield return null;
            Assert.That(app.Ready,Is.True,"Не готова "+expected);
            Assert.That(SceneManager.GetSceneByName(expected).isLoaded,Is.True,expected);
            if(unloaded!=null)Assert.That(SceneManager.GetSceneByName(unloaded).isLoaded,Is.False,unloaded);
        }
        [UnityTest]
        public IEnumerator SoloPauseTwoReturnsAndBackToMenu()
        {
            var sim=new Simulation(app.Rules);
            sim.New("Жизненный цикл",1,771,app.Profile);
            var me=sim.Players[0];
            app.Enter(sim,me.Id);
            yield return Await("Tavern","Shaft");
            app.SetPause(true);
            long tick=sim.Now;
            for(int i=0;i<5;i++)yield return null;
            Assert.That(sim.Now,Is.EqualTo(tick));
            app.SetPause(false);
            for(int round=0;round<2;round++)
            {
                me.Warp(sim.Layout.At("Lift",-.076f,1.976f),0);
                var dir=sim.Layout.LiftButton-me.Eye(app.Rules);
                var hold=new Intent{yaw=dir.Heading,pitch=dir.Pitch,down=Buttons.Interact,held=Buttons.Interact};
                sim.Command(me.Id,hold);sim.Advance(3);
                Assert.That(sim.Lift.stage,Is.EqualTo(Passage.Announcing));
                sim.Command(me.Id,default);sim.Advance(14.2);
                Assert.That(sim.Away && sim.Lift.stage==Passage.Travel,Is.True);
                yield return Await("Factory","Tavern");
                sim.ReportLoaded(me.Id,sim.state.levelSerial,1);sim.Advance(6);
                Assert.That(sim.Lift.stage,Is.EqualTo(Passage.Ground));
                Assert.That(sim.Plan.Connected(),Is.True);
                Assert.That(sim.Join(new Profile()),Is.Null);
                if(round==0)
                {
                    // Travel back after a solved puzzle. End-to-end playthrough tests solve it in person.
                    sim.Raid.powered=true;
                    me.Warp(sim.Layout.At("Lift",-.076f,1.976f),0);
                    sim.Command(me.Id,hold);sim.Advance(3);
                    sim.Command(me.Id,default);sim.Advance(13.13);
                }
                else
                {
                    sim.Die(me);sim.Advance(2.62);
                }
                Assert.That(!sim.Away && sim.Lift.stage==Passage.Travel,Is.True,"Обратная поездка");
                yield return Await("Tavern","Factory");
                sim.ReportLoaded(me.Id,sim.state.levelSerial,1);sim.Advance(6);
                Assert.That(sim.Lift.stage,Is.EqualTo(Passage.Ground));
                Assert.That(sim.Run.level,Is.EqualTo(2));
                Assert.That(me.record.hp,Is.EqualTo(round==0?100:1));
                Assert.That(sim.Run.coins,Is.EqualTo(round==0?600:540));
                Assert.That(sim.Run.trips,Is.EqualTo(round+1));
            }
            app.ToTitle();
            yield return Await("Shaft","Tavern");
            Assert.That(app.IsMenu,Is.True);
        }

        [UnityTest]
        public IEnumerator PersonalMenuDoesNotPauseAnActiveTeam()
        {
            var sim=new Simulation(app.Rules);
            sim.New("Двое",2,40,app.Profile);
            var guest=sim.Join(new Profile{id="guest"});
            app.Enter(sim,sim.Players[0].Id);
            yield return Await("Tavern","Shaft");
            app.SetPause(true);long tick=sim.Now;
            for(int i=0;i<8;i++)yield return null;
            Assert.That(app.Stopped,Is.False);
            Assert.That(sim.Now,Is.GreaterThan(tick));
            sim.Leave(guest.Id);
            Assert.That(app.Stopped,Is.True);
            app.ToTitle();yield return Await("Shaft","Tavern");
        }

        [UnityTearDown]
        public IEnumerator ClearScene()
        {
            if(app)Object.Destroy(app.gameObject);
            yield return null;
            foreach(string name in new[]{"Factory","Tavern","Shaft","Boot"})
            {
                var scene=SceneManager.GetSceneByName(name);
                if(scene.IsValid() && scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
            }
            GameApp.InSceneTest=false;
        }
    }
}
#endif
