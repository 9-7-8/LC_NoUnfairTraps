using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoUnfairTrapsMod
{
    /// <summary>The game patches. Everything here runs on the host (server) only.
    /// 1. RoundManager.SpawnMapObjects (prefix + finalizer): while the game places the indoor traps, the level's
    ///    indoorMapHazards array is swapped for a copy where each switched-off trap's entry rolls 0, or becomes the
    ///    chosen kept trap with the removed trap's own spawn curve. The real array is put back in the finalizer, even after
    ///    an error, so the level asset is never left changed. Entries keep their places, so the game's "more of one
    ///    hazard" pick still points at the same entry.
    /// 2. NetworkObject.SpawnInternal (postfix) and Turret/Landmine/SpikeRoofTrap.Start (postfix): catch switched-off
    ///    traps that other mods spawn, or that are part of an interior tile or moon scene. Two frames later (never inside
    ///    the other mod's own spawn loop) the trap's NetworkObject is despawned, after the chosen trap is spawned in its
    ///    place. Traps that are part of something else (a monster, a player, an item, a vehicle) are left alone.
    ///    The same Start postfixes also give each trap its hold-E switch (<see cref="SwitchOn"/>, on every player).
    /// 3. StartOfRound.Start (postfix): gives every trap in the moons' lists its switch, before the first landing.
    /// 4. RoundManager.DespawnPropsAtEndOfRound (prefix): one log line per round with what was stopped.</summary>
    [HarmonyPatch]
    internal static class TrapBlocker
    {
        static readonly AnimationCurve Zero = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 0f));
        static SelectableLevel swappedLevel;
        static IndoorMapHazard[] realHazards;

        static bool round;
        static readonly Dictionary<string, int> blocked = new Dictionary<string, int>(), removed = new Dictionary<string, int>();
        static readonly List<string> replacedWith = new List<string>();
        static int leftAlone;
        static readonly HashSet<int> queued = new HashSet<int>(), shut = new HashSet<int>();
        static readonly Dictionary<string, int> switchedOff = new Dictionary<string, int>();

        const int MineshaftDungeonType = 4;        // the game's id for the mineshaft interior
        const int ReplacementSeedOffset = 7801;    // keeps the replacement picks apart from the game's own use of the map seed
        const int MaxFramesToSpawn = 120;          // how long a new object is given to finish spawning on the network
        const float LandingWaitSeconds = 90f, LandingPollSeconds = 0.25f;
        const float ShutDelaySeconds = 2f;         // after landing (or a later spawn), so every player has the trap

        static void Count(Dictionary<string, int> d, string k) => d[k] = d.TryGetValue(k, out var n) ? n + 1 : 1;

        /// <summary>A trap (or trap mob) removed after it spawned, for the round's log line.</summary>
        internal static void Removed(string kind) { round = true; Count(removed, kind); }

        // ---- 3. switches for every trap on the moons ----

        /// <summary>The lobby has loaded with every moon's lists (after other mods' postfixes, which add their traps).</summary>
        [HarmonyPatch(typeof(StartOfRound), nameof(StartOfRound.Start)), HarmonyPostfix, HarmonyPriority(Priority.Last)]
        static void AfterStart()
        {
            try { Traps.DiscoverLevels(); }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't list the moons' traps yet: " + e.Message); }
        }

        // ---- 1. the game's own trap placement ----

        // the entries this mod made for the copy, with the curve each must keep (DawnLib may set curves again)
        static readonly Dictionary<IndoorMapHazard, AnimationCurve> made = new Dictionary<IndoorMapHazard, AnimationCurve>();
        static System.Random replaceRng;
        static bool mineshaft;

        /// <summary>After LethalLevelLoader's prefix (priority 200), which adds the interior's own traps to the list
        /// for the length of the call, so those are filtered too.</summary>
        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnMapObjects)), HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyAfter("imabatby.lethallevelloader")]
        static void SpawnMapObjectsPrefix(RoundManager __instance)
        {
            swappedLevel = null; realHazards = null; made.Clear();
            if (!Plugin.On || !__instance.IsServer) return;
            round = true;
            Traps.DiscoverLevels();
            var level = __instance.currentLevel;
            var list = level?.indoorMapHazards;
            if (list == null || list.Length == 0) return;
            Traps.LogAvailable(level);
            mineshaft = __instance.currentDungeonType == MineshaftDungeonType;
            replaceRng = new System.Random(StartOfRound.Instance.randomMapSeed + ReplacementSeedOffset);
            swappedLevel = level; realHazards = list;
            Filter(level, true);
        }

        /// <summary>Puts a filtered copy of the level's list in place: switched-off entries become new entries that roll 0
        /// or the chosen kept trap. Run again after DawnLib sets its curves, so it can't undo this.</summary>
        static void Filter(SelectableLevel level, bool count)
        {
            var list = level.indoorMapHazards;
            IndoorMapHazard[] copy = null;
            for (int i = 0; i < list.Length; i++)
            {
                var h = list[i];
                if (h == null) continue;
                if (made.TryGetValue(h, out var curve)) { h.numberToSpawn = curve; continue; }   // ours: keep its curve
                string kind = Traps.KindOfHazard(h.hazardType?.prefabToSpawn);
                if (!Traps.IsOff(kind)) continue;
                if (copy == null) copy = (IndoorMapHazard[])list.Clone();
                var trap = Traps.PickReplacement(level, replaceRng, mineshaft);
                var entry = trap != null
                    ? new IndoorMapHazard { hazardType = trap, numberToSpawn = h.numberToSpawn }
                    : new IndoorMapHazard { hazardType = h.hazardType, numberToSpawn = Zero };
                made[entry] = entry.numberToSpawn;
                copy[i] = entry;
                if (count) { Count(blocked, kind); if (trap != null) replacedWith.Add(Traps.NameOf(trap)); }
            }
            if (copy != null) level.indoorMapHazards = copy;
        }

        /// <summary>DawnLib sets its traps' curves (and adds missing entries) in a hook on SpawnMapObjects that may run
        /// after the prefix above; filter again right after it.</summary>
        internal static void AfterDawnWeights(SelectableLevel level)
        {
            if (swappedLevel == null || level != swappedLevel) return;
            try { Filter(level, false); }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't filter the trap list again after DawnLib: " + e.Message); }
        }

        /// <summary>Puts the real list back before LethalLevelLoader's postfix (priority 200) takes its interior traps
        /// out of it again; the finalizer does it if a postfix never runs (an error).</summary>
        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnMapObjects)), HarmonyPostfix, HarmonyPriority(Priority.First), HarmonyBefore("imabatby.lethallevelloader")]
        static void SpawnMapObjectsPostfix() => Restore();

        /// <summary>The same after an error in the game's placement or another mod's patch: the level asset is never left changed.</summary>
        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnMapObjects)), HarmonyFinalizer]
        static void SpawnMapObjectsFinalizer() => Restore();

        static void Restore()
        {
            if (swappedLevel != null) swappedLevel.indoorMapHazards = realHazards;
            swappedLevel = null; realHazards = null; made.Clear();
        }

        // ---- 2. traps spawned any other way ----

        /// <summary>Every networked object any mod spawns passes through here: the one place that sees traps the game's
        /// own placement didn't make.</summary>
        [HarmonyPatch(typeof(NetworkObject), "SpawnInternal"), HarmonyPostfix]
        static void AfterNetworkSpawn(NetworkObject __instance) => Check(__instance);

        /// <summary>The three traps' Start: reaches traps that are part of an interior tile or moon scene (never spawned
        /// through code), and runs on every player, which the hold-E switch needs.</summary>
        [HarmonyPatch(typeof(Turret), nameof(Turret.Start)), HarmonyPostfix]
        static void TurretStart(Turret __instance) => Started(__instance);

        [HarmonyPatch(typeof(Landmine), nameof(Landmine.Start)), HarmonyPostfix]
        static void LandmineStart(Landmine __instance) => Started(__instance);

        [HarmonyPatch(typeof(SpikeRoofTrap), nameof(SpikeRoofTrap.Start)), HarmonyPostfix]
        static void SpikeStart(SpikeRoofTrap __instance) => Started(__instance);

        /// <summary>A trap object started: on the host, check whether it must go (as above); on everyone, give it its
        /// hold-E switch.</summary>
        static void Started(Component trap)
        {
            var no = trap.GetComponentInParent<NetworkObject>();
            Check(no);
            SwitchOn.Add(no != null ? no.gameObject : trap.gameObject);
        }

        static void Check(NetworkObject no)
        {
            try
            {
                if (no == null || !Plugin.On) return;
                var nm = NetworkManager.Singleton;
                if (nm == null || !nm.IsServer) return;
                if (EnemyTraps.Check(no)) return;   // a mob that is a trap
                string kind = Traps.KindOfSpawned(no);
                if (Traps.SpawnsOff(kind)) { if (shut.Add(no.GetInstanceID())) Runner.Get().StartCoroutine(ShutLater(no, kind)); return; }
                if (!Traps.IsOff(kind) || !queued.Add(no.GetInstanceID())) return;
                Runner.Get().StartCoroutine(RemoveLater(no, kind));
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't check a spawned object: " + e.Message); }
        }

        static IEnumerator RemoveLater(NetworkObject net, string kind)
        {
            // wait so the mod that made it has finished its own loop and set any parent
            yield return null;
            yield return null;
            for (int i = 0; i < MaxFramesToSpawn && net != null && !net.IsSpawned; i++) yield return null;
            if (net == null) yield break;
            queued.Remove(net.GetInstanceID());
            if (!Traps.IsOff(kind) || !net.IsSpawned) yield break;
            string why = PartOfSomethingElse(net);
            if (why != null)
            {
                Plugin.Log.LogInfo($"Left a {kind} trap alone ({net.name}): {why}.");
                leftAlone++;
                yield break;
            }
            round = true;
            Vector3 at = net.transform.position;
            float yaw = net.transform.eulerAngles.y;
            var trap = Traps.PickReplacement(RoundManager.Instance != null ? RoundManager.Instance.currentLevel : null, new System.Random(), false);
            bool swapped = trap != null && Spawn(trap, at, yaw);
            try
            {
                if (net.IsSceneObject == true) { net.Despawn(false); net.gameObject.SetActive(false); }
                else net.Despawn(true);
                Count(removed, kind);
                if (swapped) replacedWith.Add(Traps.NameOf(trap));
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't remove a {kind} trap ({net.name}): {e.Message}"); }
        }

        /// <summary>SpawnOff (or CompanyRnD once researched): the trap is switched off once, through the game's own toggle
        /// (synced to everyone), after the ship has landed (by then every player has the trap) or 2 s after a later spawn.
        /// Only once, so a trap a player switched back on stays on.</summary>
        static IEnumerator ShutLater(NetworkObject net, string kind)
        {
            yield return null;
            yield return null;
            for (int i = 0; i < MaxFramesToSpawn && net != null && !net.IsSpawned; i++) yield return null;
            var sor = StartOfRound.Instance;
            for (float t = 0f; t < LandingWaitSeconds && sor != null && !sor.shipHasLanded && !sor.inShipPhase; t += LandingPollSeconds) yield return new WaitForSeconds(LandingPollSeconds);
            yield return new WaitForSeconds(ShutDelaySeconds);
            if (net == null || !net.IsSpawned || !Traps.SpawnsOff(kind)) yield break;
            string why = PartOfSomethingElse(net);
            if (why != null) { Plugin.Log.LogInfo($"Left a {kind} trap on ({net.name}): {why}."); leftAlone++; yield break; }
            try
            {
                if (SwitchOn.SetOn(net.gameObject, false)) { round = true; Count(switchedOff, kind); }
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't switch off a {kind} trap ({net.name}): {e.Message}"); }
        }

        /// <summary>Why this trap belongs to something we shouldn't break, or null if it's a plain trap.</summary>
        static string PartOfSomethingElse(NetworkObject net)
        {
            var t = net.transform;
            if (t.GetComponentInParent<EnemyAI>(true) != null || net.GetComponentInChildren<EnemyAI>(true) != null) return "it's part of a monster";
            if (t.GetComponentInParent<PlayerControllerB>(true) != null) return "it's attached to a player";
            if (t.GetComponentInParent<GrabbableObject>(true) != null || net.GetComponentInChildren<GrabbableObject>(true) != null) return "it's part of an item";
            if (t.GetComponentInParent<VehicleController>(true) != null) return "it's part of a vehicle";
            if (Traps.IsHazardPrefab(net)) return null;   // a copy of a trap from the moons' trap lists: plain
            // a game trap carrying another mod's script is that mod's special version (like a turret that follows a
            // monster's head without being its child): removing it could break that mod
            foreach (var c in net.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null) continue;
                var type = c.GetType();
                string asm = type.Assembly.GetName().Name;
                if (asm == "Assembly-CSharp" || asm == "Assembly-CSharp-firstpass" || asm.StartsWith("Unity") || asm.StartsWith("DunGen")) continue;
                if (Traps.KnownModded.ContainsKey(type.FullName ?? "") || c is IIndoorMapHazard) continue;   // the trap itself
                return $"it carries another mod's script ({type.Name} from {asm})";
            }
            return null;
        }

        static bool Spawn(IndoorMapHazardType trap, Vector3 at, float yaw)
        {
            GameObject made = null;
            try
            {
                var parent = RoundManager.Instance != null && RoundManager.Instance.mapPropsContainer != null ? RoundManager.Instance.mapPropsContainer.transform : null;
                made = Object.Instantiate(trap.prefabToSpawn, at, Quaternion.Euler(0f, yaw, 0f), parent);
                made.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't put a {Traps.NameOf(trap)} in place of a removed trap, so nothing is put there: {e.Message}");
                if (made != null) Object.Destroy(made);
                return false;
            }
        }

        // ---- 4. the log line ----

        /// <summary>The round is over: the one summary line, and the round's counts start again.</summary>
        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.DespawnPropsAtEndOfRound)), HarmonyPrefix]
        static void EndOfRound(RoundManager __instance)
        {
            if (!__instance.IsServer || !round) return;
            string Fmt(Dictionary<string, int> d) => d.Count == 0 ? "none" : string.Join(", ", d.Select(kv => $"{kv.Key} x{kv.Value}"));
            string swaps = replacedWith.Count > 0 ? "; put in their place: " + string.Join(", ", replacedWith.GroupBy(n => n).Select(g => $"{g.Key} x{g.Count()}")) : "";
            Plugin.Log.LogInfo($"This round: the game's trap entries switched off: {Fmt(blocked)}; traps spawned another way and removed: {Fmt(removed)}; switched off: {Fmt(switchedOff)}; left alone: {leftAlone}{swaps}.");
            round = false; leftAlone = 0;
            blocked.Clear(); removed.Clear(); replacedWith.Clear(); queued.Clear(); switchedOff.Clear(); shut.Clear();
        }
    }
}
