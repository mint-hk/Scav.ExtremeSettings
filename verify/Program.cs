using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Scav.ExtremeSettings.Patcher;

internal static class Program
{
    private static int Main(string[] args)
    {
        var game = args.Length == 0 ? @"C:\Program Files (x86)\Steam\steamapps\common\Casualties Unknown Demo" : args[0];
        typeof(Paths).GetMethod("SetExecutablePath", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { game + @"\CasualtiesUnknown.exe", game + @"\BepInEx", game + @"\CasualtiesUnknown_Data\Managed", null });
        using (var assembly = AssemblyDefinition.ReadAssembly(game + @"\CasualtiesUnknown_Data\Managed\Assembly-CSharp.dll"))
        {
            ExtremeSettingsPatcher.Patch(assembly);
            var cctor = assembly.MainModule.Types.First(t => t.FullName == "RunSettings").Methods.First(m => m.IsConstructor && m.IsStatic);
            var expected = new Dictionary<string, float[]>(StringComparer.Ordinal)
            {
                { "baselootdensity", new[] { 0f, 10f } },
                { "lootmultiplier", new[] { 0f, 10f } },
                { "basetrapdensity", new[] { 0f, 10f } },
                { "trapincrease", new[] { 0f, 10f } },
                { "timelimit", new[] { 1f, 1440f } },
                { "xpgain", new[] { 0f, 20f } },
                { "metabolismrate", new[] { 0.01f, 10f } },
                { "healingrate", new[] { 0.01f, 10f } },
                { "fracturepain", new[] { 0f, 10f } },
                { "bleedrate", new[] { 0.01f, 10f } },
                { "infectionspeed", new[] { 0.01f, 10f } },
                { "infectionchance", new[] { 0f, 10f } },
                { "fibrillationrate", new[] { 0.01f, 10f } },
                { "moodnormalizationrate", new[] { 0f, 10f } },
                { "bonuslimbarmor", new[] { 0f, 20f } },
                { "staminaregen", new[] { 0.01f, 10f } },
                { "attackdamage", new[] { 0.01f, 20f } },
                { "minigamehandshake", new[] { 0f, 10f } },
                { "sleepcyclespeed", new[] { 0.01f, 10f } },
                { "encumbrancecap", new[] { 0.01f, 20f } },
                { "traderchance", new[] { 0f, 100f } },
                { "traderitemamount", new[] { 0.01f, 10f } },
                { "traderrepoffset", new[] { -500f, 500f } },
                { "itemdecayrate", new[] { 0f, 10f } },
                { "lockpickprecision", new[] { 0.01f, 10f } },
                { "layermodifierchance", new[] { 0f, 100f } },
                { "timebetweenearthquakes", new[] { 0.01f, 20f } },
                { "temperatureoffset", new[] { -200f, 200f } },
                { "oreamount", new[] { 0f, 10f } }
            };
            if (expected.Count != 29) throw new Exception("Verifier expected-setting list is incomplete.");
            foreach (var pair in expected) Verify(cctor, pair.Key, pair.Value[0], pair.Value[1]);
        }
        Console.WriteLine("Static IL verification passed for all 29 configured float settings.");
        return 0;
    }

    private static void Verify(MethodDefinition method, string key, float minimum, float maximum)
    {
        var il = method.Body.Instructions;
        var keyIndex = il.Select((x, i) => new { x, i }).First(x => x.x.OpCode == OpCodes.Ldstr && (string)x.x.Operand == key).i;
        var rangeIndex = il.Select((x, i) => new { x, i }).First(x => x.i > keyIndex && x.i < keyIndex + 20 && x.x.OpCode == OpCodes.Newobj && ((MethodReference)x.x.Operand).DeclaringType.FullName == "RangeF").i;
        if ((float)il[rangeIndex - 2].Operand != minimum || (float)il[rangeIndex - 1].Operand != maximum)
            throw new Exception(key + " did not receive expected constants.");
    }
}
