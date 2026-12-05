# No Turrets

A small BepInEx plugin for Lethal Company v81 that **removes turrets**, or swaps each one for another trap. The
game's own turrets never spawn, turrets that other mods spawn during a round are removed a moment after they
appear, and other mods' turret events (Brutal Company Minus, Emergency Dice) are kept from being picked. This page is for developers and modders. Players want the store page.

- **Store page (player-facing):** [release/README.md](release/README.md). It is not on Thunderstore yet; the
  Thunderstore-format zip is on the [GitHub releases](https://github.com/9-7-8/LC_NoTurrets/releases) page.
- **Changelog:** [release/CHANGELOG.md](release/CHANGELOG.md). **Licence:** GPL-3.0, [LICENSE](LICENSE).
- Plugin GUID `nine78.noturrets`, version 0.2.0. Hard dependency: BepInEx 5. Soft dependencies: LethalConfig, Brutal Company Minus, Emergency Dice Updated (only so they load first when installed).
- **Status: pre-release.** It builds and its patch targets were checked against the v81 game code, but **it has not
  been run in the game yet, and has not been played in multiplayer.** See [Testing](#testing).

## What it does

- **The game's turrets:** while the host places the indoor traps for a moon, every trap entry whose prefab has a
  `Turret` component rolls 0, or (with `ReplaceTurretsWith` set) becomes the chosen trap with the turret's own
  spawn curve, so about as many traps are placed as before.
- **Turrets other mods spawn** (random events, dice rolls and so on): on the host, two frames after a `Turret`
  starts, its `NetworkObject` is despawned and destroyed. With `ReplaceTurretsWith` set, the chosen trap is spawned
  first at the turret's position and facing.
- **Turrets that belong to something else are left alone**, so the mod that owns them doesn't break: a turret inside
  or above an `EnemyAI` (a turret on a monster), on a player, inside an item, on a vehicle, or on an object that
  carries any script from outside the game's own assemblies (another mod's special turret, such as a turret that
  follows a monster's head without being its child). Each one left alone gets an Info line in the log with the reason.
- **Host only.** All decisions are made on the server; clients need nothing. A client with the mod does nothing on its
  own, and a client without it simply never sees the turrets.
- **Other mods' turret events** are kept out of those mods' random picks (setting `RemoveTurretEvents`, on by
  default). See [Other mods' turret events](#other-mods-turret-events).
- One Info line per round, at the end of it, says what was stopped and replaced; one at the start lists the traps
  that moon has (the names `ReplaceTurretsWith` accepts).

### Settings (`BepInEx/config/nine78.noturrets.cfg`, or LethalConfig)

| Setting | Default | What it does |
|---|---|---|
| `General/Enabled` | `true` | Remove turrets. Read each time, so a change counts from the next moon. |
| `General/RemoveTurretEvents` | `true` | Keep the turret events of Brutal Company Minus and Emergency Dice from being picked (only when `Enabled` is on). Brutal Company Minus: checked each time it picks, so a change counts from the next moon. Emergency Dice: its effects are taken out once at start-up, so turning this off needs a game restart. |
| `General/ReplaceTurretsWith` | `None` | `None` = just remove them. `Random` = a random other trap on this moon (any moon's if it has none; in the mineshaft, only traps allowed there). Or a trap's name, matched against the hazard prefab's name or the `IndoorMapHazardType` asset's name, ignoring case, spaces and other punctuation; a unique start of a name is enough. |

`ReplaceTurretsWith` is a plain text setting, not a dropdown: the list of traps isn't known when settings are bound,
and modded traps (LethalLib, DawnLib, LethalLevelLoader moons) only show up once levels are loaded. The start-of-round
log line lists the names, for example `Traps on 41 Experimentation: Landmine, SpikeRoofTrapHazard; on other moons: ...`.
The vanilla names in that example come from the game's asset names; the line hasn't been seen in a real run yet.

A name that matches nothing logs one warning listing every name, and turrets are then just removed. A trap from
another moon that the interior has no spawn points for is skipped by the game itself (it logs
`NO SPAWNERS WERE COMPATIBLE...`), so for the game's own turret entries that means no replacement either.

## Other mods' turret events

The plugin DLLs of a 219-mod v81 pack were searched for "turret" in any case, in both UTF-8 and UTF-16 (code
strings), and every hit was decompiled with ilspycmd and read. Only two mods have events or day types that bring
turrets. Both are soft dependencies: each is found by its BepInEx GUID through `Chainloader.PluginInfos` and reached
by reflection, so nothing happens when it isn't installed, and a version with different names logs one warning and
is left alone (its events can then still happen).

| Mod | Version checked | GUID | What it does with turrets | What No Turrets does |
|---|---|---|---|---|
| [Brutal Company Minus](https://thunderstore.io/c/lethal-company/p/DrinkableWater/Brutal_Company_Minus/) | 0.13.22 | `Drinkable.BrutalCompanyMinus` | Events `Turrets` (more indoor turrets), `OutsideTurrets` (turrets outside), `GrabbableTurrets` (turrets that turn into scrap), `MobileTurrets` (Moonswept's walking turret enemy, only with Moonswept), `Warzone` (turrets and landmines inside and out, plus a bombardment). `Nutcracker` and any event set up in its config to "spawn with" one of these pull them in. | Left out of the pick, so the other events' weights renormalize; also removed from every event's "spawn with" list for the pick. `Execute` of those five is skipped as a backstop (events forced from its terminal). Its `NoTurrets` event is left in. |
| [Emergency Dice Updated](https://thunderstore.io/c/lethal-company/p/slayer6409/Emergency_Dice_Updated/) | 1.14.2 | `Theronguard.EmergencyDice` | Effects `Ship Turret` (turrets near the ship) and `Turret hell` (more turrets inside, firing faster). | Taken out of the lists a die rolls from, so other effects come up instead. The two methods that place the turrets are skipped on the host as a backstop. `Turret Exploder` (blows up turrets) stays. |

**Found and not covered, on purpose:**
- Emergency Dice's `Flashers`, `Paparazzi` and `Chrome Dome` place Code Rebirth's *flash* turret (`FlashTurretUpdated`,
  a blinding camera trap with no `Turret` component), and `Roomba Beartraps` has a laser: none of them is a gun
  turret, so they stay. Easy to add if wanted.
- [Moonswept](https://thunderstore.io/c/lethal-company/p/MoonsweptTeam/Moonswept/) 1.4.0 has a walking turret
  *monster* (`MovingTurret : EnemyAI`). It's a monster, not an event, so it stays (and any turret under an `EnemyAI`
  is left alone anyway).
- Mods that only read, patch or react to turrets (no spawning): Lethal Anomalies 0.3.1 (keeps a reference to the
  turret hazard, never spawns one), SnowyLib 1.28.0 (a navmesh helper whose log text says "turret"), DawnLib (the
  vanilla turret's registry key), Kill It With Shovel, Lategame Upgrades, HazardControl, Coroner and its integrations,
  ProjectSCP (Item and Heavy Item SCPs), Biodiversity, Locker, and our own Company R&D (a turret item model).

### Patched methods in those mods

| Method | Patch |
|---|---|
| `BrutalCompanyMinus.Minus.EventManager.ChooseEvents(out List<MEvent>)` | Prefix + finalizer (host only): `EventManager.events` swapped for a copy without the five events, each event's `EventsToSpawnWith` for a copy without them; both put back in the finalizer, even after an error. |
| `BrutalCompanyMinus.Minus.Events.{Turrets, OutsideTurrets, GrabbableTurrets, MobileTurrets, Warzone}.Execute()` | Prefix: skipped on the host. |
| `MysteryDice.Dice.DieBehaviour.Config()`, `MysteryDice.MysteryDice.RegisterNewEffect`, `MysteryDice.MysteryDice.MainRegisterNewEffect` | Postfix: removes `ShipTurret` and `TurretHell` from `DieBehaviour.AllowedEffects`, `AwfulEffects`, `BadEffects`, `GoodEffects`, `GreatEffects`, `MixedEffects` and `DiceGalAI.GalEffects`. Also done once at No Turrets' start-up (Emergency Dice loads first). `AllEffects` / `CompleteEffects` are left alone: its debug menu looks effects up there by name. |
| `MysteryDice.Dice.DieBehaviour.SetupDiceEffects()` | Prefix: the same clean-up, just before a die copies `AllowedEffects`. |
| `MysteryDice.Effects.ShipTurret.SpawnTurretsShip(int)`, `MysteryDice.Effects.TurretHell.SpawnTurrets(int)` | Prefix: skipped on the host. |

Clients of Emergency Dice are sent the host's `AllowedEffects`, so a host with No Turrets keeps the effects off for
everyone. A client with No Turrets also takes them out of its own lists.

## How it works

### Files

- `src/NoTurrets/Plugin.cs`: binds the two settings, registers them with LethalConfig, applies the patches.
- `src/NoTurrets/TurretBlocker.cs`: `TurretBlocker` (the patches), `Traps` (listing, matching and picking the other
  traps), `Runner` (a hidden `DontDestroyOnLoad` object the short waits run on).
- `src/NoTurrets/TurretEvents.cs`: the Brutal Company Minus and Emergency Dice hooks (reflection only).
- `src/NoTurrets/LethalConfigSupport.cs`: the same LethalConfig helper as in our other mods (only touches
  LethalConfig's types when it's installed).

### Patched game methods (v81, checked by decompiling Assembly-CSharp)

| Method | Patch | Why |
|---|---|---|
| `RoundManager.SpawnMapObjects()` | Prefix (low priority) + finalizer | v81 places indoor traps from `currentLevel.indoorMapHazards` (`IndoorMapHazard[]`: `hazardType` = `IndoorMapHazardType` with `prefabToSpawn`, plus a `numberToSpawn` curve). The prefix swaps that array for a copy where turret entries roll 0 or point at the replacement trap; the finalizer always puts the original array back, even after an exception, so the `SelectableLevel` asset is never left changed. Entries keep their indexes, so `increasedMapHazardSpawnRateIndex` (the game's "double one hazard" anomaly) still points at the same entry. Only called on the server (`GeneratedFloorPostProcessing` checks `IsServer`); the prefix checks again. |
| `Turret.Start()` | Postfix | Runs for every turret, whoever spawned it. On the server only, it starts a short coroutine: wait two frames (so the spawning mod's own loop and any re-parenting are done), wait up to 120 more frames for the `NetworkObject` to be spawned, check what the turret belongs to, spawn the replacement trap if one is set, then `NetworkObject.Despawn(true)`. An in-scene placed turret (`IsSceneObject`) is despawned without destroying and then deactivated. |
| `RoundManager.DespawnPropsAtEndOfRound(bool)` | Prefix | Writes the round's log line on the server and resets the counters. |

Notes:
- The brief for this mod named `currentLevel.spawnableMapObjects`; in v81 that field is gone from `SelectableLevel`
  (the indoor traps moved to `indoorMapHazards`), so the patch uses that.
- Because the turret entry still calls `random.NextDouble()` in `SpawnMapObjects`, the traps before it are placed
  exactly as in vanilla. The traps after it can land elsewhere than in vanilla, because the turret entry no longer
  draws positions. Only the host places traps, so this doesn't matter for multiplayer.
- The log line can't say how many turrets the game would have rolled (the roll happens inside the game's method); it
  counts the turret entries that were set to 0 or replaced, plus the runtime turrets removed.
- Replacement traps spawned at runtime are parented to `RoundManager.mapPropsContainer` when it exists and spawned
  with `destroyWithScene: true`, like the game's own. Their prefabs come from the levels' hazard lists, so they're
  already registered network prefabs. If the spawn throws, the half-made object is destroyed and the turret is just
  removed.

### Integrations

- **Other mods' turret events:** see above. Any turret event that still gets through (another mod, or a forced one)
  is caught by the `Turret.Start` patch if it spawns plain turrets, or by the `SpawnMapObjects` patch if it adds them
  to the level's hazard list. Neither mod was installed in any run: not tested.
- **Turrets on monsters** (Toil-Head and similar): left alone on purpose. If such a mod's turret is neither a child
  of the monster nor carries a script of that mod, it would be removed, which could break that mod. Not tested.
- **Modded traps** registered through LethalLib, DawnLib or LethalLevelLoader appear in the levels' hazard lists and
  can be picked by name or by `Random`. Not tested.

## Building

```
dotnet build -c Release src/NoTurrets
python -I tools/package_release.py          # builds, checks for test code, makes release/No_Turrets-<version>.zip
python -I tools/package_release.py --check  # only the build and the check
python -I tools/make_icon.py                # draws release/icon.png
```

The csproj reads the game's DLLs from the default Steam folder, BepInEx and Harmony from a mod-manager profile, and
LethalConfig from a profile that has it (properties `GameManaged`, `Profile`, `LethalConfigDll`; override them on
the command line). It never copies the build anywhere. The release zip holds only `manifest.json`, `icon.png`,
`README.md` (the store page), `CHANGELOG.md`, `LICENSE` and `BepInEx/plugins/NoTurrets/NoTurrets.dll`.

## Testing

**Honest status for 0.2.0: no game run at all.**

- Done: the Release build compiles with no warnings against v81's `Assembly-CSharp` (publicized), and every patched
  method and field was checked in the decompiled v81 code (`RoundManager.SpawnMapObjects`,
  `RoundManager.currentLevel`, `SelectableLevel.indoorMapHazards`, `IndoorMapHazard`, `IndoorMapHazardType`,
  `RoundManager.increasedMapHazardSpawnRateIndex`, `RoundManager.mapPropsContainer`, `Turret.Start`,
  `RoundManager.DespawnPropsAtEndOfRound`). 0.2.0's hooks were checked against Brutal Company Minus 0.13.22 and
  Emergency Dice Updated 1.14.2, decompiled from that pack's copies.
- Not done: whether the hooks attach in the game with those two mods, any day with them, an automated solo load check (the game was in use when this was built), any landing, any replacement
  trap, any other mod's turrets, LethalConfig's menu, and multiplayer. A two-player session is planned before this
  stops being a pre-release.

## Licence

GPL-3.0. Contains nothing from the game or other mods. An unofficial fan mod, not connected to the game's developer.
