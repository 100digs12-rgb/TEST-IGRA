using System;
using System.IO;
using System.Linq;
using Abyss.Core;

internal static partial class Probe
{
    static Rules rules;
    static int checks;
    static void Check(bool test, string what)
    {
        if (!test) throw new Exception(what);
        checks++;
    }

    static void Main(string[] args)
    {
        rules=Rules.Load(key=>File.ReadAllText(Path.Combine("Unity/Assets/Resources/Data",key+".json")));
        Check(rules.player.step_hz==120 && rules.player.locker.@base[1]==100,"balance");
        Check(rules.layout.At("Lift").Equals(new V(1.25f,0,6.5f)),"axes");
        Console.WriteLine($"Data OK | {rules.barriers.Length} volumes | {rules.layout.LiftButton} | {rules.layout.Shelf("Stores",29)}");
        if(Array.IndexOf(args,"quick")>=0)LoopTests(args);
        else Tests(args);
        Console.WriteLine("Passed " + checks);
    }
    static partial void Tests(string[] args);
}
