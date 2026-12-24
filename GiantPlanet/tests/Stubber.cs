using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

/// <summary>
/// Copies the game's assemblies to a scratch folder and rewrites the copies so they run outside Unity:
/// native Unity calls return defaults, crash reporting does nothing, and nothing is written to the
/// player's own Klei folder. The installed game is only read.
/// </summary>
static class Stubber
{
    public static void Prepare(string gameDir, string outDir)
    {
        string data = Path.Combine(gameDir, "OxygenNotIncluded_Data");
        string managed = Path.Combine(data, "Managed");
        Directory.CreateDirectory(outDir);
        File.Copy(Path.Combine(data, "Plugins", "x86_64", "SimDLL.dll"), Path.Combine(outDir, "SimDLL.dll"), true);

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(managed);
        foreach (string file in Directory.GetFiles(managed, "*.dll"))
        {
            string name = Path.GetFileName(file);
            if (name.StartsWith("System") || name.StartsWith("Mono.") || name is "mscorlib.dll" or "netstandard.dll")
                continue;
            string target = Path.Combine(outDir, name);
            bool unity = name.StartsWith("Unity");
            if (!unity && !name.StartsWith("Assembly-CSharp"))
            {
                File.Copy(file, target, true);
                continue;
            }
            using var asm = AssemblyDefinition.ReadAssembly(file, new ReaderParameters { AssemblyResolver = resolver });
            // The game assigns keys to these fields by reflection, which .NET refuses for readonly ones.
            foreach (FieldDefinition f in asm.MainModule.GetTypes().SelectMany(t => t.Fields))
                if (f.IsStatic && f.FieldType.Name == "LocString") f.IsInitOnly = false;
            foreach (TypeDefinition type in asm.MainModule.GetTypes())
                foreach (MethodDefinition m in type.Methods)
                {
                    string full = type.FullName + "." + m.Name;
                    if (full == "UnityEngine.Application.get_streamingAssetsPath")
                        Return(m, Path.Combine(data, "StreamingAssets").Replace('\\', '/'));
                    else if (full is "UnityEngine.Application.get_persistentDataPath" or "UnityEngine.Application.get_consoleLogPath"
                             or "Util.RootFolder" or "Util.CacheFolder" or "Util.GetKleiRootPath")
                        Return(m, outDir.Replace('\\', '/'));
                    else if (full is "DlcManager.CheckPlatformSubscription" or "DlcManager.IsContentSettingEnabled")
                        Return(m, true);
                    else if (full is "ElementsAudio.GetConfigForElement" or "UnityEngine.Debug.LogException")
                        ReturnDefault(m);
                    else if (type.FullName == "UnityEngine.Gradient" && m.HasBody && !m.IsConstructor) // element colours
                        ReturnDefault(m);
                    else if (type.FullName == "KCrashReporter" && m.HasBody && !m.IsConstructor)
                        ReturnDefault(m);
                    else if (unity && m.IsInternalCall)
                    {
                        m.ImplAttributes &= ~MethodImplAttributes.InternalCall;
                        ReturnDefault(m);
                    }
                }
            asm.Write(target);
        }
    }

    static ILProcessor Fresh(MethodDefinition m)
    {
        m.ImplAttributes &= ~MethodImplAttributes.InternalCall;
        m.Body = new MethodBody(m) { InitLocals = true };
        return m.Body.GetILProcessor();
    }

    static void Return(MethodDefinition m, string value) { var il = Fresh(m); il.Emit(OpCodes.Ldstr, value); il.Emit(OpCodes.Ret); }
    static void Return(MethodDefinition m, bool value) { var il = Fresh(m); il.Emit(value ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0); il.Emit(OpCodes.Ret); }

    static void ReturnDefault(MethodDefinition m)
    {
        var il = Fresh(m);
        if (m.ReturnType.MetadataType != MetadataType.Void)
        {
            if (m.ReturnType.IsByReference)
            {
                il.Emit(OpCodes.Ldnull);
                il.Emit(OpCodes.Throw);
                return;
            }
            if (m.ReturnType is ArrayType array)
            {
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Newarr, array.ElementType);
                il.Emit(OpCodes.Ret);
                return;
            }
            var v = new VariableDefinition(m.ReturnType);
            m.Body.Variables.Add(v);
            il.Emit(OpCodes.Ldloc, v);
        }
        il.Emit(OpCodes.Ret);
    }
}
