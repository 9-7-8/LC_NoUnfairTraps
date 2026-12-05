using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoTurretsMod
{
    /// <summary>The three patches. Everything here runs on the host (server) only.
    /// 1. RoundManager.SpawnMapObjects (prefix + finalizer): while the game places the indoor traps, the level's
    ///    indoorMapHazards array is swapped for a copy where each turret entry rolls 0 turrets, or becomes the chosen
    ///    trap with the turret's own spawn curve. The real array is put back in the finalizer, even after an error, so the
    ///    level asset is never left changed. Entries keep their places, so the game's "more of one hazard" pick still
    ///    points at the same entry.
    /// 2. Turret.Start (postfix): catches turrets other mods spawn during the round. Two frames later (never inside the
    ///    other mod's own spawn loop) the turret's NetworkObject is despawned, after the chosen trap is spawned in its place.
    ///    Turrets that are part of something else (a monster, a player, an item, a vehicle, or an object carrying another
    ///    mod's script) are left alone.
    /// 3. RoundManager.DespawnPropsAtEndOfRound (prefix): one log line per round with what was stopped.</summary>
    [HarmonyPatch]
    internal static class TurretBlocker
    {
        static readonly AnimationCurve Zero = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 0f));
        static SelectableLevel swappedLevel;
        static IndoorMapHazard[] realHazards;

        // this round's numbers, for the log line at the end of it
        static bool round;
        static int blocked, replaced, removed, removedAndReplaced, leftAlone;
        static readonly List<string> replacedWith = new List<string>();

        internal static bool IsTurret(GameObject prefab) => prefab != null && prefab.GetComponentInChildren<Turret>(true) != null;

        // ---- 1. the game's own turrets ----

        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnMapObjects)), HarmonyPrefix, HarmonyPriority(Priority.Low)]
        static void SpawnMapObjectsPrefix(RoundManager __instance)
        {
            swappedLevel = null; realHazards = null;
            if (!Plugin.On || !__instance.IsServer) return;
            var level = __instance.currentLevel;
            var list = level?.indoorMapHazards;
            if (list == null || list.Length == 0) return;
            round = true;
            Traps.LogAvailable(level);
            bool mineshaft = __instance.currentDungeonType == 4;
            var rng = new System.Random(StartOfRound.Instance.randomMapSeed + 7801);
            IndoorMapHazard[] copy = null;
            for (int i = 0; i < list.Length; i++)
            {
                var h = list[i];
                if (h?.hazardType == null || !IsTurret(h.hazardType.prefabToSpawn)) continue;
                if (copy == null) copy = (IndoorMapHazard[])list.Clone();
                var trap = Traps.Pick(level, rng, mineshaft);
                if (trap != null)
                {
                    copy[i] = new IndoorMapHazard { hazardType = trap, numberToSpawn = h.numberToSpawn };
                    replaced++;
                    replacedWith.Add(Traps.NameOf(trap));
                }
                else
                {
                    copy[i] = new IndoorMapHazard { hazardType = h.hazardType, numberToSpawn = Zero };
                    blocked++;
                }
            }
            if (copy == null) return;
            swappedLevel = level; realHazards = list;
            level.indoorMapHazards = copy;
        }

        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.SpawnMapObjects)), HarmonyFinalizer]
        static void SpawnMapObjectsFinalizer()
        {
            if (swappedLevel != null) swappedLevel.indoorMapHazards = realHazards;
            swappedLevel = null; realHazards = null;
        }

        // ---- 2. turrets other mods spawn ----

        [HarmonyPatch(typeof(Turret), "Start"), HarmonyPostfix]
        static void TurretStartPostfix(Turret __instance)
        {
            if (!Plugin.On) return;
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            Runner.Get().StartCoroutine(RemoveLater(__instance));
        }

        static IEnumerator RemoveLater(Turret turret)
        {
            // wait so the mod that made it has finished its own loop and set any parent
            yield return null;
            yield return null;
            NetworkObject net = null;
            for (int i = 0; i < 120 && turret != null; i++)
            {
                net = turret.GetComponentInParent<NetworkObject>();
                if (net != null && net.IsSpawned) break;
                yield return null;
            }
            if (turret == null || !Plugin.On) yield break;
            if (net == null || !net.IsSpawned)
            {
                Plugin.Log.LogInfo($"Left a turret alone ({turret.name}): it isn't a networked object, so removing it on the host wouldn't remove it for anyone else.");
                leftAlone++;
                yield break;
            }
            string why = PartOfSomethingElse(turret, net);
            if (why != null)
            {
                Plugin.Log.LogInfo($"Left a turret alone ({net.name}): {why}.");
                leftAlone++;
                yield break;
            }
            round = true;
            Vector3 at = net.transform.position;
            float yaw = net.transform.eulerAngles.y;
            var trap = Traps.Pick(RoundManager.Instance != null ? RoundManager.Instance.currentLevel : null, new System.Random(), false);
            bool swapped = trap != null && Spawn(trap, at, yaw);
            try
            {
                if (net.IsSceneObject == true) { net.Despawn(false); net.gameObject.SetActive(false); }
                else net.Despawn(true);
                removed++;
                if (swapped) { removedAndReplaced++; replacedWith.Add(Traps.NameOf(trap)); }
            }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't remove a turret ({net.name}): {e.Message}"); }
        }

        /// <summary>Why this turret belongs to something we shouldn't break, or null if it's a plain turret.</summary>
        static string PartOfSomethingElse(Turret turret, NetworkObject net)
        {
            if (turret.GetComponentInParent<EnemyAI>(true) != null || net.GetComponentInChildren<EnemyAI>(true) != null) return "it's part of a monster";
            if (turret.GetComponentInParent<PlayerControllerB>(true) != null) return "it's attached to a player";
            if (turret.GetComponentInParent<GrabbableObject>(true) != null || net.GetComponentInChildren<GrabbableObject>(true) != null) return "it's part of an item";
            if (turret.GetComponentInParent<VehicleController>(true) != null) return "it's part of a vehicle";
            // another mod's own script on the turret's object means it's that mod's special turret (like a turret on a
            // monster's head that follows it without being its child): removing it could break that mod
            foreach (var c in net.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null) continue;
                string asm = c.GetType().Assembly.GetName().Name;
                if (asm == "Assembly-CSharp" || asm == "Assembly-CSharp-firstpass" || asm.StartsWith("Unity") || asm.StartsWith("DunGen")) continue;
                return $"it carries another mod's script ({c.GetType().Name} from {asm})";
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
                Plugin.Log.LogWarning($"Couldn't put a {Traps.NameOf(trap)} where a turret was, so the turret is just removed: {e.Message}");
                if (made != null) Object.Destroy(made);
                return false;
            }
        }

        // ---- 3. the log line ----

        [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.DespawnPropsAtEndOfRound)), HarmonyPrefix]
        static void EndOfRound(RoundManager __instance)
        {
            if (!__instance.IsServer || !round) return;
            string game = blocked + replaced == 0 ? "this moon had no turrets in its trap list"
                : replaced == 0 ? $"stopped the game's turret spawns ({blocked} turret {(blocked == 1 ? "entry" : "entries")} set to 0)"
                : $"the game's turret spawns became other traps ({replaced} {(replaced == 1 ? "entry" : "entries")}){(blocked > 0 ? $" and {blocked} {(blocked == 1 ? "entry was" : "entries were")} set to 0" : "")}";
            string swaps = replacedWith.Count > 0 ? "; replaced with: " + string.Join(", ", replacedWith.GroupBy(n => n).Select(g => g.Count() > 1 ? $"{g.Key} x{g.Count()}" : g.Key)) : "";
            Plugin.Log.LogInfo($"This round: {game}; removed {removed} {(removed == 1 ? "turret" : "turrets")} other mods spawned ({removedAndReplaced} swapped for a trap); left {leftAlone} alone{swaps}.");
            round = false; blocked = replaced = removed = removedAndReplaced = leftAlone = 0;
            replacedWith.Clear();
        }
    }

    /// <summary>The other traps: what "ReplaceTurretsWith" can name, and picking one.</summary>
    internal static class Traps
    {
        static string Norm(string s) => new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

        internal static string NameOf(IndoorMapHazardType t) => t.prefabToSpawn != null ? t.prefabToSpawn.name : t.name;

        static IEnumerable<IndoorMapHazardType> From(SelectableLevel level) =>
            (level?.indoorMapHazards ?? Array.Empty<IndoorMapHazard>())
            .Where(h => h?.hazardType != null && h.hazardType.prefabToSpawn != null && h.hazardType.prefabToSpawn.GetComponent<NetworkObject>() != null && !TurretBlocker.IsTurret(h.hazardType.prefabToSpawn))
            .Select(h => h.hazardType);

        internal static List<IndoorMapHazardType> OnLevel(SelectableLevel level) => From(level).Distinct().ToList();

        internal static List<IndoorMapHazardType> Everywhere()
        {
            var levels = StartOfRound.Instance != null ? StartOfRound.Instance.levels : null;
            return (levels ?? Array.Empty<SelectableLevel>()).SelectMany(From).Distinct().ToList();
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

        /// <summary>The trap to use instead of a turret, or null to just remove it.</summary>
        internal static IndoorMapHazardType Pick(SelectableLevel level, System.Random rng, bool mineshaft)
        {
            string want = (Plugin.ReplaceWith?.Value ?? "").Trim();
            if (want.Length == 0 || Norm(want) == "none") return null;
            var here = OnLevel(level);
            if (Norm(want) == "random")
            {
                var pool = here.Count > 0 ? here : Everywhere();
                if (mineshaft) pool = pool.Where(t => t.allowInMineshaft).ToList();
                return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
            }
            var found = Find(here, want) ?? Find(Everywhere(), want);
            if (found == null && warned != want)
            {
                warned = want;
                Plugin.Log.LogWarning($"ReplaceTurretsWith is \"{want}\", but no trap has that name, so turrets are just removed. Names: {string.Join(", ", Everywhere().Select(NameOf))}");
            }
            return found;
        }

        internal static void LogAvailable(SelectableLevel level)
        {
            var here = OnLevel(level).Select(NameOf).ToList();
            var other = Everywhere().Select(NameOf).Except(here).ToList();
            Plugin.Log.LogInfo($"Traps on {level.PlanetName}: {(here.Count > 0 ? string.Join(", ", here) : "none besides turrets")}" +
                $"{(other.Count > 0 ? "; on other moons: " + string.Join(", ", other) : "")}. ReplaceTurretsWith = {Plugin.ReplaceWith?.Value}");
        }
    }

    /// <summary>A hidden object that lives across scenes, to run the short waits in.</summary>
    internal class Runner : MonoBehaviour
    {
        static Runner instance;

        internal static Runner Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("NoTurrets.Runner");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            return instance = go.AddComponent<Runner>();
        }
    }
}
