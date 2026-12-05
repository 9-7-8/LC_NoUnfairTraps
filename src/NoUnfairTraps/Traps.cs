using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Unity.Netcode;
using UnityEngine;

namespace NoUnfairTrapsMod
{
    /// <summary>What kind of trap something is, and its on/off switch in the [Traps] section. Vanilla traps are
    /// recognised by their component (Turret, Landmine, SpikeRoofTrap). Other mods' traps are recognised by a known
    /// component (KnownModded, from a survey of the pack) or by being in some level's indoorMapHazards (then named
    /// after the prefab). A switch is bound the first time a trap is seen; modded ones default to on (kept).</summary>
    internal static class Traps
    {
        internal const string Section = "Traps";
        internal const string Turrets = "Turrets", Landmines = "Landmines", Spikes = "SpikeRoofTraps", Valves = "SteamValves";
        static readonly Dictionary<string, ConfigEntry<bool>> switches = new Dictionary<string, ConfigEntry<bool>>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<uint, string> byPrefab = new Dictionary<uint, string>();   // NetworkObject.PrefabIdHash -> kind (null = not a trap)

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

        internal static void BindVanilla()
        {
            Bind(Turrets, false, "Turrets (the game's machine-gun turrets, prefab TurretContainer). Off = they never spawn, and copies other mods spawn are removed. " +
                "Turret events from Brutal Company Minus and Emergency Dice follow this switch (see RemoveTrapEvents).");
            Bind(Landmines, true, "Landmines (the game's, prefab Landmine). Off = they never spawn, and copies other mods spawn are removed. " +
                "Landmine events from Brutal Company Minus and Emergency Dice follow this switch.");
            Bind(Valves, true, "Steam valves (the game's SteamValveHazard; in v81 they fog the room, some interiors have many). Off = they never spawn.");
            Bind(Spikes, false, "Spike roof traps (the game's ceiling-to-floor crushers, prefab SpikeRoofTrapHazard). Off = they never spawn, and copies other mods spawn " +
                "are removed. Spike trap events from Brutal Company Minus and Emergency Dice follow this switch.");
            foreach (var k in KnownModded.Values.Concat(KnownPrefabs.Values).GroupBy(v => v.key).Select(g => g.First()))
                Bind(k.key, true, $"{k.what}, from {k.mod}. Off = it never spawns, and copies spawned later are removed.");
        }

        static ConfigEntry<bool> Bind(string key, bool on, string description)
        {
            if (switches.TryGetValue(key, out var e)) return e;
            e = Plugin.Cfg.Bind(Section, key, on, description);
            switches[key] = e;
            return e;
        }

        internal static string[] LiveKeys() => switches.Keys.Select(k => Section + "/" + k).ToArray();

        internal static bool IsOff(string kind) => kind != null && Plugin.On && switches.TryGetValue(kind, out var e) && !e.Value;

        internal static string OffList()
        {
            var off = switches.Where(kv => !kv.Value.Value).Select(kv => kv.Key).ToList();
            return off.Count > 0 ? string.Join(", ", off) : "nothing";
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
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null) continue;
                if (KnownModded.TryGetValue(c.GetType().FullName ?? "", out var k)) return k.key;
            }
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true))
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
            return KindByComponents(prefab) ?? KindByName(prefab.name) ?? Discover(Clean(prefab.name), $"A trap from another mod (prefab {prefab.name}, found in the moons' trap lists)");
        }

        static string KindByName(string name)
        {
            name = (name ?? "").Replace("(Clone)", "").Trim();
            return KnownPrefabs.TryGetValue(name, out var k) ? k.key : null;
        }

        static string Discover(string key, string what)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!switches.ContainsKey(key))
            {
                Bind(key, true, what + ". Off = it never spawns, and copies spawned later are removed.");
                Plugin.Log.LogInfo($"New trap found: {key} ({what}). Its switch is [Traps] {key}, on by default.");
                LethalConfigSupport.TryRegister(Plugin.Cfg, Plugin.Description, Plugin.Log, Section + "/" + key);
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

        static string warned;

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
            if (found == null && warned != want)
            {
                warned = want;
                Plugin.Log.LogWarning($"ReplaceRemovedWith is \"{want}\", but no trap that's still on has that name, so nothing is put in their place. Names: {string.Join(", ", KeptEverywhere().Select(NameOf))}");
            }
            return found;
        }

        internal static void LogAvailable(SelectableLevel level)
        {
            var all = Distinct((level?.indoorMapHazards ?? Array.Empty<IndoorMapHazard>()).Where(h => h?.hazardType?.prefabToSpawn != null).Select(h => h.hazardType));
            string list = all.Count == 0 ? "none" : string.Join(", ", all.Select(t => NameOf(t) + (IsOff(KindOfHazard(t.prefabToSpawn)) ? " (off)" : "")));
            Plugin.Log.LogInfo($"Traps on {level?.PlanetName}: {list}. Switched off: {OffList()}. ReplaceRemovedWith = {Plugin.ReplaceWith?.Value}");
        }
    }
}
