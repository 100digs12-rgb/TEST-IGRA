using System;
using System.IO;
using System.Linq;
using Abyss.Core;
using NUnit.Framework;
using UnityEngine;
using Pose=Abyss.Core.Pose;

namespace Abyss.Tests
{
    [TestFixture]
    public sealed class PropTests
    {
        Rules rules;
        Simulation s;
        PlayerState p;
        Profile owner;
        [OneTimeSetUp]
        public void ReadCollection()
        {
            var art=Resources.Load<ArtBank>("Collection");art.Initialise();
            rules=Rules.Load(art.Table);
        }
        [SetUp]
        public void Create()
        {
            owner=new Profile{id="items",alias="Искатель"};
            s=new Simulation(rules);s.New("Физика",3,481,owner);
            p=s.Players[0];p.Warp(new V(0,0,-2.36f),0);
        }
        void Hold(int wheel=0,bool start=false)
        {
            s.Command(p.Id,new Intent{held=Buttons.Use,down=start?Buttons.Use:0,wheel=wheel});
        }
        Drop Present(Kind kind=Kind.Potion,float distance=4)
        {
            var d=s.Scatter(s.Run.New(kind,0),p.Eye(rules)+V.Forward*distance,staticItem:true);
            Assert.That(s.BeamAim(p)?.index,Is.EqualTo(d.item.id));return d;
        }
        [TestCase(Kind.Potion),TestCase(Kind.Staff),TestCase(Kind.Soup),TestCase(Kind.Relic),
         TestCase(Kind.Soul),TestCase(Kind.Toy)]
        public void WheelGivesExactlyOneItem(Kind kind)
        {
            var d=Present(kind);
            Hold(start:true);s.Advance(.06);
            Assert.That(d.grabber,Is.Zero);
            s.Advance(.11);Assert.That(d.grabber,Is.EqualTo(p.Id));Assert.That(p.pose,Is.EqualTo(Pose.Tether));
            Hold(2);s.Advance(.45);Assert.That(V.Distance(d.p,p.Eye(rules)),Is.EqualTo(4.9).Within(.06));
            Hold(-4);Hold(-6);s.Advance(.94);
            Assert.That(p.Held?.id,Is.EqualTo(d.item.id));Assert.That(p.pose,Is.EqualTo(Pose.Idle));
            Assert.That(s.FindDrop(d.item.id),Is.Null);Assert.That(p.Bag.carry!=null,Is.EqualTo(d.item.Special));
            s.Advance(.23);Assert.That(p.Held?.id,Is.EqualTo(d.item.id));
        }
        [TestCase(ActionId.Meal,"Soup",1)]
        [TestCase(ActionId.Charms,"Relics",7)]
        [TestCase(ActionId.Shelf,"Stores",5)]
        [TestCase(ActionId.Shelf,"Stores",25)]
        [TestCase(ActionId.TakePress,"Large",0)]
        public void DetachOnceFromOwnedSlot(ActionId key,string zone,int slot)
        {
            var item=key switch{
                ActionId.Shelf=>s.Store.supplies[slot]=s.Run.New(Kind.Potion,2),
                ActionId.Charms=>s.Store.relics[slot]=s.Run.New(Kind.Relic,1),
                ActionId.TakePress=>s.Store.press=s.Run.New(Kind.Staff,3,School.Fire),
                _=>s.Shop.ready[slot]=s.Run.New(Kind.Soup,0)};
            var at=s.StationPoint(key,slot);
            p.Warp((at-V.Look(-rules.layout.zones[zone][3])*3.97f).WithY(key==ActionId.Meal?0:rules.layout.lower),0);
            var dir=at-p.Eye(rules);
            p.yaw=dir.Heading;p.pitch=dir.Pitch;
            var target=s.BeamAim(p);
            Assert.That(s.BeamItem(target),Is.SameAs(item));
            if(key==ActionId.TakePress)
            {
                s.state.press.operatorId=p.Id;
                Assert.That(s.BeamAim(p),Is.Null);
                s.state.press.operatorId=0;
            }
            p.Begin(Pose.Insert,.36f,0,item);
            Assert.That(s.BeamAim(p),Is.Null);
            p.Begin(Pose.Idle,0);
            var cmd=new Intent{held=Buttons.Use,down=Buttons.Use,pitch=p.pitch,yaw=p.yaw};
            s.Command(p.Id,cmd);s.Advance(.22);
            Assert.That(s.BeamItem(target),Is.Null,key+" на полке");
            Assert.That(s.FindDrop(item.id)?.grabber,Is.EqualTo(p.Id),key+" в мире");
            cmd.down=0;cmd.wheel=-11;
            s.Command(p.Id,cmd);s.Advance(1.37);
            Assert.That(p.Held?.id,Is.EqualTo(item.id),key+" в руках");
            Assert.That(s.FindDrop(item.id),Is.Null);
        }
        [Test]
        public void NoGrabOnTapBehindWallOrOutOfRange()
        {
            var d=Present();
            Hold(start:true);s.Advance(.047);s.Command(p.Id,default);s.Advance(.28);
            Assert.That(d.grabber,Is.Zero);Assert.That(p.pose,Is.EqualTo(Pose.Idle));
            d.p=p.Eye(rules)+V.Forward*(rules.test.beamRange+.01f);Assert.That(s.BeamAim(p),Is.Null);
            d.p=p.Eye(rules)+V.Forward;Assert.That(s.BeamAim(p),Is.Null);
            d.p=p.Eye(rules)+V.Forward*4;
            s.map.Add("Стена",p.Eye(rules)+V.Forward*2,new V(1,2,.1f));
            Assert.That(s.BeamAim(p),Is.Null);
        }
        [TestCase(0),TestCase(1),TestCase(2),TestCase(3)]
        public void ReleaseOrInterruptionRestoresPhysics(int cause)
        {
            var d=Present();Hold(start:true);s.Advance(.23);
            if(cause==0)s.Command(p.Id,default);
            if(cause==1)p.stun=.4f;
            if(cause==2)s.map.Add("Стена",p.Eye(rules)+V.Forward*2,new V(1,2,.1f));
            if(cause==3)s.Leave(p.Id);
            s.Advance(.13);Assert.That(d.grabber,Is.Zero);
            Assert.That(d.p.y,Is.LessThan(1.7));Assert.That(d.velocity.y,Is.Negative);
            s.Advance(5);Assert.That(d.resting,Is.True);
            Assert.That(s.Drops.Single().item.id,Is.EqualTo(d.item.id));
        }
        [Test]
        public void FullBagAndTwoCastersCannotDuplicate()
        {
            var d=Present();
            var other=s.Join(new Profile{id="ally",alias="Друг"});
            other.Warp(p.p+V.Right*.81f,0);var direction=d.p-other.Eye(rules);
            p.Bag.Add(s.Run.New(Kind.Potion,3),5);
            p.Bag.Add(s.Run.New(Kind.Staff,2,School.Frost),5);
            Hold(start:true);
            s.Command(other.Id,new Intent{held=Buttons.Use,down=Buttons.Use,yaw=direction.Heading,pitch=direction.Pitch});
            s.Advance(.21);Assert.That(d.grabber,Is.EqualTo(p.Id));
            Hold(-9);s.Advance(.77);
            Assert.That(d.grabber,Is.Zero);Assert.That(s.Drops.Count,Is.EqualTo(1));
            Assert.That(p.Held?.id,Is.Not.EqualTo(d.item.id));Assert.That(other.Held?.id,Is.Not.EqualTo(d.item.id));
            SaveIntegrity.Check(s.state.game,rules);
        }
        [Test]
        public void WheelAndHeldItemRoundTrip()
        {
            var d=Present();Hold(start:true);s.Advance(.2);
            var wire=new Wire();
            var packet=wire.Snapshot(s.state,1,0,out _);
            var read=new Wire().OpenSnapshot(packet,out _);
            Assert.That(read.Player(p.Id).pose,Is.EqualTo(Pose.Tether));
            Assert.That(read.Run.store.floor[0].grabber,Is.EqualTo(p.Id));
            Assert.That(read.Run.store.floor[0].axis,Is.EqualTo(d.axis));
            var request=new ClientOrder{serial=1,intent=new Intent{wheel=-3,held=Buttons.Use}};
            Assert.That(new Wire().ReadOrder(wire.Order(request)).intent.wheel,Is.EqualTo(-3));
            Assert.That(s.Command(p.Id,new Intent{wheel=int.MinValue}),Is.False);
        }
        [TestCase(Kind.Staff),TestCase(Kind.Relic),TestCase(Kind.Soup),TestCase(Kind.Potion),
         TestCase(Kind.Soul),TestCase(Kind.Toy)]
        public void ThrowRollBounceAndSettle(Kind kind)
        {
            var d=s.Scatter(s.Run.New(kind,kind==Kind.Staff?3:0),new V(-1,1.346f,-2),new V(.443f,.612f,1.38f));
            var start=d.axis;
            s.Advance(.29);
            Assert.That(V.Distance(start,d.axis),Is.GreaterThan(.1f));
            bool bounced=false;int sounds=0;
            s.Sound+=e=>{if(e.name=="fallItem")sounds++;};
            for(int i=0;i<120*8;i++)
            {
                s.Advance(1d/120);
                Assert.That(d.p.y,Is.GreaterThan(-.025f));
                if(d.velocity.y>.095f)bounced=true;
                if(d.resting)break;
            }
            Assert.That(d.resting,$"Предмет ещё движется {d.p}, {d.velocity}, {d.spin}");
            Assert.That(d.velocity.Sqr+d.spin.Sqr,Is.Zero);
            Assert.That(d.p.y,Is.InRange(.024f,.46f));
            Assert.That(sounds,Is.InRange(1,6));
            if(kind==Kind.Potion || kind==Kind.Soul)Assert.That(bounced);
            Assert.That(d.axis.Length,Is.EqualTo(1).Within(.001));
            Assert.That(V.Dot(d.axis,d.ahead),Is.EqualTo(0).Within(.001));
            var end=d.p;s.Advance(1);Assert.That(d.p,Is.EqualTo(end));
        }
        [Test]
        public void ObjectContactsAndNoTunneling()
        {
            var hit=s.Scatter(s.Run.New(Kind.Soul,1),new V(0,.143f,-1.2f),staticItem:true);
            s.map.Add("Тонкая стена",new V(0,1.2f,.19f),new V(3,2.4f,.02f));
            var thrown=s.Scatter(s.Run.New(Kind.Soul,2),new V(0,.184f,-2.41f),V.Forward*11);
            float max=-100;
            for(int i=0;i<120;i++)
            {
                s.Advance(1d/120);max=Math.Max(max,hit.p.z);
                Assert.That(thrown.p.z,Is.LessThan(.12f));Assert.That(hit.p.z,Is.LessThan(.12f));
            }
            Assert.That(max,Is.GreaterThan(-1.09f));
        }
        [Test]
        public void OrientationSurvivesDiskAndFrameRate()
        {
            Drop baseline=null;
            foreach(int fps in new[]{30,60,120})
            {
                Create();
                var d=s.Scatter(s.Run.New(Kind.Staff,3),new V(0,1.7f,-2),new V(.42f,.6f,1.14f));
                for(int i=0;i<fps*6;i++)s.Advance(1d/fps);
                if(baseline!=null)
                {
                    Assert.That(d.axis,Is.EqualTo(baseline.axis));
                    Assert.That(d.p,Is.EqualTo(baseline.p));
                }
                baseline=d;
            }
            Assert.That(baseline.resting);
            var files=new GameFiles(Path.Combine(Application.dataPath,"../Temp/Cases",Guid.NewGuid().ToString("N")),rules);
            s.Save();files.Write(0,s.state.game);
            s.Load(files.Open(0).value,owner);
            Assert.That(V.Distance(s.Drops.Single().axis,baseline.axis),Is.LessThan(.0001f));
        }
    }
}
