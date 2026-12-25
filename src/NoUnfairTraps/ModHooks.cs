using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.ExceptionServices;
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
        const string Scp106TrapKind = "SCP106CorrosionTraps";   // its key in Traps.KnownModded
        const int DawnOutsideArguments = 8;                     // what DawnOutside below passes on
        static bool Server => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        internal static void Setup(Harmony harmony)
        {
            TrapEvents.Try(harmony, DawnGuid, "0.9.27", "DawnLib", Dawn);
            TrapEvents.Try(harmony, Scp106Guid, "1.1.4", "PSCP106 (SCP-106)", Scp106);
        }

        // ---- DawnLib ----

        static PropertyInfo parentInfo, hasNetworkObject, outsideObject;
        static MethodInfo weightsMethod, outsideMethod;

        /// <summary>DawnLib (used by Surfaced, Bozoros, Rats and others) sets its inside traps' curves in its hook on
        /// SpawnMapObjects (UpdateMapObjectSpawnWeights, which calls UpdateIndoorMapHazardSpawnWeightsOnLevel), and places
        /// its outside traps in its hook on SpawnOutsideHazards (SpawnOutsideMapObjects, one call of
        /// HandleSpawningOutsideObjects per trap). Those two hooks are patched, not the methods they call: the called
        /// methods use DawnLib's generic GetFor(in SpawnWeightContext), and a Harmony copy of them fails to compile on the
        /// game's Mono ("IL Compile Error", 0.3.0). Each part is hooked on its own, so one failing leaves the other.</summary>
        static void Dawn(Harmony harmony)
        {
            var handler = TypeFinder.Find("Dawn.MapObjectRegistrationHandler") ?? throw new Exception("no MapObjectRegistrationHandler");
            weightsMethod = AccessTools.Method(handler, "UpdateIndoorMapHazardSpawnWeightsOnLevel");
            outsideMethod = AccessTools.Method(handler, "HandleSpawningOutsideObjects");
            bool inside = false, outside = false;
            try
            {
                var hook = AccessTools.GetDeclaredMethods(handler).FirstOrDefault(m => m.Name == "UpdateMapObjectSpawnWeights"
                    && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType.Name == "orig_SpawnMapObjects");
                if (weightsMethod != null && hook != null)
                {
                    harmony.Patch(hook, transpiler: new HarmonyMethod(typeof(ModHooks), nameof(InsideTranspiler)));
                    inside = insideCalls > 0;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("DawnLib inside traps: couldn't hook its curve update: " + e.Message); }

            var info = TypeFinder.Find("Dawn.DawnOutsideMapObjectInfo");
            var parent = TypeFinder.Find("Dawn.DawnMapObjectInfo");
            parentInfo = info == null ? null : AccessTools.Property(info, "ParentInfo");
            outsideObject = info == null ? null : AccessTools.Property(info, "SpawnableOutsideObject");
            hasNetworkObject = parent == null ? null : AccessTools.Property(parent, "HasNetworkObject");
            try
            {
                var spawner = AccessTools.Method(handler, "SpawnOutsideMapObjects");
                if (spawner != null && outsideMethod != null && outsideMethod.GetParameters().Length == DawnOutsideArguments
                    && parentInfo != null && outsideObject != null && hasNetworkObject != null)
                {
                    harmony.Patch(spawner, transpiler: new HarmonyMethod(typeof(ModHooks), nameof(OutsideTranspiler)));
                    outside = outsideCalls > 0;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("DawnLib outside traps: couldn't hook its placement: " + e.Message); }

            if (!inside) Plugin.Log.LogWarning("DawnLib: couldn't hook how it sets its inside traps' numbers, so switched-off inside traps are only removed after they spawn.");
            if (!outside) Plugin.Log.LogWarning("DawnLib: couldn't hook how it places outside traps, so switched-off outside traps are only removed after they spawn.");
            if (inside && outside) Plugin.Log.LogInfo("DawnLib found: its traps follow their switches inside and (networked ones) outside.");
        }

        static int insideCalls, outsideCalls;

        /// <summary>Right after DawnLib's hook sets the inside traps' curves, before the game places them, filter again.</summary>
        static IEnumerable<CodeInstruction> InsideTranspiler(IEnumerable<CodeInstruction> code)
        {
            insideCalls = 0;
            foreach (var c in code)
            {
                yield return c;
                if (c.Calls(weightsMethod)) { insideCalls++; yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ModHooks), nameof(AfterDawnWeights))); }
            }
        }

        static void AfterDawnWeights()
        {
            var rm = RoundManager.Instance;
            if (rm != null) TrapBlocker.AfterDawnWeights(rm.currentLevel);
        }

        /// <summary>DawnLib's outside placement call goes through DawnOutside instead (same arguments, all classes, so
        /// they can be passed as object), which skips switched-off traps and otherwise calls DawnLib's method.</summary>
        static IEnumerable<CodeInstruction> OutsideTranspiler(IEnumerable<CodeInstruction> code)
        {
            outsideCalls = 0;
            foreach (var c in code)
            {
                if (c.Calls(outsideMethod)) { outsideCalls++; c.opcode = OpCodes.Call; c.operand = AccessTools.Method(typeof(ModHooks), nameof(DawnOutside)); }
                yield return c;
            }
        }

        static void DawnOutside(object info, object occupied, object everyoneRandom, object serverRandom, object entrances, object shipPath, object denial, object landingNode)
        {
            if (SkipDawnOutside(info)) return;
            try { outsideMethod.Invoke(null, new[] { info, occupied, everyoneRandom, serverRandom, entrances, shipPath, denial, landingNode }); }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();   // DawnLib sees its own error, not reflection's wrapper
            }
        }

        /// <summary>Skips placing a switched-off outside trap, on the host and only for networked ones: non-networked
        /// outside objects are placed by every player with the same random numbers, and skipping one on the host alone
        /// would move everyone else's.</summary>
        static bool SkipDawnOutside(object info)
        {
            try
            {
                if (!Plugin.On || !Server || info == null) return false;
                var parent = parentInfo.GetValue(info);
                if (parent == null || !(hasNetworkObject.GetValue(parent) is bool net) || !net) return false;
                var prefab = (outsideObject.GetValue(info) as SpawnableOutsideObject)?.prefabToSpawn;
                string kind = Traps.KindOfHazard(prefab);
                if (!Traps.IsOff(kind)) return false;
                Plugin.Log.LogInfo($"DawnLib outside trap {(prefab != null ? prefab.name : "?")} not placed: {kind} is switched off.");
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("DawnLib outside trap check failed: " + e.Message); return false; }
        }

        // ---- PSCP106 ----

        static FieldInfo trapTimer, trapDelay;

        /// <summary>SCP-106 drops a corrosion trap from its own Update every createTrapDelay seconds; while that trap is
        /// switched off, the host keeps its timer full.</summary>
        static void Scp106(Harmony harmony)
        {
            var ai = TypeFinder.Find("SCP106.Scripts.SCP106EnemyAI") ?? throw new Exception("no SCP106EnemyAI");
            trapTimer = AccessTools.Field(ai, "createTrapTimer") ?? throw new Exception("no createTrapTimer");
            trapDelay = AccessTools.Field(ai, "createTrapDelay") ?? throw new Exception("no createTrapDelay");
            harmony.Patch(AccessTools.Method(ai, "Update"), prefix: new HarmonyMethod(typeof(ModHooks), nameof(BeforeScp106Update)));
            Plugin.Log.LogInfo("PSCP106 found: SCP-106's corrosion traps follow their switch.");
        }

        static void BeforeScp106Update(object __instance)
        {
            if (!Server || !Traps.IsOff(Scp106TrapKind)) return;
            try { trapTimer.SetValue(__instance, trapDelay.GetValue(__instance)); }
            catch { /* runs every frame, so no log: at worst SCP-106 drops a trap, which is then removed like any spawned one */ }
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
