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
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.noturrets", Name = "No Turrets", Version = "0.1.0";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> ReplaceWith;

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
            LethalConfigSupport.TryRegister(Config, "Removes turrets, or swaps them for another trap. Host only.", Logger,
                "General/Enabled", "General/ReplaceTurretsWith");
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo($"{Name} {Version} loaded{(On ? "" : "; it's turned off in the settings")}");
        }
    }
}
