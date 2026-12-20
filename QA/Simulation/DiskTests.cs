using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using Newtonsoft.Json;
using Abyss.Core;

internal static partial class Probe
{
    static partial void DiskTests(string[] args)
    {
        string path=Path.Combine("QA","Work","Saves",Guid.NewGuid().ToString("N"));
        var files=new GameFiles(path,rules);
        Check(GameFiles.Latest(files.All())==-1 && files.All().All(x=>!x.Present),"empty slots");
        bool collision=false;
        using(var lease=files.OwnSlot(2))
        {
            try{using var again=files.OwnSlot(2);}
            catch(IOException){collision=true;}
        }
        Check(collision,"one writer");
        var profile=new Profile{id="guest0",alias="Искатель Костя"};
        files.Write(profile);
        var prefs=new PlayerSettings();prefs.Preset(2);prefs.Bind(7,"LeftShift");
        prefs.toggleCrouch=true;prefs.sensitivity=.37f;prefs.radio=.27f;prefs.micEnabled=false;
        files.Write(prefs);
        var keys=files.ReadOptions().value;
        Check(keys.keys[6]=="LeftCtrl" && keys.keys[7]=="LeftShift" && keys.toggleCrouch && keys.quality==2 &&
            keys.sensitivity==.37f && keys.radio==.27f && keys.micEnabled==false,"persistent options + swap");
        var sim=Fresh(20183);
        var r=sim.Run;var p=sim.Players[0];
        r.radio=true;r.level=4;p.record.hp=83.125;p.record.upgrades[2]=3;p.record.charge=.6478;p.record.seals=6;
        p.Bag.Add(r.New(Kind.Soup,2),5);p.Bag.Add(r.New(Kind.Soup,2),5);
        var weapon=r.New(Kind.Staff,2,School.Rage);weapon.weapon.level=18;
        p.Bag.Add(weapon,5);sim.Store.arms.Add(r.New(Kind.Staff,3,School.Heal));
        sim.Store.relics[3]=r.New(Kind.Relic,2);
        sim.Store.capacity[0]+=2;sim.Store.supplies[29]=r.New(Kind.Potion,4);
        sim.Store.press=r.New(Kind.Staff,1,School.Poison);
        sim.Shop.price[3]+=7;sim.Shop.soupPrice[0]+=4;sim.Shop.ready[6]=r.New(Kind.Soup,0);
        sim.Scatter(r.New(Kind.Potion,1),p.p+.204f*V.Up,staticItem:true);
        var guest=sim.Join(new Profile{id="other",alias="Саша"});
        guest.record.team=3;guest.record.upgrades[0]=1;guest.record.hp=25.53;
        sim.Leave(guest.Id);
        sim.Save();
        files.Write(0,sim.state.game);
        files.Write(1,Fresh().state.game);files.Write(2,Fresh(422).state.game);
        var saved=files.Open(0);
        Check(saved.Available && saved.status==FileStatus.Current && GameFiles.Latest(files.All())==2,"three files");
        var restored=new Simulation(rules);restored.Load(saved.value,profile);
        guest=restored.Join(new Profile{id="other",alias="Саша"});
        Near(guest.record.hp,25.53,"other player HP");Near(restored.Players[0].record.hp,83.125,"host HP");
        Check(guest.record.team==3 && guest.record.upgrades[0]==1 &&
            restored.Players[0].Held.id==weapon.id && restored.Players[0].Held.weapon.level==18 &&
            restored.Players[0].Bag.slots[1].Count==2 && restored.Run.radio && restored.Run.level==4,"player state");
        Check(JsonConvert.SerializeObject(restored.Shop)==JsonConvert.SerializeObject(sim.Shop) &&
            JsonConvert.SerializeObject(restored.Store)==JsonConvert.SerializeObject(sim.Store),"exact stock, contents, prices, press, arms and props");
        var damaged=files.Open(1).value;
        damaged.run.store.floor.Add(new Drop{item=damaged.run.records[0].bag.slots[0].Top});
        bool thrown=false;
        try{files.Write(1,damaged);}
        catch(InvalidDataException){thrown=true;}
        Check(thrown && files.Open(1).Available,"reject duplicate without touching slot");
        var otherSlot=files.Open(1).value;otherSlot.run.coins=242;files.Write(1,otherSlot);
        Check(files.Open(1).value.run.coins==242,"rotate backup");
        File.WriteAllText(files.SlotPath(1),"BAD");
        var backup=files.Open(1);
        Check(backup.status==FileStatus.Recovered && backup.value.run.coins==600,"read previous");
        files.Write(1,backup.value);
        Check(files.Open(1).status==FileStatus.Current,"primary repaired");
        File.WriteAllBytes(files.SlotPath(1),new byte[]{0,12,98});File.WriteAllText(GameFiles.CopyOf(files.SlotPath(1)),"?");
        Check(files.Open(1).status==FileStatus.Damaged && files.Open(0).Available && files.Open(2).Available,"damage isolated");
        files.Write(1,Fresh(1039).state.game,true);
        Check(files.Open(1).Available,"manual replacement");
        var other=files.Open(1).value;
        other.lobby.title="После замены";files.Write(1,other,true);
        string primary=files.SlotPath(1);
        var bytes=File.ReadAllBytes(primary);bytes[bytes.Length-7]^=1;File.WriteAllBytes(primary,bytes);
        Check(files.Open(1).status==FileStatus.Recovered && files.Open(1).value.lobby.title=="После замены","new slot has own backup");
        files.Retire(1);
        Check(!files.Open(1).Present && Directory.GetFiles(Path.Combine(files.root,"Archive"),"*",SearchOption.AllDirectories).Length>=4,"archive");
        string newest=files.SlotPath(2);
        var changed=File.ReadAllText(newest).Replace("ABYSS 1 RUN","ABYSS 4 RUN");
        File.WriteAllText(newest,changed,new UTF8Encoding(false));
        Check(files.Open(2).status==FileStatus.Newer,"do not load future data");
        thrown=false;
        try{files.Write(2,other);}
        catch(InvalidDataException){thrown=true;}
        Check(thrown && File.ReadAllText(newest)==changed,"do not overwrite future data");

        int writes=0;var sw=Stopwatch.StartNew();
        sim.Checkpoint+=data=>{files.Write(0,data);writes++;};
        sim.CollectionChanged+=who=>{profile.skins=who.skins;files.Write(profile);};
        var defaults=rules.factory.treasureChance;
        rules.factory.treasureChance=Enumerable.Repeat(100,5).ToArray();
        PushButton(sim,p);sim.Advance(3.25+10+rules.test.doorSeconds+.125);
        rules.factory.treasureChance=defaults;
        Land(sim);
        var before=files.Open(0).value;
        Check(writes==1 && before.run.level==4 && before.run.trips==1 && before.run.store.floor.Count==0 &&
            before.run.store.press==null && before.run.store.arms.Count==2 && before.run.store.supplies.Count(o=>o!=null)==3,"predeparture tidy snapshot");
        sim.state.enemies.Clear();var c=sim.Raid.boxes.First();
        StartLock(sim,c,p);
        for(int i=1;i<c.Need(rules);i++)Unlatch(sim,c,p);
        sim.Raid.dice=new Dice(SeedFor(3));Unlatch(sim,c,p);
        Check(files.ReadProfile().value.skins==3 && files.ReadProfile().value.alias==profile.alias,"skin independent");
        sim.Raid.coins+=136;sim.Hurt(p,24);
        p.raidSeals=9;p.Bag.Take();
        Check(!sim.Save() && writes==1,"cannot overwrite from factory");
        var restarted=new Simulation(rules);restarted.Load(files.Open(0).value,files.ReadProfile().value);
        var host=restarted.Players.First();
        Check(!restarted.Away && restarted.Run.coins==600 && host.record.seals==6 && host.skins==3 &&
            host.Held.id==weapon.id && host.Held.weapon.level==18 && host.record.hp==83.125,"clean resume");
        sim.Raid.powered=true;PushButton(sim,p);sim.Advance(12+rules.test.doorSeconds+.1);Land(sim);
        var after=files.Open(0).value;
        Check(writes==2 && after.run.level==5 && after.run.coins==736 && after.run.records[0].seals==15 && after.run.records[0].bag.Held==null,"award saved");
        PushButton(sim,p);sim.Advance(3.25+10+rules.test.doorSeconds+.13);Land(sim);
        sim.Raid.coins=9999;sim.Die(p);sim.Advance(2.84);Land(sim);
        var failure=files.Open(0).value;
        Check(writes==4 && failure.run.level==5 && failure.run.coins==662 && failure.run.records[0].seals==15 &&
            failure.run.records[0].hp==1 && failure.run.records[0].bag.slots.All(slot=>slot.Count==0) &&
            failure.run.radio && files.ReadProfile().value.skins==3,"failed save");
        sw.Stop();
        Check(!Directory.EnumerateFiles(files.root,"*.pending").Any(),"no unfinished writes");
        Console.WriteLine("3 slots, backups, corruption, skins, prices, equipment, abort and next success/wipe OK | "+writes+" pre/post checkpoints");
        PersistTests(args);
    }
    static partial void PersistTests(string[] args);
}
