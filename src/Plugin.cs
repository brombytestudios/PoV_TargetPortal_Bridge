// PoV TargetPortal Bridge: laesst TargetPortal bei Erzen und Barren genauso wirken wie Valheims Portale unter Path of
// Valheiman. Die Regel selbst (Craft-Option "Ore Portals" + Boss des Bioms) bleibt PoVs; TargetPortal fragt sie mit
// "Ignore item teleport restrictions = Default" schon ab. Das Plugin ergaenzt nur, was an TargetPortal vorbeilief:
//  1. Tooltip: PoVs Meta-Zeile "Not teleportable" an Erz/Barren zeigt den echten Stand (Postfix ItemTooltip.Build).
//  2. Meldung: beim gesperrten Zielklick statt "$msg_noteleport" der Grund (Prefix Player.Message, nur im Zielklick).
//  3. Maut und Craft-Aufgaben: PoVs eigene Prefix/Finalizer von TeleportWorld.Teleport laufen um TargetPortals
//     Zielklick, mit dem Portal, durch das der Spieler gegangen ist (Prefix TeleportWorldTrigger.OnTriggerEnter).
//  4. Diagnose: einmal je Start alle nicht teleportierbaren Items mit PoVs Boss-Zuordnung ins Log.
// Entwurf: Docs\PoVTargetPortal.md. PoV und TargetPortal nur per Reflection/Harmony.
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\PoVTargetPortal\Build-PoVTargetPortal.ps1
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

[assembly: InternalsVisibleTo("PoVTargetPortalTest")]

namespace Senfdeckel.PoVTargetPortal
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(PovGuid, BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(TpGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class PoVTargetPortalPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.povtargetportal";
        public const string PluginName = "PoV TargetPortal Bridge";
        public const string PluginVersion = "1.0.0";
        public const string PovGuid = "treextr.pathofvalheiman";
        public const string TpGuid = "org.bepinex.plugins.targetportal";

        static ManualLogSource log;
        static ConfigEntry<bool> cfgTip, cfgMsg, cfgToll, cfgCargo, cfgList;
        static readonly HashSet<string> failed = new HashSet<string>();
        static FieldInfo triggerPortal;      // TeleportWorldTrigger.m_teleportWorld (privat)
        static TeleportWorld lastPortal;     // Portal, durch das der lokale Spieler zuletzt gegangen ist
        static bool inClick, msgOn, tollOn, cargoOn;
        static string okHex, badHex;

        bool listed;
        float nextCheck, dbSeenAt = -1f;

        void Awake()
        {
            log = Logger;
            cfgTip = Config.Bind("General", "Tooltip", true,
                "Shows on ore and metal bars whether they may go through a portal (Ore Portals craft option + boss of their biome).");
            cfgMsg = Config.Bind("General", "Reason message", true,
                "When TargetPortal refuses a trip because of ore, says why instead of the plain 'you can't teleport' message.");
            cfgToll = Config.Bind("General", "Ore portal toll with TargetPortal", true,
                "Lets Path of Valheiman take its ore portal toll on TargetPortal trips, as on normal portals.");
            cfgCargo = Config.Bind("General", "Craft tasks with TargetPortal", true,
                "Counts Path of Valheiman's 'carry ore through a portal' craft tasks on TargetPortal trips, as on normal portals.");
            cfgList = Config.Bind("General", "Log ore list", true,
                "Writes once per start every item a portal refuses, with the boss Path of Valheiman ties it to, into the log.");

            Assembly pov = PluginAssembly(PovGuid), tp = PluginAssembly(TpGuid);
            if (pov == null) { log.LogError(PluginName + ": Path of Valheiman nicht gefunden - abgeschaltet."); return; }
            Dictionary<string, List<string>> missing = Api.Bind(pov, tp);
            foreach (KeyValuePair<string, List<string>> kv in missing)
                if (kv.Value.Count > 0 && (kv.Key != "click" || tp != null))
                    log.LogWarning(PluginName + ": fehlt fuer '" + kv.Key + "': " + string.Join(", ", kv.Value.ToArray()));
            if (!Api.Ok("core")) { log.LogError(PluginName + ": PoVs Erz-Regel nicht gefunden - abgeschaltet."); cfgList = null; return; }

            var h = new Harmony(PluginGuid);
            var parts = new List<string>();
            if (cfgTip.Value && Api.Ok("tip") && Patch(h, "ItemTooltip.Build", Api.Build, null, "BuildPostfix", null)) parts.Add("Tooltip");

            bool click = tp != null && Api.Ok("click");
            if (tp == null) log.LogInfo(PluginName + ": TargetPortal nicht geladen - nur Tooltip und Liste.");
            msgOn = click && cfgMsg.Value && Api.Ok("msg");
            tollOn = click && cfgToll.Value && Api.Ok("toll");
            cargoOn = click && cfgCargo.Value && Api.Ok("cargo");
            if (msgOn || tollOn || cargoOn)
            {
                if (!Patch(h, "TargetPortal Map.HandlePortalClick", Api.Click, "ClickPrefix", null, "ClickFinalizer")) msgOn = tollOn = cargoOn = false;
                if (msgOn) msgOn = Patch(h, "Player.Message", AccessTools.Method(typeof(Player), "Message"), "MessagePrefix", null, null);
                if (tollOn || cargoOn)
                {
                    triggerPortal = AccessTools.Field(typeof(TeleportWorldTrigger), "m_teleportWorld");
                    bool ok = triggerPortal != null &&
                              Patch(h, "TeleportWorldTrigger.OnTriggerEnter", AccessTools.Method(typeof(TeleportWorldTrigger), "OnTriggerEnter"), "TriggerPrefix", null, null);
                    if (!ok) log.LogWarning(PluginName + ": Portal nicht feststellbar - keine Maut und keine Craft-Aufgaben bei TargetPortal.");
                    tollOn &= ok; cargoOn &= ok;
                }
                if (msgOn) parts.Add("Meldung");
                if (tollOn) parts.Add("Maut");
                if (cargoOn) parts.Add("Craft-Aufgaben");
            }
            log.LogInfo(PluginName + " " + PluginVersion + ": PoV " + Version(PovGuid) + ", TargetPortal " + (tp != null ? Version(TpGuid) : "-") +
                        "; aktiv: " + (parts.Count > 0 ? string.Join(", ", parts.ToArray()) : "nichts") + ".");
        }

        static Assembly PluginAssembly(string guid)
        {
            PluginInfo pi;
            return Chainloader.PluginInfos.TryGetValue(guid, out pi) && pi != null && pi.Instance != null ? pi.Instance.GetType().Assembly : null;
        }

        static string Version(string guid)
        {
            PluginInfo pi;
            return Chainloader.PluginInfos.TryGetValue(guid, out pi) && pi != null ? pi.Metadata.Version.ToString() : "?";
        }

        static bool Patch(Harmony h, string what, MethodBase target, string prefix, string postfix, string finalizer)
        {
            if (target == null) { log.LogWarning(PluginName + ": " + what + " nicht gefunden."); return false; }
            try
            {
                HarmonyMethod pre = prefix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(PoVTargetPortalPlugin), prefix));
                if (pre != null && prefix == "TriggerPrefix") pre.priority = Priority.First;   // vor TargetPortals Prefix (gibt false zurueck)
                h.Patch(target, pre,
                        postfix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(PoVTargetPortalPlugin), postfix)), null,
                        finalizer == null ? null : new HarmonyMethod(AccessTools.Method(typeof(PoVTargetPortalPlugin), finalizer)), null);
                return true;
            }
            catch (Exception e) { log.LogError(PluginName + ": Patch " + what + ": " + e); return false; }
        }

        static void Fail(string where, Exception e)
        {
            if (failed.Add(where)) log.LogError(PluginName + ": " + where + ": " + e.GetBaseException());
        }

        // ---- PoV-Abfragen (Reflection) ----

        static bool HasNode()
        {
            return (bool)Api.Has.Invoke(null, new object[] { Api.PortalMetal });
        }

        // PoVs Boss-Schluessel fuer ein Prefab (z. B. "defeated_gdking"), null = PoV kennt keinen (nie durch ein Portal).
        static string BossKey(string prefab)
        {
            if (string.IsNullOrEmpty(prefab)) return null;
            object[] a = { prefab, null };
            return (bool)Api.TryBoss.Invoke(null, a) ? a[1] as string : null;
        }

        static bool Slain(string key)
        {
            return (bool)Api.Slain.Invoke(null, new object[] { key });
        }

        static string BossDisplay(string key)
        {
            var names = Api.BossName.GetValue(null) as Dictionary<string, string>;
            string token;
            if (names == null || key == null || !names.TryGetValue(key, out token)) return null;
            return Localization.instance != null ? Localization.instance.Localize(token) : token;
        }

        static bool CfgOn(FieldInfo f)
        {
            if (f == null) return false;
            var ce = f.GetValue(null) as ConfigEntry<bool>;
            return ce != null && ce.Value;
        }

        static float Fee()
        {
            if (Api.Fee == null) return 0f;
            try { return (float)Api.Fee.GetValue(null, null); }
            catch (Exception) { return 0f; }
        }

        static string HexOf(FieldInfo f, string fallback)
        {
            try { if (f != null) return ColorUtility.ToHtmlStringRGB((Color)f.GetValue(null)); }
            catch (Exception) { }
            return fallback;
        }

        static string PrefabOf(ItemDrop.ItemData item)
        {
            return item != null && item.m_dropPrefab != null ? item.m_dropPrefab.name : null;
        }

        // ---- 1. Tooltip ----

        static void BuildPostfix(object __result, ItemDrop.ItemData item)
        {
            if (__result == null || item == null || item.m_shared == null || item.m_shared.m_teleportable) return;
            if (Player.m_localPlayer == null) return;
            try
            {
                string key = BossKey(PrefabOf(item));
                if (key == null) return;                                   // kein Erz/Barren in PoVs Sinn: Zeile bleibt
                var meta = Api.ModelMeta.GetValue(__result) as IList;
                if (meta == null) return;
                object row = null;
                foreach (object c in meta)
                    if (c != null && (Api.CoreToken.GetValue(c) as string) == Status.NoTeleportToken) { row = c; break; }
                if (row == null) return;
                bool anything = CfgOn(Api.Anything), bossFree = anything || CfgOn(Api.AnyTime);
                bool node = HasNode(), bossOk = anything || Slain(key);   // Slain beachtet "no boss required" selbst
                bool pass = node && bossOk;
                if (okHex == null) { okHex = HexOf(Api.Good, Status.OkHex); badHex = HexOf(Api.Bad, Status.BadHex); }
                Api.CoreLabel.SetValue(row, Status.Colored(Status.TipText(node, bossOk, bossFree, BossDisplay(key), Fee()), pass ? okHex : badHex));
                if (pass) Api.CoreToken.SetValue(row, Status.PassToken);   // ohne Sperr-Icon
            }
            catch (Exception e) { Fail("Tooltip", e); }
        }

        // ---- 2./3. TargetPortals Zielklick ----

        static void TriggerPrefix(TeleportWorldTrigger __instance, object[] __args)
        {
            try
            {
                Player me = Player.m_localPlayer;
                Collider c = __args != null && __args.Length > 0 ? __args[0] as Collider : null;
                if (me == null || c == null || c.GetComponent<Player>() != me) return;
                lastPortal = triggerPortal.GetValue(__instance) as TeleportWorld;
            }
            catch (Exception e) { Fail("Portal merken", e); }
        }

        static void ClickPrefix(out int __state)
        {
            __state = 0;   // Bit 1: im Zielklick, 2: Maut scharf, 4: Craft-Aufgaben scharf
            try
            {
                if (!(bool)Api.Teleporting.GetValue(null)) return;   // normaler Kartenklick, kein Portal offen
                inClick = true; __state = 1;
                if (tollOn && lastPortal != null) { Api.TollPrefix.Invoke(null, new object[] { lastPortal }); __state |= 2; }
                if (cargoOn) { Api.CargoPrefix.Invoke(null, null); __state |= 4; }
            }
            catch (Exception e) { Fail("Zielklick (vorher)", e); }
        }

        static void ClickFinalizer(int __state)
        {
            if (__state == 0) return;
            inClick = false;
            try
            {
                if ((__state & 2) != 0) Api.TollFinalizer.Invoke(null, null);
                if ((__state & 4) != 0) Api.CargoFinalizer.Invoke(null, null);
            }
            catch (Exception e) { Fail("Zielklick (nachher)", e); }
        }

        static void MessagePrefix(Player __instance, ref string msg)
        {
            if (!inClick || msg != "$msg_noteleport" || __instance == null || __instance != Player.m_localPlayer) return;
            try
            {
                string why = Reason(__instance);
                if (!string.IsNullOrEmpty(why)) msg = why;
            }
            catch (Exception e) { Fail("Meldung", e); }
        }

        // Grund der Sperre; null = keinen gefunden (z. B. Erz im Rucksack), dann bleibt Valheims Meldung.
        static string Reason(Player p)
        {
            Inventory inv = p.GetInventory();
            if (inv == null) return null;
            if (HasNode()) return Api.WhyBlocked.Invoke(null, new object[] { inv }) as string;   // PoVs eigener Text
            foreach (ItemDrop.ItemData it in inv.GetAllItems())
            {
                if (it == null || it.m_shared == null || it.m_shared.m_teleportable) continue;
                if (BossKey(PrefabOf(it)) == null) continue;
                string name = Localization.instance != null ? Localization.instance.Localize(it.m_shared.m_name) : it.m_shared.m_name;
                return Status.NoNodeMessage(name);
            }
            return null;
        }

        // ---- 4. Diagnose-Liste ----

        void Update()
        {
            if (listed || cfgList == null || !cfgList.Value || Time.time < nextCheck) return;
            nextCheck = Time.time + 5f;
            ObjectDB db = ObjectDB.instance;
            if (db == null || db.m_items == null || db.m_items.Count == 0 || ZNetScene.instance == null) { dbSeenAt = -1f; return; }
            if (dbSeenAt < 0f) { dbSeenAt = Time.time; return; }
            if (Time.time - dbSeenAt < 10f) return;   // Mods tragen ihre Items nach; kurz warten
            listed = true;
            try
            {
                var items = new List<KeyValuePair<string, string>>();
                foreach (GameObject go in db.m_items)
                {
                    if (go == null) continue;
                    ItemDrop d = go.GetComponent<ItemDrop>();
                    if (d == null || d.m_itemData == null || d.m_itemData.m_shared == null || d.m_itemData.m_shared.m_teleportable) continue;
                    if (d.m_itemData.m_shared.m_toolTier >= 1000) continue;   // laesst Valheim nie durch, auch nicht mit PoV
                    items.Add(new KeyValuePair<string, string>(go.name, BossKey(go.name)));
                }
                List<string> lines = Status.OreList(items);
                log.LogInfo(PluginName + ": " + items.Count + " Items, die ein Portal ablehnt (PoV-Boss-Schluessel; never = PoV laesst sie nie durch):");
                foreach (string l in lines) log.LogInfo("  [Ore list] " + l);
            }
            catch (Exception e) { Fail("Erz-Liste", e); }
        }
    }
}
