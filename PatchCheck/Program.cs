using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

/// <summary>Args: the game's Managed folder, then a built mod DLL. Exit code 0 when everything holds.</summary>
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
        Run(modDll);
        Console.WriteLine(failures == 0 ? "ALL OK" : failures + " FAILED");
        return failures == 0 ? 0 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(string modDll)
    {
        var mod = Assembly.LoadFrom(modDll);
        var harmony = new Harmony("check");
        foreach (var type in mod.GetTypes().Where(t => t.GetCustomAttributes(typeof(HarmonyPatch), false).Any()))
            Try("patch applies: " + type.Name, () =>
            {
                try { if (harmony.CreateClassProcessor(type).Patch().Count == 0) throw new Exception("nothing patched"); }
                // The game's Harmony builds and installs the patched method, then records it with BinaryFormatter,
                // which modern .NET no longer has. Reaching the recording step means the patch itself was accepted.
                catch (HarmonyException e) when (e.InnerException is PlatformNotSupportedException
                    && e.InnerException.StackTrace.Contains("HarmonySharedState.UpdatePatchInfo")) { }
            });

        // Compiling a method fails if a game class, method or field it uses is gone or has changed.
        // Delegates have no code of their own to compile.
        foreach (var type in mod.GetTypes().Where(t => !t.ContainsGenericParameters && !typeof(Delegate).IsAssignableFrom(t)))
            Try("every method compiles: " + type.FullName, () =>
            {
                foreach (var m in type.GetMethods(AccessTools.allDeclared).Cast<MethodBase>().Concat(type.GetConstructors(AccessTools.allDeclared)))
                    if (!m.IsAbstract && !m.ContainsGenericParameters)
                        RuntimeHelpers.PrepareMethod(m.MethodHandle);
            });

        // Game members looked up by name and kept in a static field: null means the name is wrong.
        foreach (var type in mod.GetTypes().Where(t => !t.ContainsGenericParameters))
            foreach (var f in type.GetFields(AccessTools.allDeclared).Where(f => f.IsStatic && typeof(MemberInfo).IsAssignableFrom(f.FieldType)))
                Try($"game member found: {type.Name}.{f.Name}", () =>
                {
                    if (f.GetValue(null) == null) throw new Exception("not found");
                });
    }

    private static void Try(string what, Action action)
    {
        try { action(); Console.WriteLine("ok   " + what); }
        catch (Exception e) { Console.WriteLine("FAIL " + what + "\n     " + e); failures++; }
    }
}
