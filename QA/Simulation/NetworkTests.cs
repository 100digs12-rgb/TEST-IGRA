using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Abyss.Core;

internal static partial class Probe
{
    static partial void NetTests(string[] args)
    {
        if(!args.Contains("quick") || args.Contains("voice") || args.Contains("wire"))VoiceTests();
        if(!args.Contains("quick") || args.Contains("sound"))ScoreTests();
        if(args.Contains("quick") && !args.Contains("wire"))return;
        var writer=new Wire();var reader=new Wire();
        var profile=new Profile{alias="Охотница",skins=31};
        var hello=writer.Join(profile);var user=reader.OpenJoin(hello);
        Check(user.alias==profile.alias && user.skins==31 && user.id==profile.id,"greeting");
        bool Throws(Action use)
        {
            try {use();return false;}
            catch(Exception e) when (e is ArgumentException || e is IOException || e is InvalidDataException){return true;}
        }
        hello[2]^=252;
        Check(Throws(()=>reader.OpenJoin(hello)),"bad profile");
        var order=new ClientOrder{serial=15,level=1,ack=13,loaded=.755f,
            intent=new Intent{yaw=-174.1f,pitch=2.045f,forward=1,strafe=-1,down=Buttons.Interact|Buttons.Jump,
                held=Buttons.Run,choice=Choice.Dress,arg=2,arg2=7}};
        var packet=writer.Order(order);
        var input=reader.ReadOrder(packet);
        Check(input.serial==15 && input.ack==13 && input.loaded==order.loaded && input.intent.forward==1 &&
            input.intent.pitch==order.intent.pitch && input.intent.choice==Choice.Dress && input.intent.arg2==7 &&
            input.intent.Hold(Buttons.Run) && input.intent.Press(Buttons.Jump),"intent");
        for(int i=1;i<packet.Count;i++)
            Check(Throws(()=>reader.ReadOrder(new ArraySegment<byte>(packet.Array,0,i))),"truncated command "+i);
        order.intent.yaw=float.NaN;Check(Throws(()=>writer.Order(order)),"NaN");
        order.intent.yaw=0;order.intent.forward=1.2f;Check(Throws(()=>writer.Order(order)),"boost");
        order.intent.forward=0;order.intent.choice=(Choice)123;Check(Throws(()=>writer.Order(order)),"invalid station");
        var sim=Fresh();var player=sim.Players[0];
        player.skins=31;player.record.hp=38.76251;player.Tell("Чайник ещё не вскипел");
        sim.Join(profile);sim.Shop.preparing=sim.Run.New(Kind.Soup,1);
        sim.Shop.mealIndex=4;sim.Shop.service=.13f;
        player.Bag.Add(sim.Run.New(Kind.Potion,3),5);
        sim.Store.press=sim.Run.New(Kind.Staff,2,School.Frost);
        for(int i=0;i<60;i++)sim.Cue("stepWood",player.p,player,i);
        var game=writer.Snapshot(sim.state,11,45,out int bytes);
        var mirror=reader.OpenSnapshot(game,out int mark);
        Check(mark==11 && mirror.cues.Count==15 && mirror.cues[0].seq==46 && mirror.Run.store.press.id==sim.Store.press.id &&
            mirror.players[0].record.hp==player.record.hp && mirror.players[0].notice==player.notice &&
            mirror.Run.market.preparing.id==sim.Shop.preparing.id && mirror.players[1].record.profile==null &&
            mirror.players[1].record.name==profile.alias && mirror.players[1].skins==31,"state at home");
        var feed=new Simulation(rules);feed.Mirror(mirror);
        Check(feed.state.Player(player.Id).Held.variant==3 && feed.map!=null,"mirrored world");
        var save=rules.factory.treasureChance;rules.factory.treasureChance=Enumerable.Repeat(100,5).ToArray();
        var raid=RaidGame(1256573,10,20);rules.factory.treasureChance=save;
        Check(raid.Raid.boxes.Count==50 && raid.state.enemies.Count==50,"large state");
        var captain=raid.Players[0];var nav=raid.map;
        int maximum=0,total=0;
        var sample=Stopwatch.StartNew();
        void Packet(int no)
        {
            var body=writer.Snapshot(raid.state,no,Math.Max(0,raid.state.serial-5),out int length);
            var view=reader.OpenSnapshot(body,out int serial);
            Check(view.tick==raid.Now && serial==no && view.Away && view.enemies.Count==raid.state.enemies.Count &&
                view.raid.plan.toy.Equals(raid.Plan.toy) && view.players.Count==10 && view.raid.plan.Connected() &&
                view.raid.chart.rooms==raid.Raid.chart.rooms && view.raid.boxes.Count==50,"shared factory");
            feed.Mirror(view);
            var identical=reader.Snapshot(view,no,0,out int copySize);
            Check(length==copySize && identical.AsSpan().SequenceEqual(body.AsSpan()),"same data on return "+no);
            maximum=Math.Max(maximum,body.Count);total+=body.Count;
        }
        for(int i=0;i<75;i++)
        {
            Packet(i+1);
            raid.Advance(.05);
        }
        GrabToy(raid,captain);Packet(76);
        Check(feed.Hunted==captain.Id,"hunt via packet");
        Offer(raid,captain);Packet(77);
        Check(feed.Beast.id==raid.Beast.id && feed.Beast.maximum==raid.Beast.maximum && feed.Power &&
            feed.Plan.revision==raid.Plan.revision,"summon via packet");
        raid.Leave(raid.Players[6].Id);
        for(int i=78;i<=100;i++){raid.Advance(.07);Packet(i);}
        Check(!feed.Players[6].connected && !feed.Players[6].Alive && feed.Drops.Any(x=>x.item.kind==Kind.Soul),"leave on raid");
        sample.Stop();
        Console.WriteLine($"Binary transfer, 10 players, 50 chests, 50 enemies + boss, max={maximum} B, mean={total/100} B, 100 write/read/re-encode checks in {sample.ElapsedMilliseconds} ms");
        SoundTests(args);
    }
    static partial void SoundTests(string[] args);
}
