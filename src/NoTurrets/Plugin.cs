using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace NoTurretsMod
{
    /// <summary>The plugin: binds the two settings and applies the patches (TurretBlocker.cs). Only the host's copy
    /// decides anything: clients with or without it simply see no turrets.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    // soft: only so they load first when installed (their turret events are taken out once they've registered them)
    [BepInDependency(TurretEvents.BcmGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(TurretEvents.DiceGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.noturrets", Name = "No Turrets", Version = "0.2.0";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> ReplaceWith;
        internal static ConfigEntry<bool> RemoveEvents;

        internal static bool On => Enabled == null || Enabled.Value;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Remove every turret. The game's own turrets never spawn, and turrets other mods spawn are removed a moment after they appear " +
                "(not ones that are part of another mod's monster). Only the host's setting counts. Takes effect from the next moon you land on.");
            ReplaceWith = Config.Bind("General", "ReplaceTurretsWith", "None",
                "What to put in place of each turret. None = just remove them. Random = a random other trap that this moon has " +
                "(any other moon's if it has none). Or type the name of one trap, for example Landmine or SpikeRoofTrapHazard (modded traps work too: " +
                "the log lists the names on each moon, in a line starting \"Traps on\"). Case, spaces and underscores don't matter, and the start of a name is enough. " +
                "The game's turrets become that many of the chosen trap, placed where the game puts that trap. Only the host's setting counts.");
            RemoveEvents = Config.Bind("General", "RemoveTurretEvents", true,
                "Also stop other mods' turret events from happening: Brutal Company Minus (Turrets, OutsideTurrets, GrabbableTurrets, MobileTurrets, Warzone) " +
                "and Emergency Dice (Ship Turret, Turret hell). They're taken out of the pick, so other events come up instead. Does nothing when those mods " +
                "aren't installed, or when Enabled is off. Only the host's setting counts for Brutal Company Minus. Restart the game after turning it off, to get the dice effects back.");
            LethalConfigSupport.TryRegister(Config, "Removes turrets (and other mods' turret events), or swaps them for another trap. Host only.", Logger,
                "General/Enabled", "General/ReplaceTurretsWith");
            var harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            TurretEvents.Setup(harmony);
            Log.LogInfo($"{Name} {Version} loaded{(On ? "" : "; it's turned off in the settings")}");
        }
    }
}
