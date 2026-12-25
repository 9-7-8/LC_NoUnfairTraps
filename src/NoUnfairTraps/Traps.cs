using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace NoUnfairTrapsMod
{
    /// <summary>What happens to one kind of trap (her answer, 2026-12-08, Q38): hidden completely, spawned switched off,
    /// switched off once Company R&amp;D has researched it, or as in the game.</summary>
    internal enum TrapMode { Hide, SpawnOff, CompanyRnD, Vanilla }

    /// <summary>What kind of trap something is, and its Mode setting in its own [Trap: name] section. Vanilla traps are
    /// recognised by their component (Turret, Landmine, SpikeRoofTrap). Other mods' traps are recognised by a known
    /// component (KnownModded, from a survey of the pack) or by being in some level's indoorMapHazards (then named
    /// after the prefab). A setting is bound the first time a trap is seen.</summary>
    internal static class Traps
    {
        internal const string Turrets = "Turrets", Landmines = "Landmines", Spikes = "SpikeRoofTraps", Valves = "SteamValves";
        internal const string CrdGuid = "nine78.companyrnd";
        static readonly Dictionary<string, ConfigEntry<TrapMode>> modes = new Dictionary<string, ConfigEntry<TrapMode>>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<uint, string> byPrefab = new Dictionary<uint, string>();   // NetworkObject.PrefabIdHash -> kind (null = not a trap)
        static readonly Dictionary<int, string> hazardKinds = new Dictionary<int, string>();   // hazard-list prefab's instance id -> kind
        static Func<string, bool> researched;
        static Delegate addUnlock;
        static bool crdChecked, warnedNoCrd;
        internal static bool WarnedNoCrd => warnedNoCrd;

        /// <summary>The traps that have an off state of their own (a turret, mine or spike trap can stand there switched
        /// off). The others can't be "spawned off": for them SpawnOff, and Company R&amp;D once researched, hide them.</summary>
        internal static bool CanSwitchOff(string kind) => kind == Turrets || kind == Landmines || kind == Spikes;

        static string Section(string key) => "Trap: " + key;

        /// <summary>Other mods' trap components: full type name -> (switch name, mod, what it is). Pre-bound at start-up
        /// so they show in LethalConfig before the first landing.</summary>
        internal static readonly Dictionary<string, (string key, string mod, string what)> KnownModded = new Dictionary<string, (string, string, string)>
        {
            // from the survey of the Friends Pack (2026-12-04): see the README's "Traps from other mods"
            ["Bertha"] = ("BigBertha", "Surfaced 1.7.1", "Big Bertha (a giant mine)"),
            ["Seamine"] = ("OldSeamine", "Surfaced 1.7.1", "Old Seamine"),
            ["SCP106.Scripts.SCP106Trap"] = ("SCP106CorrosionTraps", "PSCP106 1.1.4", "SCP-106's corrosion trap (it drops them while it roams)"),
            ["Rats.RatNest"] = ("RatNests", "Rats 1.4.2", "Rat nest (spawns rats)"),
        };

        /// <summary>Other mods' traps with no component of their own, by prefab name -> (switch name, mod, what it is).</summary>
        internal static readonly Dictionary<string, (string key, string mod, string what)> KnownPrefabs = new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["BozorosBananaPeel"] = ("BananaPeels", "Bozoros 3.0.4", "Banana peel (slips and launches you)"),
            ["GullibleWriting"] = ("GullibleWriting", "Bozoros 3.0.4", "Gullible writing on the wall (looking at it launches you)"),
        };

        const string ModesText = " Hide = it never spawns (and copies other mods spawn are removed). SpawnOff = it spawns switched off; hold E at it, or type its code at the terminal, to switch it on. " +
            "CompanyRnD = as in the game until Company R&D researches it, then like SpawnOff. Without Company R&D, CompanyRnD turrets and spike roof traps work as SpawnOff and the rest as in the game (one warning in the log). Vanilla = as in the game. Only the host's setting counts.";

        internal static void BindVanilla()
        {
            ForgetOldSwitches();
            // turrets default to SpawnOff (the owner, 2026-12-12 play night: "the turrets in the modpack should spawn turned off by default")
            Bind(Turrets, "Turret", "Turrets (the game's machine-gun turrets, prefab TurretContainer). Default SpawnOff." + ModesText, TrapMode.SpawnOff);
            Bind(Landmines, "Landmine", "Landmines (the game's, prefab Landmine)." + ModesText);
            Bind(Spikes, "Spike Trap", "Spike roof traps (the game's ceiling-to-floor crushers, prefab SpikeRoofTrapHazard)." + ModesText);
            Bind(Valves, "Steam Valve", "Steam valves (the game's SteamValveHazard; in v81 they fog the room). They have no off state, so SpawnOff (and CompanyRnD once researched) hides them." + ModesText);
            foreach (var k in KnownModded.Values.Concat(KnownPrefabs.Values).GroupBy(v => v.key).Select(g => g.First()))
                Bind(k.key, k.what.Split('(')[0].Trim(), $"{k.what}, from {k.mod}. It has no off state this mod knows, so SpawnOff (and CompanyRnD once researched) hides it." + ModesText);
        }

        /// <summary>0.3.x had one on/off switch per trap in [Traps]; those keys are dropped so the file only shows the modes.</summary>
        static void ForgetOldSwitches()
        {
            try
            {
                var orphans = Traverse.Create(Plugin.Cfg).Property("OrphanedEntries").GetValue<Dictionary<ConfigDefinition, string>>();
                if (orphans == null) return;
                int n = 0;
                foreach (var d in orphans.Keys.Where(d => d.Section == "Traps").ToList()) { orphans.Remove(d); n++; }
                if (n > 0) { Plugin.Cfg.Save(); Plugin.Log.LogInfo($"Dropped {n} old [Traps] on/off switches: each trap now has its own section with a Mode."); }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't drop the old [Traps] switches from the settings file: " + e.Message); }
        }

        /// <summary>Known traps default to CompanyRnD (her answer, Q38). Things found only in a moon's trap list default to
        /// Vanilla: those lists also hold things that aren't traps (a 2026-12-08 run found MedKitMap and DataPC there).
        /// A trap is a Company R&amp;D project only while its Mode is CompanyRnD.</summary>
        static ConfigEntry<TrapMode> Bind(string key, string name, string description, TrapMode def = TrapMode.CompanyRnD)
        {
            if (modes.TryGetValue(key, out var e)) return e;
            e = Plugin.Cfg.Bind(Section(key), "Mode", def, description);
            modes[key] = e;
            names[key] = name;
            if (e.Value == TrapMode.CompanyRnD) AddResearch(key);
            e.SettingChanged += (_, __) => { if (e.Value == TrapMode.CompanyRnD) AddResearch(key); };
            return e;
        }

        /// <summary>Each trap is its own Company R&amp;D project ("Turret Shut-Off"), when Company R&amp;D is installed.</summary>
        static void AddResearch(string key)
        {
            if (!crdChecked)
            {
                crdChecked = true;
                if (Chainloader.PluginInfos.ContainsKey(CrdGuid))
                {
                    try
                    {
                        var api = TypeFinder.Find("CompanyRnD.Api");
                        addUnlock = AccessTools.MethodDelegate<Func<string, string, string, string[], string[], bool>>(AccessTools.Method(api, "AddUnlock"));
                        researched = AccessTools.MethodDelegate<Func<string, bool>>(AccessTools.Method(api, "IsResearched"));
                    }
                    catch (Exception e) { Plugin.Log.LogWarning("Couldn't add the traps to Company R&D's research (CompanyRnD mode works as without it: turrets and spike roof traps off, the rest as in the game): " + e.Message); addUnlock = null; researched = null; }
                }
            }
            if (!(addUnlock is Func<string, string, string, string[], string[], bool> add)) return;
            string many = names[key].EndsWith("s") ? names[key] : names[key] + "s";
            string what = CanSwitchOff(key) ? $"{many} spawn switched off. Hold E at one, or type its code at the terminal, to switch it on." : $"{many} stop spawning.";
            string[] tags = key == Turrets ? new[] { "electronic" } : key == Landmines ? new[] { "explosive" } : key == Spikes ? new[] { "metal" } : new[] { "electronic" };
            string[] items = key == Turrets ? new[] { "Remote", "Disarmed turret" } : key == Landmines ? new[] { "Disarmed landmine" } : null;
            try { add(ResearchId(key), names[key] + " Shut-Off", what, tags, items); }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't add {key} to Company R&D's research: {e.Message}"); }
        }

        internal static string ResearchId(string key) => "nounfairtraps." + key.ToLowerInvariant();

        internal static string[] LiveKeys() => modes.Keys.Select(k => Section(k) + "/Mode").ToArray();

        internal static TrapMode Mode(string kind) => kind != null && Plugin.On && modes.TryGetValue(kind, out var e) ? e.Value : TrapMode.Vanilla;

        /// <summary>Is this trap switched off now: SpawnOff, or CompanyRnD and researched. Without Company R&amp;D, CompanyRnD works as
        /// 0.3 did (her answer Q54, 2026-12-08: "Like 0.3"): turrets and spike roof traps spawn switched off, the rest as in the
        /// game, with one warning in the log.</summary>
        static bool Shut(string kind)
        {
            var m = Mode(kind);
            if (m == TrapMode.SpawnOff) return true;
            if (m != TrapMode.CompanyRnD) return false;
            if (researched == null)
            {
                if (!warnedNoCrd) { warnedNoCrd = true; Plugin.Log.LogWarning("Some traps are set to CompanyRnD, but Company R&D isn't installed: turrets and spike roof traps spawn switched off (as SpawnOff), the rest work as in the game. Set each trap's Mode to choose yourself."); }
                return NoCrdDefault(kind);
            }
            try { return researched(ResearchId(kind)); }
            catch { return false; }   // Company R&D couldn't answer: treated as not researched (asked often, so no log)
        }

        /// <summary>Without Company R&amp;D, a CompanyRnD trap is off only if it's a turret or a spike roof trap (0.3's defaults).</summary>
        internal static bool NoCrdDefault(string kind) => kind == Turrets || kind == Spikes;

        /// <summary>Never spawns: Hide, or switched off but with no off state of its own.</summary>
        internal static bool IsOff(string kind) => kind != null && (Mode(kind) == TrapMode.Hide || (!CanSwitchOff(kind) && Shut(kind)));

        /// <summary>Spawns, then is switched off.</summary>
        internal static bool SpawnsOff(string kind) => kind != null && CanSwitchOff(kind) && Shut(kind);

        internal static string OffList()
        {
            // without Company R&D, say what CompanyRnD means for each trap: turrets and spike roof traps off, the rest as in the game
            bool noCrd = crdChecked && researched == null;
            var list = modes.Where(kv => kv.Value.Value != TrapMode.Vanilla)
                .Select(kv => $"{kv.Key} {kv.Value.Value}" + (noCrd && kv.Value.Value == TrapMode.CompanyRnD ? (NoCrdDefault(kv.Key) ? " (off: no Company R&D)" : " (as in the game: no Company R&D)") : "")).ToList();
            return list.Count > 0 ? string.Join(", ", list) : "nothing";
        }

        static string Clean(string s) => new string((s ?? "").Where(char.IsLetterOrDigit).ToArray());

        /// <summary>The kind of a trap object or prefab from its components, or null if it has none we know.</summary>
        internal static string KindByComponents(GameObject go)
        {
            if (go == null) return null;
            if (go.GetComponentInChildren<Turret>(true) != null) return Turrets;
            if (go.GetComponentInChildren<Landmine>(true) != null) return Landmines;
            if (go.GetComponentInChildren<SpikeRoofTrap>(true) != null) return Spikes;
            if (go.GetComponentInChildren<SteamValveHazard>(true) != null) return Valves;
            var scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (var c in scripts)
            {
                if (c == null) continue;
                if (KnownModded.TryGetValue(c.GetType().FullName ?? "", out var k)) return k.key;
            }
            foreach (var c in scripts)
            {
                if (c is IIndoorMapHazard)   // a modded trap built on the game's hazard interface
                    return Discover(Clean(c.GetType().Name), $"A trap from another mod ({c.GetType().FullName}, {c.GetType().Assembly.GetName().Name})");
            }
            return null;
        }

        /// <summary>The kind of a hazard-list prefab: by component, else named after the prefab.</summary>
        internal static string KindOfHazard(GameObject prefab)
        {
            if (prefab == null) return null;
            // asked for every hazard entry of every moon on each landing; a prefab's components don't change, so it is looked at once
            int id = prefab.GetInstanceID();
            if (hazardKinds.TryGetValue(id, out var known)) return known;
            return hazardKinds[id] = KindByComponents(prefab) ?? KindByName(prefab.name) ?? Discover(Clean(prefab.name), $"A trap from another mod (prefab {prefab.name}, found in the moons' trap lists)");
        }

        static string KindByName(string name)
        {
            name = (name ?? "").Replace("(Clone)", "").Trim();
            return KnownPrefabs.TryGetValue(name, out var k) ? k.key : null;
        }

        static string Discover(string key, string what)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!modes.ContainsKey(key))
            {
                Bind(key, key, what + ". Found in a moon's trap list, which can also hold things that aren't traps, so it starts as Vanilla. It has no off state this mod knows, so SpawnOff (and CompanyRnD once researched) hides it." + ModesText, TrapMode.Vanilla);
                Plugin.Log.LogInfo($"New trap found: {key} ({what}). Its setting is [{Section(key)}] Mode, {modes[key].Value}.");
                LethalConfigSupport.TryRegister(Plugin.Cfg, Plugin.Description, Plugin.Log, Section(key) + "/Mode");
            }
            return key;
        }

        /// <summary>A mob Extermination Crew counts as a trap (EnemyTraps). Known traps default to CompanyRnD, like the game's and
        /// the known modded traps; it has no off state, so SpawnOff (and CompanyRnD once researched) hides it. Without Company R&amp;D,
        /// CompanyRnD leaves it as in the game (NoCrdDefault).</summary>
        internal static string DiscoverMob(string key, string name)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!modes.ContainsKey(key))
            {
                Bind(key, name, $"{name}, a mob that can't move at all, so Extermination Crew counts it as a trap. It has no off state, so SpawnOff (and CompanyRnD once researched) hides it: it is removed right after it spawns." + ModesText);
                Plugin.Log.LogInfo($"Trap mob found: {name} (Extermination Crew counts it as a trap). Its setting is [{Section(key)}] Mode, {modes[key].Value}.");
                LethalConfigSupport.TryRegister(Plugin.Cfg, Plugin.Description, Plugin.Log, Section(key) + "/Mode");
            }
            return key;
        }

        /// <summary>Gives every trap in every moon's list a switch, and remembers their prefabs for spotting copies.</summary>
        internal static void DiscoverLevels()
        {
            var levels = StartOfRound.Instance != null ? StartOfRound.Instance.levels : null;
            if (levels == null) return;
            foreach (var level in levels)
                foreach (var h in level?.indoorMapHazards ?? Array.Empty<IndoorMapHazard>())
                {
                    var prefab = h?.hazardType?.prefabToSpawn;
                    if (prefab == null) continue;
                    var no = prefab.GetComponent<NetworkObject>();
                    string kind = KindOfHazard(prefab);
                    if (no != null) byPrefab[no.PrefabIdHash] = kind;
                }
            EnemyTraps.DiscoverLevels(levels);
        }

        /// <summary>The kind of a spawned networked object, or null if it isn't a trap.</summary>
        internal static string KindOfSpawned(NetworkObject no)
        {
            if (no == null) return null;
            bool scene = no.IsSceneObject == true;
            if (!scene && byPrefab.TryGetValue(no.PrefabIdHash, out var cached)) return cached;
            string kind = KindByComponents(no.gameObject) ?? KindByName(no.name);
            if (!scene) byPrefab[no.PrefabIdHash] = kind;
            return kind;
        }

        internal static bool IsHazardPrefab(NetworkObject no) => no != null && no.IsSceneObject != true && byPrefab.TryGetValue(no.PrefabIdHash, out var k) && k != null;

        // ---- replacements ----

        static string Norm(string s) => Clean(s).ToLowerInvariant();

        internal static string NameOf(IndoorMapHazardType t) => t.prefabToSpawn != null ? t.prefabToSpawn.name : t.name;

        static IEnumerable<IndoorMapHazardType> KeptFrom(SelectableLevel level) =>
            (level?.indoorMapHazards ?? Array.Empty<IndoorMapHazard>())
            .Where(h => h?.hazardType != null && h.hazardType.prefabToSpawn != null && h.hazardType.prefabToSpawn.GetComponent<NetworkObject>() != null
                        && !IsOff(KindOfHazard(h.hazardType.prefabToSpawn)))
            .Select(h => h.hazardType);

        static List<IndoorMapHazardType> Distinct(IEnumerable<IndoorMapHazardType> types) =>
            types.GroupBy(t => t.prefabToSpawn).Select(g => g.First()).ToList();

        internal static List<IndoorMapHazardType> KeptOnLevel(SelectableLevel level) => Distinct(KeptFrom(level));

        internal static List<IndoorMapHazardType> KeptEverywhere()
        {
            var levels = StartOfRound.Instance != null ? StartOfRound.Instance.levels : null;
            return Distinct((levels ?? Array.Empty<SelectableLevel>()).SelectMany(KeptFrom));
        }

        static IndoorMapHazardType Find(List<IndoorMapHazardType> list, string want)
        {
            string w = Norm(want);
            var exact = list.FirstOrDefault(t => Norm(NameOf(t)) == w || Norm(t.name) == w);
            if (exact != null) return exact;
            var starts = list.Where(t => Norm(NameOf(t)).StartsWith(w) || Norm(t.name).StartsWith(w)).ToList();
            return starts.Count == 1 ? starts[0] : null;
        }

        static string warnedReplacement;   // the ReplaceRemovedWith value already warned about

        /// <summary>The trap to put in place of a switched-off one, or null for nothing.</summary>
        internal static IndoorMapHazardType PickReplacement(SelectableLevel level, System.Random rng, bool mineshaft)
        {
            string want = (Plugin.ReplaceWith?.Value ?? "").Trim();
            if (want.Length == 0 || Norm(want) == "none") return null;
            var here = KeptOnLevel(level);
            if (Norm(want) == "random")
            {
                var pool = here.Count > 0 ? here : KeptEverywhere();
                if (mineshaft) pool = pool.Where(t => t.allowInMineshaft).ToList();
                return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
            }
            var found = Find(here, want) ?? Find(KeptEverywhere(), want);
            if (found == null && warnedReplacement != want)
            {
                warnedReplacement = want;
                Plugin.Log.LogWarning($"ReplaceRemovedWith is \"{want}\", but no trap that's still on has that name, so nothing is put in their place. Names: {string.Join(", ", KeptEverywhere().Select(NameOf))}");
            }
            return found;
        }

        internal static void LogAvailable(SelectableLevel level)
        {
            var all = Distinct((level?.indoorMapHazards ?? Array.Empty<IndoorMapHazard>()).Where(h => h?.hazardType?.prefabToSpawn != null).Select(h => h.hazardType));
            string list = all.Count == 0 ? "none" : string.Join(", ", all.Select(t => NameOf(t) + (IsOff(KindOfHazard(t.prefabToSpawn)) ? " (off)" : "")));
            string mobs = EnemyTraps.OnLevel(level);
            Plugin.Log.LogInfo($"Traps on {level?.PlanetName}: {list}.{(mobs != null ? " Trap mobs: " + mobs + "." : "")} Switched off: {OffList()}. ReplaceRemovedWith = {Plugin.ReplaceWith?.Value}");
        }
    }
}
