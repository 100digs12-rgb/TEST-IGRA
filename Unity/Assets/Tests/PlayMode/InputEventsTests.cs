using Abyss.Core;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Settings=Abyss.Core.PlayerSettings;

namespace Abyss.Tests
{
    // InputTestFixture replaces only Unity's test input runtime, not the Windows keyboard or mouse.
    public sealed class InputEventsTests : InputTestFixture
    {
        double origin;
        Keyboard keys;
        Mouse mouse;
        Controls controls;
        Settings settings;
        PlayerState actor;
        public override void Setup()
        {
            base.Setup();
#if UNITY_EDITOR
            // InputManager discards events whose native time falls between exiting EditMode
            // and entering PlayMode. Keep the fixture's zero after that variable startup interval.
            origin=System.Math.Ceiling(UnityEditor.EditorApplication.timeSinceStartup)+1d;
#endif
            currentTime=origin;
            keys=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            settings=new Settings();
            actor=new PlayerState();
            controls=new Controls(settings);
            controls.Lock(true,false);
            controls.Poll(actor,true,currentTime,85);
        }
        public override void TearDown()
        {
            controls?.Dispose();
            base.TearDown();
        }

        [Test]
        public void HeldSpaceDoesNotSkipBothStartupScreens()
        {
            var intro=new StartupSequence(true);
            intro.Tick(0,true,false);
            Press(keys.spaceKey);
            intro.Tick(2,true,GameApp.StartupSkipPressed);
            InputSystem.Update();
            intro.Tick(4,true,GameApp.StartupSkipPressed);
            Assert.AreEqual(StartupSequence.Screen.Logo,intro.Current);
            Release(keys.spaceKey);
            Press(keys.spaceKey);
            intro.Tick(4.1,true,GameApp.StartupSkipPressed);
            Assert.AreEqual(StartupSequence.Screen.Warning,intro.Current);
            InputSystem.Update();
            intro.Tick(6,true,GameApp.StartupSkipPressed);
            Assert.AreEqual(StartupSequence.Screen.Warning,intro.Current);
            Release(keys.spaceKey);
            Press(keys.spaceKey);
            intro.Tick(6.1,true,GameApp.StartupSkipPressed);
            Assert.AreEqual(StartupSequence.Screen.Finished,intro.Current);
        }

        [TestCase(30),TestCase(60),TestCase(120)]
        public void TapAndLongPressUseButtonEventTimestamps(int fps)
        {
            double at=origin+1;
            foreach(var key in new[]{Key.V,Key.B})
            foreach(bool behind in new[]{false,true})
            foreach(double hold in new[]{.29,.3,.4,.55,.72})
            {
                settings.Bind(8,key.ToString());controls.Rebind();
                var view=controls.view;
                view.Reset(behind);
                Assert.That(controls.Held(8),Is.False,$"Клавиша {key} должна быть отпущена перед {at}, последнее событие {keys.lastUpdateTime}");
                currentTime=at+1d/fps;
                // Two unrelated movement key events arrive in the same frame.
                InputSystem.QueueStateEvent(keys,new KeyboardState(key),at);
                InputSystem.QueueStateEvent(keys,new KeyboardState(key,Key.W),at+.3/fps);
                InputSystem.QueueStateEvent(keys,new KeyboardState(key),at+.8/fps);
                InputSystem.Update();
                controls.Poll(actor,true,currentTime,85);
                Assert.That(controls.Held(8),Is.True,$"Не сработала {key} в {at}, последнее событие {keys.lastUpdateTime}, время {currentTime}, клавиша {controls.KeyName(8)}, состояние {keys[key].ReadValue()}");
                Assert.That(view.started,Is.EqualTo(at).Within(1e-7),$"Метка {key} не зависит от движения, удерживается {view.pressed}, началось в кадре {controls.Tap(8)}, последнее событие {keys.lastUpdateTime}");
                for(int f=2;f<hold*fps;f++)
                {
                    currentTime=at+(double)f/fps;
                    InputSystem.Update();
                    controls.Poll(actor,true,currentTime,85);
                    Assert.That(view.front,Is.EqualTo(f*10>=fps*3));
                    if(behind)Assert.That(view.distance,Is.EqualTo(1));
                }
                currentTime=at+hold+1d/fps;
                InputSystem.QueueStateEvent(keys,new KeyboardState(),at+hold);
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W),at+hold+.9/fps);
                InputSystem.Update();
                controls.Poll(actor,true,currentTime,85);
                Assert.That(controls.Held(8),Is.False,$"Не сработало отпускание {key} в {at+hold}, последнее событие {keys.lastUpdateTime}");
                Assert.That(view.changed,Is.EqualTo(at+hold).Within(1e-7));
                Assert.That(view.back,Is.EqualTo(hold<.3?!behind:behind));
                currentTime=at+hold+.25;
                InputSystem.QueueStateEvent(keys,new KeyboardState(),currentTime);
                InputSystem.Update();
                controls.Poll(actor,true,currentTime,85);
                Assert.That(view.orbit,Is.Zero);
                at+=2;
            }
        }

        [TestCase(false),TestCase(true)]
        public void GesturesJumpAndRadioRetainTheFrontView(bool rear)
        {
            var view=controls.view;view.Reset(rear);
            currentTime=origin+2;
            Press(keys.vKey);
            controls.Poll(actor,true,currentTime,85);
            currentTime=origin+2.6;
            Press(keys.mKey);
            var menu=controls.Poll(actor,false,currentTime,85,true);
            Assert.That(menu.Hold(Buttons.Front),Is.True);
            currentTime=origin+2.7;
            Release(keys.mKey);
            var intent=controls.Poll(actor,true,currentTime,85);
            Assert.That(intent.Hold(Buttons.Front),Is.True);
            currentTime=origin+2.85;
            Press(keys.spaceKey);
            var jump=controls.Poll(actor,true,currentTime,85);
            Assert.That(jump.Hold(Buttons.Front) && jump.Press(Buttons.Jump),Is.True);
            currentTime=origin+3;
            Press(keys.rKey);
            var radio=controls.Poll(actor,true,currentTime,85);
            Assert.That(radio.Hold(Buttons.Front) && radio.Hold(Buttons.Radio),Is.True);
            currentTime=origin+3.1;
            Press(mouse.leftButton);
            var fire=controls.Poll(actor,true,currentTime,85);
            Assert.That(fire.Press(Buttons.Fire) && !view.front,Is.True);
            currentTime=origin+3.35;
            Release(mouse.leftButton);
            controls.Poll(actor,true,currentTime,85);
            Assert.That(view.orbit,Is.Zero);
            currentTime=origin+4;
            Release(keys.vKey);
            controls.Poll(actor,true,currentTime,85);
            Assert.That(view.back,Is.EqualTo(rear));
            Assert.That(view.front,Is.False);
        }

        Simulation AimedGame(out Rules rules)
        {
            rules=Rules.Load(key=>UnityEngine.Resources.Load<UnityEngine.TextAsset>("Data/"+key).text);
            var sim=new Simulation(rules);
            sim.New("Вид спереди",1,9042,new Profile());
            actor=sim.Players[0];
            return sim;
        }
        void LookFromFront(Rules rules,V location,V target,bool behind)
        {
            actor.Warp(location,0);
            var d=target-actor.Eye(rules);
            actor.yaw=controls.yaw=d.Heading;
            actor.pitch=controls.pitch=d.Pitch;
            controls.view.Reset(behind);
            currentTime+=1;
            Press(keys.vKey);
            controls.Poll(actor,true,currentTime,85);
            currentTime+=.604;
            InputSystem.Update();
            var intro=controls.Poll(actor,true,currentTime,85);
            Assert.That(intro.Hold(Buttons.Front) && controls.view.orbit==1,Is.True);
            Assert.That(intro.down,Is.EqualTo(Buttons.None));
        }
        void Returned(bool behind)
        {
            // Mouse button release may already have consumed part of the 250 ms return.
            currentTime=controls.view.changed+.249;
            InputSystem.Update();
            controls.Poll(actor,true,currentTime,85);
            Assert.That(controls.view.orbit,Is.GreaterThan(0));
            currentTime+=.001;
            InputSystem.Update();
            controls.Poll(actor,true,currentTime,85);
            Assert.That(controls.view.orbit,Is.Zero);
            Assert.That(controls.view.back,Is.EqualTo(behind));
            currentTime+=.61;
            InputSystem.Update();
            controls.Poll(actor,true,currentTime,85);
            Assert.That(controls.view.front,Is.False);
            currentTime+=.1;
            Release(keys.vKey);
            controls.Poll(actor,true,currentTime,85);
            Assert.That(controls.view.back,Is.EqualTo(behind));
            Assert.That(controls.view.front,Is.False);
        }

        [Test]
        public void RightMouseAndWheelMoveTheTargetOnlyWhileHeld()
        {
            var sim=AimedGame(out var rules);
            actor.Warp(new V(0,0,-2.36f),0);
            var d=sim.Scatter(sim.Run.New(Kind.Potion,0),actor.Eye(rules)+V.Forward*4,staticItem:true);
            Intent Turn(float units,bool down)
            {
                var input=new MouseState{scroll=new UnityEngine.Vector2(0,units)};
                if(down)input=input.WithButton(MouseButton.Right);
                currentTime+=.02;
                InputSystem.QueueStateEvent(mouse,input,currentTime);
                InputSystem.Update();
                return controls.Poll(actor,true,currentTime,85);
            }
            Assert.That(Turn(-120,false).wheel,Is.Zero);
            var edge=Turn(0,true);
            Assert.That(edge.Press(Buttons.Use) && !edge.Press(Buttons.Fire));
            sim.Command(actor.Id,edge);sim.Advance(.22);
            Assert.That(d.grabber,Is.EqualTo(actor.Id));
            var forward=Turn(120,true);
            Assert.That(forward.wheel,Is.EqualTo(1));
            sim.Command(actor.Id,forward);sim.Advance(.48);
            Assert.That(d.p.z-actor.p.z,Is.EqualTo(4+rules.test.beamStep).Within(.05));
            var back=Turn(-240,true);
            Assert.That(back.wheel,Is.EqualTo(-2));
            sim.Command(actor.Id,back);sim.Advance(.48);
            Assert.That(d.p.z-actor.p.z,Is.EqualTo(4-rules.test.beamStep).Within(.05));
            sim.Command(actor.Id,Turn(0,false));sim.Advance(.1);
            Assert.That(d.grabber,Is.Zero);Assert.That(d.velocity.y,Is.Negative);
        }

        [Test]
        public void PauseDoesNotFireThroughThePanel()
        {
            controls.Lock(false,false);
            Press(mouse.leftButton);Press(mouse.rightButton);
            controls.Poll(actor,false,currentTime,85);
            controls.Lock(true,false);
            for(int i=0;i<5;i++)
            {
                currentTime+=.02;InputSystem.Update();
                var command=controls.Poll(actor,true,currentTime,85);
                Assert.That(command.Hold(Buttons.Use|Buttons.Fire),Is.False);
            }
            Release(mouse.leftButton);Release(mouse.rightButton);
            controls.Poll(actor,true,currentTime,85);
            Press(mouse.rightButton);
            Assert.That(controls.Poll(actor,true,currentTime,85).Press(Buttons.Use));
        }

        [TestCase(true,true), TestCase(true,false), TestCase(false,true), TestCase(false,false)]
        public void SingleAttackKeepsAimOnRangeAndReturnsToOriginalView(bool behind,bool ultimate)
        {
            var sim=AimedGame(out var rules);
            var staff=sim.Run.New(Kind.Staff,3,School.Fire);
            staff.weapon.level=20;
            actor.record.bag=new InventoryState();
            actor.Bag.Add(staff,5);
            actor.record.charge=1;
            var target=sim.state.enemies[0];
            LookFromFront(rules,new V(-1.42f,rules.layout.lower,7.88f),target.Center,behind);
            var original=actor.Look;
            var button=ultimate?mouse.rightButton:mouse.leftButton;
            int attacks=0;
            sim.Sound+=e=>{if(e.name=="flameStart" || e.name=="fireImpact")attacks++;};
            currentTime+=.01;
            Press(button);
            var cmd=controls.Poll(actor,true,currentTime,85);
            Assert.That(cmd.Press(ultimate?Buttons.Use:Buttons.Fire) && !cmd.Hold(Buttons.Front),Is.True);
            sim.Command(actor.Id,cmd);sim.Advance(.38);
            currentTime+=.38;
            Release(button);
            sim.Command(actor.Id,controls.Poll(actor,true,currentTime,85));
            sim.Advance(.26);
            if(ultimate)
            {
                Assert.That(attacks,Is.Zero);
                sim.Advance(.49);
            }
            Returned(behind);
            Assert.That(attacks,Is.EqualTo(1));
            Assert.That(V.Distance(original,actor.Look),Is.LessThan(.0001));
            Assert.That(target.series,Is.EqualTo(ultimate?441.6:36.8).Within(.0001));
            Assert.That(actor.combo,Is.EqualTo(2));
            Assert.That(actor.record.charge<.03,Is.EqualTo(ultimate));
        }

        [TestCase(true),TestCase(false)]
        public void InteractionMaintainsThreeSecondLiftHoldAndDoesNotTriggerFirstLatch(bool behind)
        {
            var sim=AimedGame(out var rules);
            rules.factory.treasureChance=new[]{100,100,100,100,100};
            LookFromFront(rules,sim.Layout.At("Lift",-.076f,1.976f),sim.Layout.LiftButton,behind);
            currentTime+=.02;
            Press(keys.eKey);
            var intent=controls.Poll(actor,true,currentTime,85);
            Assert.That(intent.Press(Buttons.Interact) && !intent.Hold(Buttons.Front),Is.True);
            sim.Command(actor.Id,intent);sim.Advance(3-1d/120);
            Assert.That(sim.Lift.stage,Is.EqualTo(Passage.Ground));
            Assert.That(actor.holdTicks,Is.EqualTo(359));
            Returned(behind);
            sim.Advance(1d/120);
            Assert.That(sim.Lift.stage,Is.EqualTo(Passage.Announcing));
            currentTime+=2;
            Release(keys.eKey);
            sim.Command(actor.Id,controls.Poll(actor,true,currentTime,85));
            sim.Advance(14.2);
            sim.ReportLoaded(actor.Id,sim.state.levelSerial,1);sim.Advance(6);
            Assert.That(sim.Away && sim.Lift.stage==Passage.Ground,Is.True);
            var c=sim.Vault(0);
            Assert.That(c,Is.Not.Null);
            LookFromFront(rules,c.p+c.Front*1.35f,c.Clasp,behind);
            currentTime+=.03;
            Press(keys.eKey);
            sim.Command(actor.Id,controls.Poll(actor,true,currentTime,85));
            sim.Advance(.18);
            currentTime+=.18;
            Release(keys.eKey);
            sim.Command(actor.Id,controls.Poll(actor,true,currentTime,85));
            sim.Advance(.36);
            Assert.That(c.owner,Is.EqualTo(actor.Id));
            Assert.That(c.freed,Is.Zero);
            Assert.That(c.miss,Is.Zero);
            Assert.That(c.press,Is.Zero);
            Assert.That(controls.view.front,Is.False);
        }

        [Test]
        public void SwappedBindingsAndTogglesWork()
        {
            settings.Bind(4,"Mouse0");settings.Bind(9,"Q");
            settings.toggleCrouch=true;settings.toggleRun=true;
            controls.Rebind();
            Assert.That(controls.KeyName(12),Is.EqualTo("E"));
            Assert.That(controls.KeyName(4),Is.EqualTo("ЛКМ"));
            Press(mouse.leftButton);
            Assert.That(controls.Poll(actor,true,currentTime,85).Press(Buttons.Interact),Is.True);
            Release(mouse.leftButton);
            Press(keys.qKey);
            Assert.That(controls.Poll(actor,true,currentTime,85).Press(Buttons.Slot1),Is.True);
            Press(keys.leftShiftKey);
            controls.Poll(actor,true,currentTime,85);
            Release(keys.leftShiftKey);
            Assert.That(controls.Poll(actor,true,currentTime,85).Hold(Buttons.Run),Is.True);
            Press(keys.leftCtrlKey);
            controls.Poll(actor,true,currentTime,85);
            Release(keys.leftCtrlKey);
            Assert.That(controls.Poll(actor,true,currentTime,85).Hold(Buttons.Crouch),Is.True);
        }
    }
}
