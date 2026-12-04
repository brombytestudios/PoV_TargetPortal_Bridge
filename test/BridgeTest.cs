// Offline-Pruefung von PoV TargetPortal Bridge. Startet nichts vom Spiel.
// Bauen und Aufruf: Tools\PoVTargetPortal\Build-PoVTargetPortal.ps1 -Test
// Aufruf von Hand: PoVTargetPortalTest.exe <Plugin-DLL> <PoV 6.0.16> <PoV 7.0.2> <TargetPortal server> <TargetPortal server-pov7> <Suchordner...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Senfdeckel.PoVTargetPortal;

public static class BridgeTest
{
    static readonly List<string> dirs = new List<string>();
    static int bad, cases;

    static int Main(string[] args)
    {
        dirs.Add(Path.GetDirectoryName(Path.GetFullPath(args[0])));
        for (int i = 1; i < args.Length; i++) dirs.Add(Directory.Exists(args[i]) ? args[i] : Path.GetDirectoryName(Path.GetFullPath(args[i])));
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { Body(args[1], args[2], args[3], args[4]); }
        catch (Exception e) { Ok(false, "Ausnahme: " + e); }
        System.Console.WriteLine(cases + " Faelle, " + bad + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static void Ok(bool ok, string what) { cases++; if (!ok) bad++; System.Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what); }

    static void Eq(string got, string want, string what) { Ok(got == want, what + " (" + (got ?? "null") + ")"); }

    static string Show(IEnumerable<string> xs) { return "[" + string.Join(", ", xs.ToArray()) + "]"; }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Body(string pov6, string pov7, string tp6, string tp7)
    {
        System.Console.WriteLine("Tooltip-Text");
        Eq(Status.TipText(true, true, false, "The Elder", 0.25f), "Teleportable (Ore Portals + The Elder defeated) · portal keeps 25%", "Tip_Pass_WithToll");
        Eq(Status.TipText(true, true, false, "The Elder", 0f), "Teleportable (Ore Portals + The Elder defeated)", "Tip_Pass_NoToll");
        Eq(Status.TipText(true, true, true, null, 0.25f), "Teleportable (Ore Portals) · portal keeps 25%", "Tip_Pass_NoBossNeeded");
        Eq(Status.TipText(false, true, false, "Moder", 0.25f), "Not teleportable: needs Ore Portals (crafting tree)", "Tip_NoNode");
        Eq(Status.TipText(false, true, true, null, 0.25f), "Not teleportable: needs Ore Portals (crafting tree)", "Tip_NoNode_NoBossNeeded");
        Eq(Status.TipText(true, false, false, "Bonemass", 0.25f), "Not teleportable until Bonemass is defeated", "Tip_NoBoss");
        Eq(Status.TipText(false, false, false, "Yagluth", 0.25f), "Not teleportable: needs Ore Portals (crafting tree) and Yagluth defeated", "Tip_NoNodeNoBoss");
        Eq(Status.TipText(true, false, false, null, 0.25f), "Not teleportable until the master of that land is defeated", "Tip_UnknownBossName");
        Eq(Status.TipText(true, false, false, "", 0.25f), "Not teleportable until the master of that land is defeated", "Tip_EmptyBossName");

        System.Console.WriteLine("Maut");
        Eq(Status.FeeText(0.25f), "portal keeps 25%", "Fee_Quarter");
        Eq(Status.FeeText(0.125f), "portal keeps 13%", "Fee_RoundsHalfUp");
        Eq(Status.FeeText(0f), null, "Fee_Zero_Null");
        Eq(Status.FeeText(0.004f), null, "Fee_BelowOnePercent_Null");
        Eq(Status.FeeText(1f), "portal keeps 100%", "Fee_All");

        System.Console.WriteLine("Meldung und Farbe");
        Eq(Status.NoNodeMessage("Copper ore"), "Copper ore needs Ore Portals (crafting tree) to go through a portal.", "Msg_NoNode");
        Eq(Status.NoNodeMessage(null), "This ore needs Ore Portals (crafting tree) to go through a portal.", "Msg_NoNode_NoName");
        Eq(Status.Colored("Teleportable", "B7CD8B"), "<color=#B7CD8B>Teleportable</color>", "Colored");
        Eq(Status.Colored("x", null), "<color=#" + Status.BadHex + ">x</color>", "Colored_NullHex_FallsBackToBad");

        System.Console.WriteLine("Erz-Liste");
        var items = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("TinOre", "defeated_gdking"),
            new KeyValuePair<string, string>("CopperOre", "defeated_gdking"),
            new KeyValuePair<string, string>("FooOre", null),
            new KeyValuePair<string, string>("IronOre", "defeated_bonemass"),
            new KeyValuePair<string, string>("CopperOre", "defeated_gdking"),
        };
        List<string> lines = Status.OreList(items);
        Ok(lines.SequenceEqual(new[] { "defeated_bonemass: IronOre", "defeated_gdking: CopperOre, TinOre", "never: FooOre" }),
           "OreList_GroupsSortsNeverLast " + Show(lines));
        Ok(Status.OreList(new List<KeyValuePair<string, string>>()).Count == 0, "OreList_Empty");

        System.Console.WriteLine("Bindung (Reflection)");
        Type fake = typeof(Fake);
        Ok(Is(Api.Find(fake, N('M', "Foo", "Int32", "String")), "Foo", 2), "Find_PicksOverloadByParamNames");
        Ok(Is(Api.Find(fake, N('M', "Foo", "String")), "Foo", 1), "Find_OneParamOverload");
        Ok(Is(Api.Find(fake, N('M', "Out", "String", "String&")), "Out", 2), "Find_OutParam");
        Ok(Is(Api.Find(fake, N('M', "Bar", "Inner")), "Bar", 1), "Find_NestedParamShortName");
        Ok(Is(Api.Find(fake, N('M', "None")), "None", 0), "Find_NoParams");
        Ok(Api.Find(fake, N('M', "Foo", "Double")) == null, "Find_WrongParams_Null");
        Ok(Api.Find(fake, N('F', "X")) is FieldInfo, "Find_Field");
        Ok(Api.Find(fake, N('P', "Y")) is PropertyInfo, "Find_Property");
        Ok(Api.Find(fake, N('F', "Nope")) == null, "Find_MissingField_Null");
        Ok(Api.Find(typeof(FakeEnum), N('E', "Second")) is FieldInfo, "Find_EnumValue");
        Ok(Api.Find(typeof(FakeEnum), N('E', "Third")) == null, "Find_MissingEnumValue_Null");
        Ok(Api.Find(fake, N('E', "X")) == null, "Find_EnumOnNonEnum_Null");

        System.Console.WriteLine("Bindungstabelle gegen die echten DLLs (Mono.Cecil)");
        foreach (string[] pair in new[] { new[] { "PoV 6.0.16", pov6 }, new[] { "PoV 7.0.2", pov7 } })
        {
            List<string> miss = CecilMissing(pair[1], Api.Needs.Where(n => n.Asm == 'P'));
            Ok(miss.Count == 0, "Needs_AllIn " + pair[0] + " (" + Api.Needs.Count(n => n.Asm == 'P') + " Zeilen, fehlt " + Show(miss) + ")");
        }
        foreach (string[] pair in new[] { new[] { "TargetPortal (server)", tp6 }, new[] { "TargetPortal (server-pov7)", tp7 } })
        {
            List<string> miss = CecilMissing(pair[1], Api.Needs.Where(n => n.Asm == 'T'));
            Ok(miss.Count == 0, "Needs_AllIn " + pair[0] + " (" + Api.Needs.Count(n => n.Asm == 'T') + " Zeilen, fehlt " + Show(miss) + ")");
        }
        List<string> bogus = CecilMissing(pov6, new[] { new Need('P', "core", "PassiveTree.Conveniences+PortalOre", 'M', "TryBoss", new[] { "String" }) });
        Ok(bogus.Count == 1, "Needs_Check_CatchesWrongSignature");
        List<string> bogusEnum = CecilMissing(pov6, new[] { new Need('P', "core", "PassiveTree.Stat", 'E', "NoSuchStat", null) });
        Ok(bogusEnum.Count == 1, "Needs_Check_CatchesMissingEnumValue");
        Ok(Api.Needs.All(n => Api.Parts.Contains(n.Part)), "Needs_KnownParts");

        // Laufzeit-Bindung gegen die echten DLLs: offline laden nur Methoden mit Valheim-Parametern nicht
        // (ItemData, Inventory, TeleportWorld); deren Signatur prueft Needs_AllIn oben.
        Dictionary<string, List<string>> missing = Api.Bind(Assembly.LoadFrom(pov6), Assembly.LoadFrom(tp6));
        var valheimTyped = new HashSet<string>(Api.Needs.Where(n => n.Params != null && n.Params.Any(x => x == "ItemData" || x == "Inventory" || x == "TeleportWorld"))
                                                        .Select(n => n.ToString()));
        List<string> offline = missing.Values.SelectMany(x => x).Distinct().ToList();
        Ok(offline.All(valheimTyped.Contains), "Bind_OfflineOnPov6016 (offline nicht ladbar: " + Show(offline) + ")");
        Ok(Api.Has != null && Api.PortalMetal != null && Api.TryBoss != null && Api.Slain != null && Api.BossName != null, "Bind_SetsCore");
        Ok(Api.Ok("core") && Api.Ok("click") && Api.Ok("cargo"), "Bind_PartsOkOffline (core, click, cargo)");
        Ok(Api.Teleporting != null && Api.Click != null && Api.CargoPrefix != null && Api.CargoFinalizer != null, "Bind_SetsTargetPortalAndCargo");
        Ok(Api.Fee != null && Api.AnyTime != null && Api.Anything != null && Api.Good != null && Api.Bad != null, "Bind_SetsOptional");
        Ok(Api.PortalMetal != null && Convert.ToInt32(Api.PortalMetal) == 229, "Bind_PortalMetalIs229 (" + Api.PortalMetal + ")");

        Dictionary<string, List<string>> noTp = Api.Bind(Assembly.LoadFrom(pov6), null);
        Ok(!Api.Ok("click") && noTp["click"].Count == 2 && Api.Ok("core"), "Bind_WithoutTargetPortal_OnlyClickMissing " + Show(noTp["click"]));
    }

    static Need N(char kind, string name, params string[] ps) { return new Need('P', "core", "Fake", kind, name, ps); }

    static bool Is(MemberInfo m, string name, int ps)
    {
        MethodInfo mi = m as MethodInfo;
        return mi != null && mi.Name == name && mi.GetParameters().Length == ps;
    }

    // Prueft Zeilen der Bindungstabelle per Mono.Cecil (ohne Typen zu laden).
    static List<string> CecilMissing(string dll, IEnumerable<Need> needs)
    {
        var rp = new ReaderParameters { ReadingMode = ReadingMode.Deferred };
        ModuleDefinition mod = ModuleDefinition.ReadModule(dll, rp);
        var types = new Dictionary<string, TypeDefinition>();
        foreach (TypeDefinition t in mod.GetTypes()) types[t.FullName.Replace('/', '+')] = t;
        var miss = new List<string>();
        foreach (Need n in needs)
        {
            TypeDefinition td;
            bool ok = types.TryGetValue(n.Type, out td);
            if (ok && n.Kind == 'F') ok = td.Fields.Any(f => f.Name == n.Name);
            else if (ok && n.Kind == 'E') ok = td.IsEnum && td.Fields.Any(f => f.Name == n.Name && f.IsStatic);
            else if (ok && n.Kind == 'P') ok = td.Properties.Any(p => p.Name == n.Name && p.GetMethod != null);
            else if (ok) ok = td.Methods.Count(me => me.Name == n.Name &&
                                               me.Parameters.Select(p => p.ParameterType.Name).SequenceEqual(n.Params)) == 1;
            if (!ok) miss.Add(n.ToString());
        }
        return miss;
    }

    static Assembly Resolve(object s, ResolveEventArgs e)
    {
        string name = new AssemblyName(e.Name).Name + ".dll";
        foreach (string d in dirs)
        {
            string hit = null;
            try { foreach (string f in Directory.GetFiles(d, name, SearchOption.AllDirectories)) { hit = f; break; } }
            catch (Exception) { }
            if (hit != null) return Assembly.LoadFrom(hit);
        }
        return null;
    }

    public enum FakeEnum { First, Second }

    public class Fake
    {
        public class Inner { }
        public int X;
        public static string Y { get { return ""; } }
        public void Foo(string a) { }
        public static void Foo(int a, string b) { }
        static bool Out(string a, out string b) { b = a; return true; }
        static void None() { }
        void Bar(Inner i) { }
    }
}
