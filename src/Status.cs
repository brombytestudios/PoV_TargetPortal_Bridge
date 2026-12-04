// Texte und reine Logik von PoV TargetPortal Bridge (ohne Spiel testbar, siehe test\BridgeTest.cs).
// Englisch wie alle Mod-Texte; Wortwahl angelehnt an PoV ("Ore Portals", "goes through a portal").
using System;
using System.Collections.Generic;

namespace Senfdeckel.PoVTargetPortal
{
    internal static class Status
    {
        internal const string Node = "Ore Portals";
        internal const string NoTeleportToken = "$item_noteleport";   // Valheims Tooltip-Zeile, PoV macht daraus eine Meta-Zeile
        internal const string PassToken = "senfdeckel.portal-ok";      // unbekannter Token: PoV zeichnet kein Sperr-Icon davor
        internal const string OkHex = "B7CD8B";                        // PoV RefinedUI.Good (Ersatz, falls nicht lesbar)
        internal const string BadHex = "D86854";                       // PoV ItemTooltip.Bad (Ersatz, falls nicht lesbar)
        const string NoBossName = "the master of that land";           // wie PoV, wenn der Boss-Name fehlt

        internal static string Boss(string name)
        {
            return string.IsNullOrEmpty(name) ? NoBossName : name;
        }

        // "portal keeps 25%" fuer PoVs Config "Ore portal toll"; unter 1 % keine Angabe.
        internal static string FeeText(float fee)
        {
            int pct = (int)Math.Round(fee * 100.0, MidpointRounding.AwayFromZero);
            return pct > 0 ? "portal keeps " + pct + "%" : null;
        }

        // Meta-Zeile am Erz bzw. Barren. node = Craft-Option "Ore Portals" gewaehlt; bossOk = Boss besiegt (oder per PoV-Config
        // nicht noetig); bossFree = PoV-Config verlangt keinen Boss; boss = Anzeigename; fee = Anteil, den das Portal behaelt.
        internal static string TipText(bool node, bool bossOk, bool bossFree, string boss, float fee)
        {
            if (node && bossOk)
            {
                string s = bossFree ? "Teleportable (" + Node + ")" : "Teleportable (" + Node + " + " + Boss(boss) + " defeated)";
                string f = FeeText(fee);
                return f == null ? s : s + " · " + f;
            }
            if (bossOk) return "Not teleportable: needs " + Node + " (crafting tree)";
            if (node) return "Not teleportable until " + Boss(boss) + " is defeated";
            return "Not teleportable: needs " + Node + " (crafting tree) and " + Boss(boss) + " defeated";
        }

        // Meldung beim Zielklick in TargetPortal, wenn die Craft-Option fehlt (mit Option nimmt das Plugin PoVs eigenen Text).
        internal static string NoNodeMessage(string itemName)
        {
            return (string.IsNullOrEmpty(itemName) ? "This ore" : itemName) + " needs " + Node + " (crafting tree) to go through a portal.";
        }

        internal static string Colored(string text, string hex)
        {
            return "<color=#" + (string.IsNullOrEmpty(hex) ? BadHex : hex) + ">" + text + "</color>";
        }

        // Diagnose-Liste: Prefab -> Boss-Schluessel (null = PoV laesst es nie durch). Je Schluessel eine Zeile, "never" zuletzt.
        internal static List<string> OreList(IEnumerable<KeyValuePair<string, string>> items)
        {
            var groups = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> kv in items)
            {
                string key = kv.Value ?? "￿never";   // sortiert ans Ende
                SortedSet<string> set;
                if (!groups.TryGetValue(key, out set)) { set = new SortedSet<string>(StringComparer.Ordinal); groups[key] = set; }
                set.Add(kv.Key);
            }
            var lines = new List<string>();
            foreach (KeyValuePair<string, SortedSet<string>> g in groups)
                lines.Add(g.Key.TrimStart('￿') + ": " + string.Join(", ", new List<string>(g.Value).ToArray()));
            return lines;
        }
    }
}
