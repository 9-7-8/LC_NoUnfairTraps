using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace NoUnfairTrapsMod
{
    /// <summary>The plugin: binds the settings and applies the patches (Traps.cs, TrapBlocker.cs, TrapEvents.cs).
    /// Only the host's copy decides anything: clients with or without it simply see no switched-off traps.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    // soft: only so they load first when installed (their trap events are taken out once they've registered them)
    [BepInDependency(TrapEvents.BcmGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(TrapEvents.DiceGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(Traps.CrdGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(EnemyTraps.EcGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.nounfairtraps", Name = "No Unfair Traps", Version = "0.4.7";
        internal const string Description = "Hide any trap, spawn it switched off, or let Company R&D research switching it off. Switch one back on with E or its terminal code.";
        internal static ManualLogSource Log;
        internal static ConfigFile Cfg;
        internal static ConfigEntry<bool> Enabled, RemoveEvents;
        internal static ConfigEntry<string> ReplaceWith;

        internal static bool On => Enabled == null || Enabled.Value;

        void Awake()
        {
            Log = Logger;
            Cfg = Config;
            Enabled = Config.Bind("General", "Enabled", true,
                "Turn the whole mod on or off. When on, each trap follows the Mode in its own [Trap: ...] section: Hide, SpawnOff, CompanyRnD or Vanilla. Hidden traps never spawn, " +
                "and copies that other mods spawn are removed a moment after they appear (not ones that are part of a monster, player, item or vehicle). Only the host's settings count. Takes effect from the next moon.");
            ReplaceWith = Config.Bind("General", "ReplaceRemovedWith", "None",
                "What to put in place of the traps you hide (Mode Hide). None = nothing, they're just gone. Random = a random trap that's still on and that this moon has " +
                "(any other moon's if it has none). Or the name of one trap that's still on, for example Landmine (modded traps too: the log lists the names on each moon, " +
                "in a line starting \"Traps on\"). Case, spaces and underscores don't matter, and the start of a name is enough. The game's share of the switched-off " +
                "traps goes to that trap, placed where the game puts it. Only the host's setting counts.");
            RemoveEvents = Config.Bind("General", "RemoveTrapEvents", true,
                "Also keep other mods' events for hidden traps from coming up: Brutal Company Minus (Turrets, OutsideTurrets, GrabbableTurrets, MobileTurrets, " +
                "Warzone; Landmines, OutsideLandmines, GrabbableLandmines, Roomba; SpikeTraps) and Emergency Dice (Ship Turret, Turret hell; Mine overflow, " +
                "Mine overflow outside, Moving Landmines, Silent mine; BS, Spike overflow outside). Each one follows its trap's Mode (gone when Hide). Other events come up instead. " +
                "Does nothing when those mods aren't installed. Restart the game after changing it or a trap's Mode, for the dice effects to follow.");
            Traps.BindVanilla();
#if DEBUG
            SelfTest.Start();
#endif
            LethalConfigSupport.TryRegister(Config, Description, Logger,
                new[] { "General/Enabled", "General/ReplaceRemovedWith" }.Concat(Traps.LiveKeys()).ToArray());
            var harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            TrapEvents.Setup(harmony);
            Log.LogInfo($"{Name} {Version} loaded{(On ? "; switched off: " + Traps.OffList() : "; it's turned off in the settings")}");
        }
    }
}
