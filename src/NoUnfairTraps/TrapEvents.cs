using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using Unity.Netcode;

namespace NoUnfairTrapsMod
{
    /// <summary>Keeps other mods' events for switched-off traps from being picked (setting RemoveTrapEvents); each
    /// event follows its trap's switch. Soft dependencies only: each mod is found by its BepInEx GUID and reached by
    /// reflection, so nothing here loads when the mod isn't there. A version other than the one checked logs one warning
    /// and is still tried; anything not found is skipped. Checked against Brutal Company Minus 0.13.22 and Emergency
    /// Dice Updated 1.14.2.</summary>
    internal static class TrapEvents
    {
        internal const string BcmGuid = "Drinkable.BrutalCompanyMinus", DiceGuid = "Theronguard.EmergencyDice";
        internal const string BcmChecked = "0.13.22", DiceChecked = "1.14.2";

        static bool Server => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        /// <summary>True if any of these traps is switched off and RemoveTrapEvents is on.</summary>
        internal static bool Blocked(IEnumerable<string> kinds) => Plugin.RemoveEvents.Value && kinds.Any(Traps.IsOff);

        // backstop methods (an event's Execute, a dice effect's spawner) -> the traps they place
        static readonly Dictionary<MethodBase, string[]> backstops = new Dictionary<MethodBase, string[]>();

        static bool SkipBackstop(MethodBase __originalMethod) =>
            !(Server && backstops.TryGetValue(__originalMethod, out var kinds) && Blocked(kinds));

        internal static void AddBackstop(Harmony harmony, MethodBase m, params string[] kinds)
        {
            if (m == null) return;
            backstops[m] = kinds;
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(TrapEvents), nameof(SkipBackstop)));
        }

        internal static void Setup(Harmony harmony)
        {
            Try(harmony, BcmGuid, BcmChecked, "Brutal Company Minus", Bcm.Setup);
            Try(harmony, DiceGuid, DiceChecked, "Emergency Dice Updated", Dice.Setup);
            ModHooks.Setup(harmony);
        }

        internal static void Try(Harmony harmony, string guid, string checkedVersion, string mod, Action<Harmony> setup)
        {
            if (!Chainloader.PluginInfos.TryGetValue(guid, out var info)) return;
            string v = info.Metadata.Version.ToString();
            if (v != checkedVersion) Plugin.Log.LogWarning($"{mod} is {v}; No Unfair Traps was checked against {checkedVersion}. Trying anyway: anything it can't find is skipped.");
            try { setup(harmony); }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't hook {mod}'s trap events, so they can still happen: {e.Message}"); }
        }

        // ---- Brutal Company Minus ----

        /// <summary>BCM picks a day's events in EventManager.ChooseEvents from a copy of EventManager.events, by weight.
        /// For the length of that call, events is swapped for a list without the blocked events (so the other weights
        /// renormalize), and every event's EventsToSpawnWith for a copy without them (so "Hell" no longer pulls
        /// "Landmines" in). Both are put back in a finalizer. Execute on the blocked events is skipped as a backstop, for
        /// events forced from the terminal.</summary>
        static class Bcm
        {
            // event -> the traps it places ("NoTurrets", "NoLandmines", "NoSpikeTraps" remove traps and stay)
            internal static readonly Dictionary<string, string[]> Events = new Dictionary<string, string[]>
            {
                ["Turrets"] = new[] { Traps.Turrets },
                ["OutsideTurrets"] = new[] { Traps.Turrets },
                ["GrabbableTurrets"] = new[] { Traps.Turrets },
                ["MobileTurrets"] = new[] { Traps.Turrets },
                ["Warzone"] = new[] { Traps.Turrets, Traps.Landmines },
                ["Landmines"] = new[] { Traps.Landmines },
                ["OutsideLandmines"] = new[] { Traps.Landmines },
                ["GrabbableLandmines"] = new[] { Traps.Landmines },
                ["Roomba"] = new[] { Traps.Landmines },
                ["SpikeTraps"] = new[] { Traps.Spikes },
            };
            static FieldInfo eventsField, spawnWithField;
            static MethodInfo nameMethod;
            static IList realEvents;
            static readonly List<KeyValuePair<object, object>> realSpawnWith = new List<KeyValuePair<object, object>>();
            static string lastLogged;

            static bool IsBlocked(string name) => Events.TryGetValue(name ?? "", out var kinds) && Blocked(kinds);

            internal static void Setup(Harmony harmony)
            {
                var manager = TypeFinder.Find("BrutalCompanyMinus.Minus.EventManager") ?? throw new Exception("no EventManager");
                var mevent = TypeFinder.Find("BrutalCompanyMinus.Minus.MEvent") ?? throw new Exception("no MEvent");
                eventsField = AccessTools.Field(manager, "events") ?? throw new Exception("no EventManager.events");
                spawnWithField = AccessTools.Field(mevent, "EventsToSpawnWith") ?? throw new Exception("no MEvent.EventsToSpawnWith");
                nameMethod = AccessTools.Method(mevent, "Name") ?? throw new Exception("no MEvent.Name");
                var choose = AccessTools.Method(manager, "ChooseEvents") ?? throw new Exception("no EventManager.ChooseEvents");
                harmony.Patch(choose, prefix: new HarmonyMethod(typeof(Bcm), nameof(ChoosePrefix)), finalizer: new HarmonyMethod(typeof(Bcm), nameof(ChooseFinalizer)));
                var hooked = new List<string>();
                foreach (var kv in Events)
                {
                    var t = TypeFinder.Find("BrutalCompanyMinus.Minus.Events." + kv.Key);
                    var exec = t == null ? null : AccessTools.DeclaredMethod(t, "Execute");
                    if (exec == null) continue;
                    AddBackstop(harmony, exec, kv.Value);
                    hooked.Add(kv.Key);
                }
                Plugin.Log.LogInfo($"Brutal Company Minus found: these events follow their trap's switch: {string.Join(", ", hooked)}.");
            }

            static string NameOf(object e) => (string)nameMethod.Invoke(e, null);

            static void ChoosePrefix()
            {
                realEvents = null; realSpawnWith.Clear();
                if (!Plugin.On || !Server) return;
                var events = (IList)eventsField.GetValue(null);
                var kept = (IList)Activator.CreateInstance(events.GetType());
                var removed = new List<string>();
                foreach (var e in events)
                {
                    if (IsBlocked(NameOf(e))) { removed.Add(NameOf(e)); continue; }
                    kept.Add(e);
                    var with = (List<string>)spawnWithField.GetValue(e);
                    if (with != null && with.Any(IsBlocked))
                    {
                        realSpawnWith.Add(new KeyValuePair<object, object>(e, with));
                        spawnWithField.SetValue(e, with.Where(w => !IsBlocked(w)).ToList());
                    }
                }
                if (removed.Count == 0 && realSpawnWith.Count == 0) return;
                realEvents = events;
                eventsField.SetValue(null, kept);
                string line = string.Join(", ", removed);
                if (line != lastLogged) { lastLogged = line; Plugin.Log.LogInfo($"Brutal Company Minus: left out of the event pick: {(removed.Count > 0 ? line : "none")}."); }
            }

            static void ChooseFinalizer()
            {
                if (realEvents != null) eventsField.SetValue(null, realEvents);
                foreach (var kv in realSpawnWith) spawnWithField.SetValue(kv.Key, kv.Value);
                realEvents = null; realSpawnWith.Clear();
            }
        }

        // ---- Emergency Dice ----

        /// <summary>Emergency Dice keeps the effects a die can roll in static lists on DieBehaviour (AllowedEffects and
        /// one list per outcome) and DiceGalAI.GalEffects; each die copies AllowedEffects when it's set up, and clients
        /// are sent the host's AllowedEffects. Effects for switched-off traps are taken out of those lists once Emergency
        /// Dice has registered them (it loads first: soft dependency) and again after any later registration.
        /// AllEffects / CompleteEffects (the debug menu's lists, looked up by name) are left alone. As a backstop, the
        /// methods that place the traps are skipped on the host.</summary>
        static class Dice
        {
            // effect class -> the traps it's about ("Turret Exploder", "Mine Exploder" remove traps and stay)
            internal static readonly Dictionary<string, string[]> Effects = new Dictionary<string, string[]>
            {
                ["MysteryDice.Effects.ShipTurret"] = new[] { Traps.Turrets },
                ["MysteryDice.Effects.TurretHell"] = new[] { Traps.Turrets },
                ["MysteryDice.Effects.MineOverflow"] = new[] { Traps.Landmines },
                ["MysteryDice.Effects.MineOverflowOutside"] = new[] { Traps.Landmines },
                ["MysteryDice.Effects.MovingLandmines"] = new[] { Traps.Landmines },
                ["MysteryDice.Effects.SilentMine"] = new[] { Traps.Landmines },
                ["MysteryDice.Effects.BIGSpike"] = new[] { Traps.Spikes },
                ["MysteryDice.Effects.SpikeOverflowOutside"] = new[] { Traps.Spikes },
            };
            static readonly string[] Lists = { "AllowedEffects", "AwfulEffects", "BadEffects", "GoodEffects", "GreatEffects", "MixedEffects" };
            static Type die, gal;
            static FieldInfo[] listFields;   // the Lists on DieBehaviour, looked up once
            static FieldInfo galEffects;

            internal static void Setup(Harmony harmony)
            {
                die = TypeFinder.Find("MysteryDice.Dice.DieBehaviour") ?? throw new Exception("no DieBehaviour");
                gal = TypeFinder.Find("MysteryDice.Gal.DiceGalAI");
                listFields = Lists.Select(name => AccessTools.Field(die, name)).ToArray();
                galEffects = gal != null ? AccessTools.Field(gal, "GalEffects") : null;
                var post = new HarmonyMethod(typeof(Dice), nameof(PurgePatch));
                var main = TypeFinder.Find("MysteryDice.MysteryDice");
                var registering = AccessTools.GetDeclaredMethods(die).Where(m => m.Name == "Config" && m.IsStatic).ToList();
                if (main != null) registering.AddRange(AccessTools.GetDeclaredMethods(main).Where(m => m.Name == "RegisterNewEffect" || m.Name == "MainRegisterNewEffect"));
                foreach (var m in registering) harmony.Patch(m, postfix: post);
                var setup = AccessTools.DeclaredMethod(die, "SetupDiceEffects");
                if (setup != null) harmony.Patch(setup, prefix: post);
                AddBackstop(harmony, Effect("MysteryDice.Effects.ShipTurret", "SpawnTurretsShip"), Traps.Turrets);
                AddBackstop(harmony, Effect("MysteryDice.Effects.TurretHell", "SpawnTurrets"), Traps.Turrets);
                AddBackstop(harmony, Effect("MysteryDice.Effects.MineOverflow", "SpawnMoreMines"), Traps.Landmines);
                AddBackstop(harmony, Effect("MysteryDice.Effects.MineOverflowOutside", "SpawnMoreMinesOutside"), Traps.Landmines);
                AddBackstop(harmony, Effect("MysteryDice.Effects.BIGSpike", "SpawnBIGSpike"), Traps.Spikes);
                AddBackstop(harmony, Effect("MysteryDice.Effects.SpikeOverflowOutside", "SpawnSpikeOutside"), Traps.Spikes);
                int n = Purge();
                Plugin.Log.LogInfo($"Emergency Dice found: effects for switched-off traps won't be rolled; took {n} out of its lists now. Restart the game after switching a trap back on to get its effects back.");
            }

            /// <summary>A dice effect's method, or null. Not AccessTools.Method("Type:Method"): that form finds the type with
            /// AccessTools.TypeByName, the walk over every loaded type that TypeFinder is there to avoid.</summary>
            static MethodInfo Effect(string type, string method)
            {
                var t = TypeFinder.Find(type);
                return t != null ? AccessTools.Method(t, method) : null;
            }

            static void PurgePatch() => Purge();

            static int Purge()
            {
                if (!Plugin.On) return 0;
                int n = 0;
                foreach (var field in listFields) n += PurgeList(field);
                n += PurgeList(galEffects);
                return n;
            }

            internal static bool EffectBlocked(object effect)
            {
                if (effect == null) return false;
                if (Effects.TryGetValue(effect.GetType().FullName ?? "", out var kinds)) return Blocked(kinds);
                return ModHooks.DiceCustomTrapBlocked(effect);
            }

            static int PurgeList(FieldInfo f)
            {
                if (!(f?.GetValue(null) is IList list)) return 0;
                int n = 0;
                for (int i = list.Count - 1; i >= 0; i--)
                    if (EffectBlocked(list[i])) { list.RemoveAt(i); n++; }
                return n;
            }
        }
    }
}
