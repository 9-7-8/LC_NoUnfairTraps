using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace NoUnfairTrapsMod
{
    /// <summary>Mobs that are traps. The owner's rule (2026-12-13): a mob that can't move at all (the Vile Vending Machine,
    /// Lethal Anomalies' Spark Tower and Tour Bus, Cadaver Growths, ...) counts as a trap in all of our mods, and "our No Unfair Traps
    /// mod should cover these new things considered as traps". Extermination Crew decides which mobs those are
    /// (ExterminationCrew.Api.IsTrap(EnemyType): its own list, monsters.json, ecstats "trap", its Counting/Traps and Counting/NotTraps
    /// settings); read by reflection, so without Extermination Crew this does nothing.
    /// Each such mob gets a [Trap: &lt;name&gt;] Mode like any trap, bound when the moons' enemy lists are read (StartOfRound.Start).
    /// A mob has no off state this mod knows, so like modded traps SpawnOff (and CompanyRnD once researched) hides it: on the host,
    /// two frames after it spawns, it is despawned through RoundManager.DespawnEnemyOnServer (which also gives its spawn power back).
    /// Not applied to these mobs: the hold-E / terminal switch (nothing to switch back on), ReplaceRemovedWith (a map trap where a
    /// mob stood, often outside, isn't a fair swap) and the trap events of other mods (none of theirs spawn these mobs).</summary>
    internal static class EnemyTraps
    {
        internal const string EcGuid = "nine78.exterminationcrew";
        static Func<EnemyType, bool> isTrap;
        static bool looked;
        static readonly Dictionary<EnemyType, string> kinds = new Dictionary<EnemyType, string>();
        static readonly HashSet<int> queued = new HashSet<int>();
        const string CompanyScene = "CompanyBuilding";
        const int MaxFramesToSpawn = 120;   // how long a new mob is given to finish spawning on the network

        static bool Ready()
        {
            if (!looked)
            {
                looked = true;
                if (Chainloader.PluginInfos.ContainsKey(EcGuid))
                {
                    try
                    {
                        var m = TypeFinder.Find("ExterminationCrew.Api")?.GetMethod("IsTrap", new[] { typeof(EnemyType) });
                        if (m != null) isTrap = (Func<EnemyType, bool>)Delegate.CreateDelegate(typeof(Func<EnemyType, bool>), m);
                        else Plugin.Log.LogWarning("Extermination Crew has no Api.IsTrap (0.4.20 or later has it), so its trap mobs aren't covered.");
                    }
                    catch (Exception e) { Plugin.Log.LogWarning("Couldn't read Extermination Crew's trap list, so its trap mobs aren't covered: " + e.Message); }
                }
            }
            return isTrap != null;
        }

        /// <summary>The switch name of a mob that is a trap, or null for a monster (or without Extermination Crew).</summary>
        internal static string KindOf(EnemyType t)
        {
            if (t == null || !Ready()) return null;
            bool trap;
            try { trap = isTrap(t); }
            catch { trap = false; }   // Extermination Crew couldn't answer: a monster like any other (asked on every spawn, so no log)
            // asked each time: Extermination Crew's lists can change in its settings while the game runs
            if (!trap) return null;
            if (kinds.TryGetValue(t, out var k)) return k;
            string name = string.IsNullOrWhiteSpace(t.enemyName) ? t.name : t.enemyName.Trim();
            k = Traps.DiscoverMob(new string(name.Where(char.IsLetterOrDigit).ToArray()), name);
            kinds[t] = k;
            return k;
        }

        /// <summary>Gives every trap mob in the moons' enemy lists its setting (called with the moons' traps).</summary>
        internal static void DiscoverLevels(IEnumerable<SelectableLevel> levels)
        {
            if (!Ready()) return;
            foreach (var t in MobsOf(levels)) KindOf(t);
        }

        static IEnumerable<EnemyType> MobsOf(IEnumerable<SelectableLevel> levels) =>
            (levels ?? Array.Empty<SelectableLevel>()).Where(l => l != null)
            .SelectMany(l => (l.Enemies ?? new List<SpawnableEnemyWithRarity>()).Concat(l.OutsideEnemies ?? new List<SpawnableEnemyWithRarity>()).Concat(l.DaytimeEnemies ?? new List<SpawnableEnemyWithRarity>()))
            .Where(s => s?.enemyType != null && s.rarity > 0).Select(s => s.enemyType).Distinct();

        /// <summary>"Trap mobs on Rend: Vile Vending Machine (off), Spark Tower" for the landing line, or null with none.</summary>
        internal static string OnLevel(SelectableLevel level)
        {
            if (!Ready() || level == null) return null;
            var list = MobsOf(new[] { level }).Select(t => (t, k: KindOf(t))).Where(x => x.k != null)
                .Select(x => x.t.enemyName + (Traps.IsOff(x.k) ? " (off)" : "")).Distinct().ToList();
            return list.Count == 0 ? null : string.Join(", ", list);
        }

        /// <summary>Host: a spawned mob that is a hidden trap is despawned two frames later. True if it's a trap mob (handled here).</summary>
        internal static bool Check(NetworkObject no)
        {
            var ai = no.GetComponent<EnemyAI>();
            if (ai == null) return false;
            string kind = KindOf(ai.enemyType);
            if (kind == null) return false;
            // At the Company a trap mob is left alone. The only one there is the Vile Vending Machine that Vile Vending At The
            // Company places on purpose (the owner, 2026-12-23: "dying on gordion is funny"); moons are unchanged.
            if (AtCompany) return true;
            if (Traps.IsOff(kind) && queued.Add(no.GetInstanceID())) Runner.Get().StartCoroutine(RemoveLater(no, ai, kind));
            return true;
        }

        static bool AtCompany => StartOfRound.Instance?.currentLevel != null && StartOfRound.Instance.currentLevel.sceneName == CompanyScene;

        static IEnumerator RemoveLater(NetworkObject net, EnemyAI ai, string kind)
        {
            yield return null;
            yield return null;
            for (int i = 0; i < MaxFramesToSpawn && net != null && !net.IsSpawned; i++) yield return null;
            if (net == null) yield break;
            queued.Remove(net.GetInstanceID());
            if (!net.IsSpawned || !Traps.IsOff(kind) || AtCompany) yield break;
            try
            {
                var rm = RoundManager.Instance;
                if (rm != null) rm.DespawnEnemyOnServer(net);
                else net.Despawn(true);
                TrapBlocker.Removed(kind);
                Plugin.Log.LogInfo($"Removed a {ai?.enemyType?.enemyName} ({kind} is {Traps.Mode(kind)}): a mob that can't move is a trap.");
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't remove a {kind} ({net.name}): {e.Message}"); }
        }
    }
}
