using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

/// <summary>Args: the game's Managed folder, then the built mod DLL. Exit code 0 when everything holds.</summary>
internal static class Program
{
    private static int failures;

    private static int Main(string[] args)
    {
        string managed = args[0], modDll = Path.GetFullPath(args[1]);
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string file = Path.Combine(managed, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        Run(managed, modDll);
        Console.WriteLine(failures == 0 ? "ALL OK" : failures + " FAILED");
        return failures == 0 ? 0 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(string managed, string modDll)
    {
        var game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll"));
        var mod = Assembly.LoadFrom(modDll);
        var harmony = new Harmony("check");

        var init = AccessTools.Method(game.GetType("CharacterSelectionController"), "InitializeContainers");
        var patch = mod.GetType("BetterPrintingPod.CharacterSelectionController_InitializeContainers_Patch");
        var count = AccessTools.Method(patch, "PackageCount");
        var before = PatchProcessor.GetOriginalInstructions(init);
        var transpiler = AccessTools.Method(patch, "Transpiler");
        var after = ((System.Collections.Generic.IEnumerable<CodeInstruction>)transpiler.Invoke(null, new object[] { before })).ToList();
        Check("both care package count stores are redirected", after.Count(i => i.Calls(count)) == 2);
        Check("2 choices in total instead of 4", !after.Any(i => i.LoadsConstant(4)) && after.Count(i => i.LoadsConstant(2)) == before.Count(i => i.LoadsConstant(2)) + 1);
        foreach (var c in new[] { (0, 0), (1, 1), (2, 1) })
            Check($"rolled {c.Item1} packages -> {c.Item2}", (int)count.Invoke(null, new object[] { c.Item1 }) == c.Item2);


        // Interest points. Bonuses are the game's 7 / 3 / 1 by number of interests.
        var math = AccessTools.Method(mod.GetType("BetterPrintingPod.InterestMath"), "Update");
        void Points(string what, string levels, string from, string to, int removed, string expected)
        {
            var dict = levels.Split(' ').Select(x => x.Split('=')).ToDictionary(x => x[0], x => int.Parse(x[1]));
            math.Invoke(null, new object[] { dict, from.Split(' '), to.Split(' '), removed, new[] { 7, 3, 1 } });
            string got = string.Join(" ", dict.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value));
            Check($"{what}: {got}", got == expected);
        }
        Points("swap keeps the points", "Art=0 Build=10 Dig=0", "Build", "Dig", -1, "Art=0 Build=0 Dig=10");
        Points("swap one of three", "Art=0 Build=4 Dig=3 Str=2", "Str Build Dig", "Str Art Dig", -1, "Art=4 Build=0 Dig=3 Str=2");
        Points("add a second", "Art=0 Build=10", "Build", "Build Art", -1, "Art=3 Build=6");
        Points("remove passes extras on", "Art=5 Build=4", "Build Art", "Build", 1, "Art=0 Build=10");
        Points("remove one of three", "Art=3 Build=1 Dig=1", "Art Build Dig", "Build Dig", 0, "Art=0 Build=4 Dig=4");
        Points("two interests sharing an attribute", "Dig=0 Str=8", "Str Str", "Str Dig", -1, "Dig=3 Str=5");
        Points("swap into a shared attribute", "Dig=4 Str=3", "Str Dig", "Str Str", -1, "Dig=0 Str=7");
        foreach (var type in mod.GetTypes().Where(t => t.GetCustomAttributes(typeof(HarmonyPatch), false).Any()))
            Try("patch applies: " + type.Name, () =>
            {
                try { if (harmony.CreateClassProcessor(type).Patch().Count == 0) throw new Exception("nothing patched"); }
                // The game's Harmony builds and installs the patched method, then records it with BinaryFormatter,
                // which modern .NET no longer has. Reaching the recording step means the patch itself was accepted.
                catch (HarmonyException e) when (e.InnerException is PlatformNotSupportedException
                    && e.InnerException.StackTrace.Contains("HarmonySharedState.UpdatePatchInfo")) { }
            });
        foreach (var name in new[] { "TraitRules", "InterestRules", "InterestMath", "CardRefresh", "ModelSwitch", "ItemRules", "SelectionCards" })
            Try("game members found: " + name, () => RuntimeHelpers.RunClassConstructor(mod.GetType("BetterPrintingPod." + name).TypeHandle));
        var card = game.GetType("CharacterContainer");
        foreach (var f in new[] { "traitHeaderLabel", "description" })
            Check("field exists: " + f, AccessTools.Field(card, f)?.FieldType.Name == "LocText");
        foreach (var name in new[] { "EditorWindow", "TraitEditor", "ItemPicker", "TraitRules", "InterestRules", "InterestMath", "CardRefresh", "ModelSwitch", "ItemRules", "SelectionCards" })
            Try("every method compiles: " + name, () =>
            {
                foreach (var m in mod.GetType("BetterPrintingPod." + name).GetMethods(AccessTools.allDeclared))
                    if (m.IsGenericMethodDefinition)
                        RuntimeHelpers.PrepareMethod(m.MethodHandle, new[] { mod.GetType("BetterPrintingPod.ItemPicker").TypeHandle });
                    else if (!m.IsAbstract) RuntimeHelpers.PrepareMethod(m.MethodHandle);
            });
    }

    private static void Try(string what, Action action)
    {
        try { action(); Check(what, true); }
        catch (Exception e) { Check(what + "\n     " + e, false); }
    }

    private static void Check(string what, bool ok)
    {
        Console.WriteLine((ok ? "ok   " : "FAIL ") + what);
        if (!ok) failures++;
    }
}
