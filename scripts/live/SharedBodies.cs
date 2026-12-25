using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Il2CppInterop.Common;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Runtime;

// The native code behind the game's methods, read from the running game (nothing is changed).
//
// Report(log): which Harmony targets of the running mods share their machine code with other methods. The linker keeps
//              one copy of identical functions, so a patch on such a target fires for all of them. Takes about 2 s.
// Symbols(file): the address of every method, for scripts/callers.py and a disassembler.
//
// Copy this file next to Live/Live.cs and call it from Body(): SharedBodies.Report(Log);
// Do it on a dedicated server too: that build is compiled separately.
public static class SharedBodies
{
    static string Text(IntPtr p) => p == IntPtr.Zero ? "" : Marshal.PtrToStringAnsi(p);

    // Every method of the game, by the address of its code.
    public static unsafe Dictionary<IntPtr, List<string>> All()
    {
        var all = new Dictionary<IntPtr, List<string>>();
        uint n = 0;
        var assemblies = IL2CPP.il2cpp_domain_get_assemblies(IL2CPP.il2cpp_domain_get(), ref n);
        for (var i = 0; i < n; i++)
        {
            var image = IL2CPP.il2cpp_assembly_get_image(assemblies[i]);
            var count = IL2CPP.il2cpp_image_get_class_count(image);
            for (uint c = 0; c < count; c++)
            {
                var type = IL2CPP.il2cpp_image_get_class(image, c);
                if (type == IntPtr.Zero) continue;
                var it = IntPtr.Zero;
                IntPtr m;
                while ((m = IL2CPP.il2cpp_class_get_methods(type, ref it)) != IntPtr.Zero)
                {
                    var code = UnityVersionHandler.Wrap((Il2CppMethodInfo*)m).MethodPointer;
                    if (code == IntPtr.Zero) continue;
                    if (!all.TryGetValue(code, out var l)) all[code] = l = new List<string>();
                    l.Add(Text(IL2CPP.il2cpp_class_get_name(type)) + "." + Text(IL2CPP.il2cpp_method_get_name(m)));
                }
            }
        }
        return all;
    }

    // Everything that has the code of this game method, itself included. Null: a managed method, not one of the game's.
    public static unsafe List<string> Of(Dictionary<IntPtr, List<string>> all, MethodBase target)
    {
        var field = Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(target);
        if (field == null) return null;
        var code = UnityVersionHandler.Wrap((Il2CppMethodInfo*)(IntPtr)field.GetValue(null)).MethodPointer;
        return all.GetValueOrDefault(code) ?? new List<string>();
    }

    public static void Report(Action<object> log)
    {
        var all = All();
        log($"{all.Values.Sum(l => l.Count)} methods, {all.Count} bodies");
        foreach (var target in HarmonyLib.Harmony.GetAllPatchedMethods().ToList())
        {
            var name = target.DeclaringType?.Name + "." + target.Name;
            if (Of(all, target) is { Count: > 1 } l) log($"SHARED by {l.Count}: {name} = {string.Join(", ", l.Where(x => x != name).Take(8))}");
        }
        log("every other target has a body of its own");
    }

    // One line per method: its offset in GameAssembly.dll, a tab, Type.Method.
    public static void Symbols(string file)
    {
        var dll = Process.GetCurrentProcess().Modules.Cast<ProcessModule>().First(x => x.ModuleName == "GameAssembly.dll");
        var from = dll.BaseAddress.ToInt64();
        using var w = new StreamWriter(file);
        foreach (var (code, names) in All().OrderBy(x => x.Key.ToInt64()))
        {
            var at = code.ToInt64() - from;
            if (at > 0 && at < dll.ModuleMemorySize) foreach (var name in names.Take(3)) w.Write($"{at:x}\t{name}\n");
        }
    }
}
