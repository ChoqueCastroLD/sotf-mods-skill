using System.Diagnostics;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;

// Finds what makes the game crash minutes later, on the way to the title screen or while a world loads: Unity then walks
// through everything its objects refer to (Resources.UnloadUnusedAssets), and a single reference to memory that was
// thrown away ends the game in native code. This walks the same way, but looks before it steps, and names what it finds.
// Nothing is changed. It takes about 10 s with a world loaded, and the game stands still meanwhile.
//
//   dead       points at memory that is no object any more, or one of another kind. The path says whose it is.
//   unwatched  a field of a class made by the interop layer ([RegisterTypeInIl2Cpp], SonsSdk's own components). The garbage
//              collector doesn't look into those: what nothing else refers to is thrown away. Keep it in a static list
//              (what you already keep is listed here too).
//
// Copy this file next to Live/Live.cs and call it from Body(): DeadRefs.Report(Log);
// Run it after a first load, after a second one in the same session, and after ten minutes of play.
// The two offsets of Il2CppClass belong to this version of Unity (2022.2): if every object is reported, they have moved.
public static unsafe class DeadRefs
{
    const int ClassSelf = 0x78, ClassFlags = 0x135, HasReferences = 0x20;

    sealed record Slot(int Offset, long Type, string Name);

    sealed class Kind
    {
        public string Name;
        public bool Array;
        public bool ByValue;      // an array of structs
        public int Size;          // of one element
        public Slot[] Slots;      // where the references are: in the object, or in one element
    }

    static readonly Dictionary<long, Kind> Kinds = new();
    static readonly Dictionary<long, bool> Classes = new();
    static readonly Dictionary<(long Want, long Is), bool> Fits = new();

    public static void Report(Action<object> log, int most = 40)
    {
        var watch = Stopwatch.StartNew();
        MapMemory();
        var all = new List<(long Object, int From, int Slot)>(1 << 20);
        var seen = new HashSet<long>(1 << 20);
        foreach (var x in Resources.FindObjectsOfTypeAll<MonoBehaviour>()) if (x is not null && seen.Add((long)x.Pointer)) all.Add(((long)x.Pointer, -1, 0));
        foreach (var x in Resources.FindObjectsOfTypeAll<ScriptableObject>()) if (x is not null && seen.Add((long)x.Pointer)) all.Add(((long)x.Pointer, -1, 0));
        var dead = new Dictionary<string, (int N, string Path)>();
        var unwatched = new Dictionary<string, (int N, string Path)>();
        long references = 0;

        void Note(Dictionary<string, (int N, string Path)> where, string what, Func<string> path) =>
            where[what] = where.TryGetValue(what, out var had) ? (had.N + 1, had.Path) : (1, path());

        // How one gets there from a component or an asset.
        string Path(int i)
        {
            var s = "";
            for (var n = 0; i >= 0 && n < 14; n++)
            {
                var (o, from, slot) = all[i];
                if (from < 0) return $"{Of(o).Name} '{NameOf(o)}'" + s;
                var k = Of(all[from].Object);
                var step = k.Array ? $"[{slot / Math.Max(1, k.Slots.Length)}]" + (k.ByValue ? "." + k.Slots[slot % k.Slots.Length].Name : "") : "." + k.Slots[slot].Name;
                s = $"{step}<{Of(o).Name}>" + s;
                i = from;
            }
            return "..." + s;
        }

        void Step(int from, int slot, long to, Slot field, string owner)
        {
            if (to == 0) return;
            references++;
            string wrong = null;
            if (!Readable(to, 16)) wrong = "points nowhere";
            else if (!IsClass(ClassOf(to))) wrong = "is no object any more";
            else if (!IsA(field.Type, ClassOf(to)) && !Wider(field.Type, ClassOf(to))) wrong = $"should be {ClassName(field.Type)} and is {ClassName(ClassOf(to))}";
            if (wrong != null) Note(dead, $"{owner}.{field.Name} {wrong}", () => Path(from));
            else if (seen.Add(to)) all.Add((to, from, slot));
        }

        for (var i = 0; i < all.Count; i++)
        {
            var o = all[i].Object;
            var k = Of(o);
            if (k.Slots.Length == 0) continue;
            if (!k.Array)
            {
                var blind = (*(byte*)(ClassOf(o) + ClassFlags) & HasReferences) == 0;
                for (var s = 0; s < k.Slots.Length; s++)
                {
                    var to = *(long*)(o + k.Slots[s].Offset);
                    if (blind && to != 0) Note(unwatched, $"{k.Name}.{k.Slots[s].Name}", () => Path(i));
                    Step(i, s, to, k.Slots[s], k.Name);
                }
                continue;
            }
            var length = *(int*)(o + 0x18);
            if (length < 0 || length > 50_000_000 || length > 0 && !Readable(o + 0x20, 8)) { Note(dead, $"{k.Name} has a strange length", () => Path(i)); continue; }
            for (var e = 0; e < length; e++)
                for (var s = 0; s < k.Slots.Length; s++)
                    Step(i, e * k.Slots.Length + s, *(long*)(o + 0x20 + (long)e * k.Size + k.Slots[s].Offset), k.Slots[s], k.Name);
        }

        log($"DeadRefs: {all.Count} objects, {references} references, {dead.Values.Sum(x => x.N)} dead, {watch.ElapsedMilliseconds} ms");
        foreach (var (what, x) in dead.OrderByDescending(x => x.Value.N).Take(most)) log($"  dead {x.N} x {what} | {x.Path}");
        foreach (var (what, x) in unwatched.OrderByDescending(x => x.Value.N).Take(most)) log($"  unwatched {x.N} x {what} | {x.Path}");
    }

    // ---- what an object is ----

    static long ClassOf(long o) => *(long*)o & ~1L;
    static Kind Of(long o) => KindOf(ClassOf(o));

    static string NameOf(long o)
    {
        var u = new UnityEngine.Object((IntPtr)o);
        return u ? u.name : "destroyed";
    }

    static string ClassName(long k)
    {
        var name = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name((IntPtr)k));
        var outer = IL2CPP.il2cpp_class_get_declaring_type((IntPtr)k);
        return outer != IntPtr.Zero ? ClassName((long)outer) + "." + name : name;
    }

    static bool IsClass(long k)
    {
        if (Classes.TryGetValue(k, out var y)) return y;
        y = Readable(k, 0x140) && *(long*)(k + ClassSelf) == k;
        if (y) Classes[k] = true;
        return y;
    }

    static bool IsA(long want, long k)
    {
        if (!Fits.TryGetValue((want, k), out var y)) Fits[(want, k)] = y = IL2CPP.il2cpp_class_is_assignable_from((IntPtr)want, (IntPtr)k);
        return y;
    }

    // A list of colliders may hold an array of components: Unity fills lists that way itself.
    static bool Wider(long want, long k) =>
        IL2CPP.il2cpp_class_get_rank((IntPtr)want) > 0 && IL2CPP.il2cpp_class_get_rank((IntPtr)k) > 0 &&
        IsA((long)IL2CPP.il2cpp_class_get_element_class((IntPtr)k), (long)IL2CPP.il2cpp_class_get_element_class((IntPtr)want));

    static Kind KindOf(long k)
    {
        if (Kinds.TryGetValue(k, out var x)) return x;
        Kinds[k] = x = new Kind { Name = ClassName(k), Array = IL2CPP.il2cpp_class_get_rank((IntPtr)k) > 0 };
        var slots = new List<Slot>();
        if (x.Array)
        {
            var element = IL2CPP.il2cpp_class_get_element_class((IntPtr)k);
            x.ByValue = IL2CPP.il2cpp_class_is_valuetype(element);
            uint align = 0;
            x.Size = x.ByValue ? IL2CPP.il2cpp_class_value_size(element, ref align) : 8;
            if (x.ByValue) Fields((long)element, -16, "", slots, 0);
            else slots.Add(new Slot(0, (long)element, "item"));
        }
        else if (x.Name != "String") Fields(k, 0, "", slots, 0);
        x.Slots = slots.ToArray();
        return x;
    }

    // The offsets of everything a class refers to, also inside its structs.
    static void Fields(long k, int add, string before, List<Slot> l, int depth)
    {
        for (var c = (IntPtr)k; c != IntPtr.Zero && depth < 6; c = IL2CPP.il2cpp_class_get_parent(c))
        {
            var it = IntPtr.Zero;
            for (IntPtr f; (f = IL2CPP.il2cpp_class_get_fields(c, ref it)) != IntPtr.Zero;)
            {
                if ((IL2CPP.il2cpp_field_get_flags(f) & 0x10) != 0) continue; // static
                var type = IL2CPP.il2cpp_field_get_type(f);
                var offset = (int)IL2CPP.il2cpp_field_get_offset(f) + add;
                var name = before + Marshal.PtrToStringAnsi(IL2CPP.il2cpp_field_get_name(f));
                switch (IL2CPP.il2cpp_type_get_type(type))
                {
                    case 0x0e or 0x12 or 0x14 or 0x1c or 0x1d: // string, class, arrays, object
                        l.Add(new Slot(offset, (long)IL2CPP.il2cpp_class_from_type(type), name));
                        break;
                    case 0x11 or 0x15: // struct, generic
                        var inner = IL2CPP.il2cpp_class_from_type(type);
                        if (!IL2CPP.il2cpp_class_is_valuetype(inner)) l.Add(new Slot(offset, (long)inner, name));
                        else if (!IL2CPP.il2cpp_class_is_enum(inner)) Fields((long)inner, offset - 16, name + ".", l, depth + 1);
                        break;
                }
            }
        }
    }

    // ---- which memory can be read ----

    [StructLayout(LayoutKind.Sequential)]
    struct Region { public long Base, AllocationBase; public int AllocationProtect, Pad; public long Size; public int State, Protect, Type, Pad2; }

    [DllImport("kernel32")] static extern IntPtr VirtualQuery(long address, out Region region, IntPtr size);

    static long[] _from = Array.Empty<long>(), _to = Array.Empty<long>();
    static int _last;

    static void MapMemory()
    {
        var (from, to) = (new List<long>(), new List<long>());
        for (long a = 0x10000; a < 0x7FFFFFFF0000 && VirtualQuery(a, out var r, (IntPtr)sizeof(Region)) != IntPtr.Zero; a = r.Base + r.Size)
        {
            if (r.State != 0x1000 || (r.Protect & 0x101) != 0) continue; // committed, neither closed nor a guard page
            if (to.Count > 0 && to[^1] == r.Base) to[^1] = r.Base + r.Size;
            else { from.Add(r.Base); to.Add(r.Base + r.Size); }
        }
        (_from, _to, _last) = (from.ToArray(), to.ToArray(), 0);
    }

    static bool Readable(long a, int n)
    {
        if (a < 0x10000 || (a & 7) != 0) return false;
        if (a >= _from[_last] && a + n <= _to[_last]) return true;
        var i = Array.BinarySearch(_from, a);
        if (i < 0) i = ~i - 1;
        if (i < 0 || a + n > _to[i]) return false;
        _last = i;
        return true;
    }
}
