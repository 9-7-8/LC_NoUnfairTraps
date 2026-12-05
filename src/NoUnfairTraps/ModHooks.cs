using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace NoUnfairTrapsMod
{
    /// <summary>Hooks for other mods in the pack that spawn traps through their own code. Soft dependencies only
    /// (GUID check, reflection). See the README's "Traps from other mods".</summary>
    internal static class ModHooks
    {
        internal const string DawnGuid = "com.github.teamxiaolan.dawnlib", Scp106Guid = "project_scp.scp_106";
        static bool Server => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        internal static void Setup(Harmony harmony)
        {
            TrapEvents.Try(harmony, DawnGuid, "0.9.27", "DawnLib", Dawn);
            TrapEvents.Try(harmony, Scp106Guid, "1.1.4", "PSCP106 (SCP-106)", Scp106);
        }

        // ---- DawnLib ----

        static PropertyInfo parentInfo, hasNetworkObject, outsideObject;

        /// <summary>DawnLib (used by Surfaced, Bozoros, Rats and others) sets its inside traps' curves in a hook on
        /// SpawnMapObjects and places its outside traps itself, one call of HandleSpawningOutsideObjects per trap.</summary>
        static void Dawn(Harmony harmony)
        {
            var handler = AccessTools.TypeByName("Dawn.MapObjectRegistrationHandler") ?? throw new Exception("no MapObjectRegistrationHandler");
            var weights = AccessTools.Method(handler, "UpdateIndoorMapHazardSpawnWeightsOnLevel") ?? throw new Exception("no UpdateIndoorMapHazardSpawnWeightsOnLevel");
            harmony.Patch(weights, postfix: new HarmonyMethod(typeof(ModHooks), nameof(AfterDawnWeights)));
            var outside = AccessTools.Method(handler, "HandleSpawningOutsideObjects");
            var info = AccessTools.TypeByName("Dawn.DawnOutsideMapObjectInfo");
            var parent = AccessTools.TypeByName("Dawn.DawnMapObjectInfo");
            parentInfo = info == null ? null : AccessTools.Property(info, "ParentInfo");
            outsideObject = info == null ? null : AccessTools.Property(info, "SpawnableOutsideObject");
            hasNetworkObject = parent == null ? null : AccessTools.Property(parent, "HasNetworkObject");
            if (outside != null && parentInfo != null && outsideObject != null && hasNetworkObject != null)
                harmony.Patch(outside, prefix: new HarmonyMethod(typeof(ModHooks), nameof(BeforeDawnOutside)));
            else Plugin.Log.LogWarning("DawnLib: couldn't find how it places outside traps, so switched-off outside traps are only removed after they spawn.");
            Plugin.Log.LogInfo("DawnLib found: its traps follow their switches inside and (networked ones) outside.");
        }

        static void AfterDawnWeights(SelectableLevel level) => TrapBlocker.AfterDawnWeights(level);

        /// <summary>Skips placing a switched-off outside trap, on the host and only for networked ones: non-networked
        /// outside objects are placed by every player with the same random numbers, and skipping one on the host alone
        /// would move everyone else's.</summary>
        static bool BeforeDawnOutside(object[] __args)
        {
            try
            {
                if (!Plugin.On || !Server || __args.Length == 0 || __args[0] == null) return true;
                var parent = parentInfo.GetValue(__args[0]);
                if (parent == null || !(hasNetworkObject.GetValue(parent) is bool net) || !net) return true;
                var prefab = (outsideObject.GetValue(__args[0]) as SpawnableOutsideObject)?.prefabToSpawn;
                return !Traps.IsOff(Traps.KindOfHazard(prefab));
            }
            catch (Exception e) { Plugin.Log.LogWarning("DawnLib outside trap check failed: " + e.Message); return true; }
        }

        // ---- PSCP106 ----

        static FieldInfo trapTimer, trapDelay;

        /// <summary>SCP-106 drops a corrosion trap from its own Update every createTrapDelay seconds; while that trap is
        /// switched off, the host keeps its timer full.</summary>
        static void Scp106(Harmony harmony)
        {
            var ai = AccessTools.TypeByName("SCP106.Scripts.SCP106EnemyAI") ?? throw new Exception("no SCP106EnemyAI");
            trapTimer = AccessTools.Field(ai, "createTrapTimer") ?? throw new Exception("no createTrapTimer");
            trapDelay = AccessTools.Field(ai, "createTrapDelay") ?? throw new Exception("no createTrapDelay");
            harmony.Patch(AccessTools.Method(ai, "Update"), prefix: new HarmonyMethod(typeof(ModHooks), nameof(BeforeScp106Update)));
            Plugin.Log.LogInfo("PSCP106 found: SCP-106's corrosion traps follow their switch.");
        }

        static void BeforeScp106Update(object __instance)
        {
            if (!Server || !Traps.IsOff("SCP106CorrosionTraps")) return;
            try { trapTimer.SetValue(__instance, trapDelay.GetValue(__instance)); }
            catch { }
        }

        /// <summary>The switch name for a trap given by name (a prefab name, as other mods' configs use them).</summary>
        internal static string KindOfName(string name)
        {
            string n = new string((name ?? "").Where(char.IsLetterOrDigit).ToArray());
            if (n.Length == 0) return null;
            if (n.Equals("TurretContainer", StringComparison.OrdinalIgnoreCase) || n.Equals("Turret", StringComparison.OrdinalIgnoreCase)) return Traps.Turrets;
            if (n.Equals("Landmine", StringComparison.OrdinalIgnoreCase)) return Traps.Landmines;
            if (n.StartsWith("SpikeRoofTrap", StringComparison.OrdinalIgnoreCase)) return Traps.Spikes;
            return n;
        }

        /// <summary>Emergency Dice's custom trap effects (DynamicTrapEffect: a config names the traps to spawn, comma
        /// separated): blocked when any of those traps is switched off.</summary>
        internal static bool DiceCustomTrapBlocked(object effect)
        {
            if (effect.GetType().FullName != "MysteryDice.MiscStuff.DynamicTrapEffect") return false;
            var config = AccessTools.Field(effect.GetType(), "config")?.GetValue(effect);
            var names = config == null ? null : AccessTools.Field(config.GetType(), "trapName")?.GetValue(config) as string;
            if (string.IsNullOrEmpty(names)) return false;
            return TrapEvents.Blocked(names.Split(',').Select(KindOfName).Where(k => k != null));
        }
    }
}
