// Was PoV TargetPortal Bridge von Path of Valheiman und TargetPortal braucht, als Tabelle. Die Laufzeit-Bindung sucht
// Methoden ueber Namen und die Kurznamen der Parameter-Typen (Type.Name, z. B. "String&", "ItemData"). Der Offline-Test
// prueft dieselbe Tabelle per Mono.Cecil gegen PoV 6.0.16, PoV 7.0.2 und TargetPortal 1.2.7.
// Teile: core (ohne geht nichts), tip (Tooltip), click (TargetPortals Zielklick), msg (Begruendung), toll (Maut),
// cargo (PoV-Craft-Aufgaben "Carry ... through a portal"), opt (Config-Werte und Farben, fehlen sie, gilt ein Ersatz).
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Senfdeckel.PoVTargetPortal
{
    internal sealed class Need
    {
        public readonly char Asm;           // 'P' Path of Valheiman, 'T' TargetPortal
        public readonly string Part, Type, Name;
        public readonly char Kind;          // 'M' Methode, 'F' Feld, 'P' Property, 'E' Enum-Wert
        public readonly string[] Params;    // nur 'M': Kurznamen der Parameter-Typen

        public Need(char asm, string part, string type, char kind, string name, string[] ps)
        {
            Asm = asm; Part = part; Type = type; Kind = kind; Name = name; Params = ps ?? new string[0];
        }

        public override string ToString()
        {
            return Type + "." + Name + (Kind == 'M' ? "(" + string.Join(",", Params) + ")" : "");
        }
    }

    internal static class Api
    {
        internal const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        const string Conv = "PassiveTree.Conveniences", Ore = Conv + "+PortalOre", OreTp = Ore + "+TeleportWorld_Teleport",
            Cargo = "PassiveTree.CraftQuestCargo+Portal", Tip = "PassiveTree.UI.ItemTooltip", Model = Tip + "+Model", Core = Tip + "+Core",
            Refined = "PassiveTree.UI.RefinedUI", PovPlugin = "PassiveTree.Plugin", Stat = "PassiveTree.Stat", Map = "TargetPortal.Map";

        internal static readonly string[] Parts = { "core", "tip", "click", "msg", "toll", "cargo", "opt" };

        static Need P(string part, string type, char kind, string name, params string[] ps) { return new Need('P', part, type, kind, name, ps); }
        static Need T(string part, string type, char kind, string name, params string[] ps) { return new Need('T', part, type, kind, name, ps); }

        internal static readonly Need[] Needs =
        {
            P("core", Conv, 'M', "Has", "Stat"), P("core", Stat, 'E', "PortalMetal"),
            P("core", Ore, 'M', "TryBoss", "String", "String&"), P("core", Ore, 'M', "Slain", "String"), P("core", Ore, 'F', "BossName"),
            P("tip", Tip, 'M', "Build", "ItemData"), P("tip", Model, 'F', "Meta"), P("tip", Core, 'F', "Token"), P("tip", Core, 'F', "Label"),
            T("click", Map, 'M', "HandlePortalClick", "GetPortal"), T("click", Map, 'F', "Teleporting"),
            P("msg", Ore, 'M', "WhyBlocked", "Inventory"),
            P("toll", OreTp, 'M', "Prefix", "TeleportWorld"), P("toll", OreTp, 'M', "Finalizer"),
            P("cargo", Cargo, 'M', "Prefix"), P("cargo", Cargo, 'M', "Finalizer"),
            P("opt", Ore, 'P', "Fee"), P("opt", PovPlugin, 'F', "PortalOreAnyTime"), P("opt", PovPlugin, 'F', "PortalAnything"),
            P("opt", Refined, 'F', "Good"), P("opt", Tip, 'F', "Bad"),
        };

        internal static MethodInfo Has, TryBoss, Slain, Build, Click, WhyBlocked, TollPrefix, TollFinalizer, CargoPrefix, CargoFinalizer;
        internal static FieldInfo BossName, ModelMeta, CoreToken, CoreLabel, Teleporting, AnyTime, Anything, Good, Bad;
        internal static PropertyInfo Fee;
        internal static object PortalMetal;   // Wert von PassiveTree.Stat.PortalMetal (229)

        static Dictionary<string, List<string>> lastMissing = new Dictionary<string, List<string>>();

        // Bindet alle Zeilen; Rueckgabe: je Teil die fehlenden Zeilen (leer = Teil vollstaendig). tp darf null sein.
        internal static Dictionary<string, List<string>> Bind(Assembly pov, Assembly tp)
        {
            var missing = new Dictionary<string, List<string>>();
            foreach (string p in Parts) missing[p] = new List<string>();
            var got = new Dictionary<string, MemberInfo>();
            foreach (Need n in Needs)
            {
                Assembly a = n.Asm == 'T' ? tp : pov;
                MemberInfo m = null;
                try { m = a == null ? null : Find(a.GetType(n.Type, false), n); }
                catch (Exception) { }
                if (m != null) got[n.Type + "." + n.Name] = m;
                else missing[n.Part].Add(n.ToString());
            }
            Has = Get<MethodInfo>(got, Conv, "Has");
            FieldInfo pm = Get<FieldInfo>(got, Stat, "PortalMetal");
            PortalMetal = null;
            try { if (pm != null) PortalMetal = pm.GetValue(null); }
            catch (Exception) { missing["core"].Add(Stat + ".PortalMetal (Wert)"); }
            TryBoss = Get<MethodInfo>(got, Ore, "TryBoss");
            Slain = Get<MethodInfo>(got, Ore, "Slain");
            BossName = Get<FieldInfo>(got, Ore, "BossName");
            Build = Get<MethodInfo>(got, Tip, "Build");
            ModelMeta = Get<FieldInfo>(got, Model, "Meta");
            CoreToken = Get<FieldInfo>(got, Core, "Token");
            CoreLabel = Get<FieldInfo>(got, Core, "Label");
            Click = Get<MethodInfo>(got, Map, "HandlePortalClick");
            Teleporting = Get<FieldInfo>(got, Map, "Teleporting");
            WhyBlocked = Get<MethodInfo>(got, Ore, "WhyBlocked");
            TollPrefix = Get<MethodInfo>(got, OreTp, "Prefix");
            TollFinalizer = Get<MethodInfo>(got, OreTp, "Finalizer");
            CargoPrefix = Get<MethodInfo>(got, Cargo, "Prefix");
            CargoFinalizer = Get<MethodInfo>(got, Cargo, "Finalizer");
            Fee = Get<PropertyInfo>(got, Ore, "Fee");
            AnyTime = Get<FieldInfo>(got, PovPlugin, "PortalOreAnyTime");
            Anything = Get<FieldInfo>(got, PovPlugin, "PortalAnything");
            Good = Get<FieldInfo>(got, Refined, "Good");
            Bad = Get<FieldInfo>(got, Tip, "Bad");
            lastMissing = missing;
            return missing;
        }

        // Teil vollstaendig gebunden (laut letztem Bind)?
        internal static bool Ok(string part)
        {
            List<string> l;
            return lastMissing.TryGetValue(part, out l) && l.Count == 0;
        }

        static T Get<T>(Dictionary<string, MemberInfo> got, string type, string name) where T : MemberInfo
        {
            MemberInfo m;
            return got.TryGetValue(type + "." + name, out m) ? m as T : null;
        }

        // Sucht das Member einer Zeile auf dem Typ; null, wenn es fehlt oder nicht eindeutig ist.
        internal static MemberInfo Find(Type t, Need n)
        {
            if (t == null) return null;
            if (n.Kind == 'E') return t.IsEnum ? t.GetField(n.Name, BindingFlags.Public | BindingFlags.Static) : null;
            if (n.Kind == 'F') return t.GetField(n.Name, All);
            if (n.Kind == 'P')
            {
                PropertyInfo p = t.GetProperty(n.Name, All);
                return p != null && p.GetGetMethod(true) != null ? p : null;
            }
            MethodInfo hit = null;
            foreach (MethodInfo m in t.GetMethods(All))
            {
                if (m.Name != n.Name || m.DeclaringType != t) continue;
                ParameterInfo[] ps;
                try { ps = m.GetParameters(); }
                catch (Exception) { continue; }   // Parameter-Typ laedt nicht: nicht diese Ueberladung
                if (ps.Length != n.Params.Length) continue;
                bool same = true;
                for (int i = 0; i < ps.Length && same; i++) same = ps[i].ParameterType.Name == n.Params[i];
                if (!same) continue;
                if (hit != null) return null;      // nicht eindeutig
                hit = m;
            }
            return hit;
        }
    }
}
