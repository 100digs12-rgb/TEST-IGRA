using System;
using System.Linq;
using System.Diagnostics;
using Abyss.Core;
using Abyss.Inspection;

internal static partial class Probe
{
    static partial void LoopTests(string[] args)
    {
        if(args.Contains("spirits"))SpiritExamples();
        if(args.Contains("recovery"))RecoveryScenarios();
        if(args.Contains("workshop"))FullWorkshop();
        if(args.Contains("locks"))LockExamples();
        if(args.Contains("fight"))FirstFight();
        if(args.Contains("mix"))ScoreTests();
        if(args.Contains("survive"))Survivors();
        if(args.Contains("doors"))Doorway();
        if(args.Contains("tour"))
        {
            int Arg(int n,int d)
            {
                int i=Array.IndexOf(args,"tour")+n;
                return i<args.Length && int.TryParse(args[i],out int v)?v:d;
            }
            int baseSeed=Arg(1,1),count=Arg(2,1),hz=Arg(3,30);
            var timer=Stopwatch.StartNew();
            int success=0;
            for(int seed=baseSeed;seed<baseSeed+count;seed++)
            {
                var sim=Fresh(seed,1);var host=sim.Players[0];
                int saves=0;
                sim.Commit=data=>{SaveIntegrity.Check(data,rules);saves++;return true;};
                var tour=new Traveller(sim,host.Id);
                if(count==1)tour.note=act=>Console.WriteLine(tour.Details());
                try
                {
                    if(count>1 && args.Contains("staff") && !Forecast(sim))continue;
                    foreach(var order in tour.Run(Arg(4,2),!args.Contains("optional"),args.Contains("wipe")))
                    {
                        if(sim.Lift.stage==Passage.Travel)sim.ReportLoaded(host.Id,sim.state.levelSerial,1);
                        if(sim.Now>sim.Ticks(600) || !sim.Command(host.Id,order))throw new Exception("Превышение времени или ввод "+tour.Details());
                        sim.Advance(1d/hz);
                    }
                    Console.WriteLine($"TOUR OK {seed}, {hz}Hz, {sim.state.clock:F2}s, {tour.travelled:F1}m, {tour.goals} objectives, {tour.boxes} boxes, boss {tour.killed}, smith {tour.forged}, {saves} saves");
                    success++;
                    if(tour.forged && args.Contains("one"))break;
                }
                catch(Exception e)
                {
                    if(count==1)throw;
                    Console.WriteLine("TOUR FAIL "+seed+" "+e.Message);
                }
            }
            if(count==1)Check(success==1,"full playthrough");
            Console.WriteLine($"TOUR {success} full runs in {timer.Elapsed.TotalSeconds:F2}s");
        }
        NetTests(args);
    }
    static bool Forecast(Simulation sim)
    {
        var stream=sim.Run.dice;stream.Next();var d=new Dice((int)stream.Next());
        return Loot.Count(rules.factory,ref d,1)>0;
    }
    static partial void NetTests(string[] args);
}
