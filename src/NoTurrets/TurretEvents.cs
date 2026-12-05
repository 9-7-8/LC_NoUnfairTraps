using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using Unity.Netcode;

namespace NoTurretsMod
{
    /// <summary>Keeps other mods' turret events from being picked (setting RemoveTurretEvents). Soft dependencies only:
    /// each mod is found by its BepInEx GUID and reached by reflection, so nothing here loads when the mod isn't there.
    /// Checked against Brutal Company Minus 0.13.22 and Emergency Dice Updated 1.14.2.</summary>
    internal static class TurretEvents
    {
        internal const string BcmGuid = "Drinkable.BrutalCompanyMinus", DiceGuid = "Theronguard.EmergencyDice";

        static bool Active => Plugin.On && Plugin.RemoveEvents.Value;
        static bool Server => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        internal static void Setup(Harmony harmony)
        {
            if (Chainloader.PluginInfos.ContainsKey(BcmGuid)) Try("Brutal Company Minus", () => Bcm.Setup(harmony));
            if (Chainloader.PluginInfos.ContainsKey(DiceGuid)) Try("Emergency Dice", () => Dice.Setup(harmony));
        }

        static void Try(string mod, Action a)
        {
            try { a(); }
            catch (Exception e) { Plugin.Log.LogWarning($"Couldn't hook {mod}'s turret events (another version?), so they can still happen: {e.Message}"); }
        }

        static bool SkipIfActive() => !(Active && Server);

        // ---- Brutal Company Minus ----

        /// <summary>BCM picks a day's events in EventManager.ChooseEvents from a copy of EventManager.events, by weight.
        /// For the length of that call, events is swapped for a list without the turret events (so the other weights
        /// renormalize), and every event's EventsToSpawnWith for a copy without them (so "Nutcracker" no longer pulls
        /// "Turrets" in). Both are put back in a finalizer. Execute on the turret events is skipped as a backstop, for
        /// events forced from the terminal.</summary>
        static class Bcm
        {
            // "NoTurrets" (removes turrets) is left in on purpose
            internal static readonly string[] Names = { "Turrets", "OutsideTurrets", "GrabbableTurrets", "MobileTurrets", "Warzone" };
            static FieldInfo eventsField, spawnWithField;
            static MethodInfo nameMethod;
            static IList realEvents;
            static readonly List<KeyValuePair<object, object>> realSpawnWith = new List<KeyValuePair<object, object>>();
            static bool logged;

            internal static void Setup(Harmony harmony)
            {
                var manager = AccessTools.TypeByName("BrutalCompanyMinus.Minus.EventManager") ?? throw new Exception("no EventManager");
                var mevent = AccessTools.TypeByName("BrutalCompanyMinus.Minus.MEvent") ?? throw new Exception("no MEvent");
                eventsField = AccessTools.Field(manager, "events") ?? throw new Exception("no EventManager.events");
                spawnWithField = AccessTools.Field(mevent, "EventsToSpawnWith") ?? throw new Exception("no MEvent.EventsToSpawnWith");
                nameMethod = AccessTools.Method(mevent, "Name") ?? throw new Exception("no MEvent.Name");
                var choose = AccessTools.Method(manager, "ChooseEvents") ?? throw new Exception("no EventManager.ChooseEvents");
                harmony.Patch(choose, prefix: new HarmonyMethod(typeof(Bcm), nameof(ChoosePrefix)), finalizer: new HarmonyMethod(typeof(Bcm), nameof(ChooseFinalizer)));
                var hooked = new List<string>();
                foreach (var n in Names)
                {
                    var t = AccessTools.TypeByName("BrutalCompanyMinus.Minus.Events." + n);
                    var exec = t == null ? null : AccessTools.DeclaredMethod(t, "Execute");
                    if (exec == null) continue;
                    harmony.Patch(exec, prefix: new HarmonyMethod(typeof(TurretEvents), nameof(SkipIfActive)));
                    hooked.Add(n);
                }
                Plugin.Log.LogInfo($"Brutal Company Minus found: its turret events ({string.Join(", ", hooked)}) won't be picked while RemoveTurretEvents is on.");
            }

            static string NameOf(object e) => (string)nameMethod.Invoke(e, null);

            static void ChoosePrefix()
            {
                realEvents = null; realSpawnWith.Clear();
                if (!Active || !Server) return;
                var events = (IList)eventsField.GetValue(null);
                var kept = (IList)Activator.CreateInstance(events.GetType());
                var removed = new List<string>();
                foreach (var e in events)
                {
                    if (Names.Contains(NameOf(e))) { removed.Add(NameOf(e)); continue; }
                    kept.Add(e);
                    var with = (List<string>)spawnWithField.GetValue(e);
                    if (with != null && with.Any(Names.Contains))
                    {
                        realSpawnWith.Add(new KeyValuePair<object, object>(e, with));
                        spawnWithField.SetValue(e, with.Where(w => !Names.Contains(w)).ToList());
                    }
                }
                realEvents = events;
                eventsField.SetValue(null, kept);
                if (!logged) { logged = true; Plugin.Log.LogInfo($"Brutal Company Minus: left out of the event pick: {(removed.Count > 0 ? string.Join(", ", removed) : "none (they're turned off in its settings)")}."); }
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
        /// are sent the host's AllowedEffects. The turret effects are taken out of those lists once Emergency Dice has
        /// registered its effects (it loads first: soft dependency) and again after any later registration.
        /// AllEffects / CompleteEffects (the debug menu's lists, looked up by name) are left alone. As a backstop, the
        /// two methods that place the turrets are skipped on the host.</summary>
        static class Dice
        {
            internal static readonly string[] Types = { "MysteryDice.Effects.ShipTurret", "MysteryDice.Effects.TurretHell" };
            static readonly string[] Lists = { "AllowedEffects", "AwfulEffects", "BadEffects", "GoodEffects", "GreatEffects", "MixedEffects" };
            static Type die, gal;

            internal static void Setup(Harmony harmony)
            {
                die = AccessTools.TypeByName("MysteryDice.Dice.DieBehaviour") ?? throw new Exception("no DieBehaviour");
                gal = AccessTools.TypeByName("MysteryDice.Gal.DiceGalAI");
                var post = new HarmonyMethod(typeof(Dice), nameof(PurgePatch));
                var main = AccessTools.TypeByName("MysteryDice.MysteryDice");
                var registering = AccessTools.GetDeclaredMethods(die).Where(m => m.Name == "Config" && m.IsStatic).ToList();
                if (main != null) registering.AddRange(AccessTools.GetDeclaredMethods(main).Where(m => m.Name == "RegisterNewEffect" || m.Name == "MainRegisterNewEffect"));
                foreach (var m in registering) harmony.Patch(m, postfix: post);
                var setup = AccessTools.DeclaredMethod(die, "SetupDiceEffects");
                if (setup != null) harmony.Patch(setup, prefix: post);
                foreach (var m in new[] { AccessTools.Method("MysteryDice.Effects.ShipTurret:SpawnTurretsShip"), AccessTools.Method("MysteryDice.Effects.TurretHell:SpawnTurrets") })
                    if (m != null) harmony.Patch(m, prefix: new HarmonyMethod(typeof(TurretEvents), nameof(SkipIfActive)));
                int n = Purge();
                Plugin.Log.LogInfo($"Emergency Dice found: its turret effects (Ship Turret, Turret hell) won't be rolled while RemoveTurretEvents is on; took {n} out of its lists now. Restart the game after turning the setting off to get them back.");
            }

            static void PurgePatch() => Purge();

            static int Purge()
            {
                if (!Active) return 0;
                int n = 0;
                foreach (var name in Lists) n += PurgeList(AccessTools.Field(die, name));
                if (gal != null) n += PurgeList(AccessTools.Field(gal, "GalEffects"));
                return n;
            }

            static int PurgeList(FieldInfo f)
            {
                if (!(f?.GetValue(null) is IList list)) return 0;
                int n = 0;
                for (int i = list.Count - 1; i >= 0; i--)
                    if (list[i] != null && Types.Contains(list[i].GetType().FullName)) { list.RemoveAt(i); n++; }
                return n;
            }
        }
    }
}
