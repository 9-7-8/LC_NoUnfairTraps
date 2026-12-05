# No Unfair Traps

A BepInEx plugin for Lethal Company v81 that gives **every trap its own on/off switch**: the game's turrets, landmines,
spike roof traps and steam valves, and the traps other mods add. **Turrets and spike roof traps are off by default**;
everything else stays on until you switch it off. Switched-off traps never spawn, copies other mods spawn later are
removed a moment after they appear, and other mods' events for them (Brutal Company Minus, Emergency Dice) are kept
from being picked. Optionally, switched-off traps are replaced with a kept one. This page is for developers and
modders. Players want the store page.

- **Store page (player-facing):** [release/README.md](release/README.md). Not on Thunderstore yet; the
  Thunderstore-format zip is on the [GitHub releases](https://github.com/9-7-8/LC_NoUnfairTraps/releases) page.
- **Changelog:** [release/CHANGELOG.md](release/CHANGELOG.md). **Licence:** GPL-3.0, [LICENSE](LICENSE).
- Plugin GUID `nine78.nounfairtraps`, version 0.3.0. Was **No Turrets** (`nine78.noturrets`, repo LC_NoTurrets,
  0.1.0 and 0.2.0) until 0.3.0: new GUID, so settings start fresh.
- Hard dependency: BepInEx 5. Soft dependencies (only so they load first when installed): LethalConfig, Brutal
  Company Minus, Emergency Dice Updated. Other mods are found at run time by GUID and reached by reflection.
- **Status: pre-release.** It builds and every patch target was checked in decompiled code, but **it has not been run
  in the game yet, and has not been played in multiplayer.** See [Testing](#testing).

## What it does

- **The game's trap placement:** while the host places a moon's indoor traps, every entry for a switched-off trap rolls
  0, or (with `ReplaceRemovedWith` set) becomes the chosen kept trap with the removed trap's own spawn curve.
- **Traps spawned any other way** (other mods' code, interior tiles, moon scenes): on the host, two frames after a
  switched-off trap's `NetworkObject` spawns, it is despawned and destroyed (an in-scene one is despawned and
  deactivated). With `ReplaceRemovedWith` set, the chosen trap is spawned first at its position and facing.
- **Left alone:** a trap inside or above an `EnemyAI` (a turret on a monster), on a player, inside an item (Brutal
  Company Minus's grabbable turrets and mines), on a vehicle, or a game trap carrying another mod's script (that mod's
  special version, such as a turret that follows a monster's head without being its child). Each gets a log line.
- **Other mods' trap events** follow their trap's switch (setting `RemoveTrapEvents`): see below.
- **Host only.** Clients need nothing. A client without it simply never sees the switched-off traps.
- **Log:** at landing, "Traps on <moon>: ..." lists that moon's traps (switched-off ones marked) and the names
  `ReplaceRemovedWith` accepts; at the end of the round one line counts what was stopped, removed and replaced; and
  "New trap found: <name>" the first time a modded trap gets its switch.

### Settings (`BepInEx/config/nine78.nounfairtraps.cfg`, or LethalConfig)

| Setting | Default | What it does |
|---|---|---|
| `General/Enabled` | `true` | The whole mod. |
| `General/ReplaceRemovedWith` | `None` | `None` = nothing in their place. `Random` = a random kept trap on this moon (any moon's if it has none; in the mineshaft only traps allowed there). Or a kept trap's name (hazard prefab name or `IndoorMapHazardType` name; case, spaces and punctuation ignored; a unique start is enough). Plain text, because modded trap names are only known once levels load. |
| `General/RemoveTrapEvents` | `true` | Other mods' events for switched-off traps aren't picked (see below). |
| `Traps/Turrets` | **`false`** | The game's turrets (any prefab with a `Turret` component). |
| `Traps/Landmines` | `true` | The game's landmines (`Landmine` component). |
| `Traps/SpikeRoofTraps` | **`false`** | The game's spike roof traps, the ceiling-to-floor crushers (`SpikeRoofTrap` component, prefab `SpikeRoofTrapHazard`). |
| `Traps/SteamValves` | `true` | The game's steam valves (`SteamValveHazard`). |
| `Traps/BigBertha`, `Traps/OldSeamine`, `Traps/BananaPeels`, `Traps/GullibleWriting`, `Traps/SCP106CorrosionTraps`, `Traps/RatNests` | `true` | Known traps from other mods (table below), bound at start-up so they show in LethalConfig before the first landing. |
| `Traps/<PrefabName>` | `true` | Any other trap found in a moon's trap list (named after its prefab), or any spawned object with a component implementing the game's `IIndoorMapHazard` (named after that class). Bound the first time it's seen. |

A trap is recognised by component first (`Turret`, `Landmine`, `SpikeRoofTrap`, `SteamValveHazard`, the known modded
classes, then `IIndoorMapHazard`), then by known prefab name, then named after its prefab. So interiors and moons that
carry their own copies of the game's traps (Site112, SCP Foundation, Crest, Scald, ...) follow the game's switches.

## Traps from other mods

Every mod in a 222-folder v81 pack was searched: every DLL for trap markers, 25 candidates decompiled, every asset
bundle read (scripts, GameObjects, `SpawnSyncedObject` / `RandomMapObject` targets, Dusk definitions), and the configs.

| Trap | Mod (version, GUID) | How it gets in | How it's controlled |
|---|---|---|---|
| Big Bertha (giant mine; class `Bertha`, prefab `Bertha`) | [Surfaced](https://thunderstore.io/c/lethal-company/p/SurfacedTeam/Surfaced/) 1.7.1, `Surfaced` | DawnLib inside hazard; also spawned by the Rodrigo plush item (`RodrigoPlush.SpawnPrefabServerRpc`) | `Traps/BigBertha`: hazard-list filter; plush spawns removed after they appear |
| Old Seamine (class `Seamine`) | Surfaced 1.7.1 | Same as Big Bertha | `Traps/OldSeamine`: same |
| Banana peel (prefab `BozorosBananaPeel`) | [Bozoros](https://thunderstore.io/c/lethal-company/p/LethalMatt/Bozoros/) 3.0.4, `LethalMatt.Bozoros` | DawnLib inside hazard; DawnLib outside object on some moons | `Traps/BananaPeels`: hazard-list filter inside; outside, DawnLib's placement is skipped if it's networked (see the DawnLib row) |
| Gullible writing (prefab `GullibleWriting`) | Bozoros 3.0.4 | DawnLib inside hazard | `Traps/GullibleWriting`: hazard-list filter |
| Steam valves (vanilla `SteamValveHazard`) | Baked into the Bozoros circus interior (41 `SpawnSyncedObject` points) | `RoundManager.SpawnSyncedProps` | `Traps/SteamValves`: removed after they spawn |
| SCP-106 corrosion trap (`SCP106.Scripts.SCP106Trap`) | [PSCP106](https://thunderstore.io/c/lethal-company/p/ProjectSCP/PSCP106/) 1.1.4, `project_scp.scp_106` | Dropped by SCP-106 every 45 s, inline in `SCP106EnemyAI.Update` | `Traps/SCP106CorrosionTraps`: the host keeps `createTrapTimer` full; any that still spawn are removed |
| Rat nest (`Rats.RatNest`, spawns rats) | [Rats](https://thunderstore.io/c/lethal-company/p/Snowlance/Rats/) 1.4.2, `Snowlance.Rats` | DawnLib inside hazard | `Traps/RatNests`: hazard-list filter (on by default; it's an enemy spawner more than a trap) |
| Real landmines from an SCP-513 hallucination | [HeavyItemSCPs](https://thunderstore.io/c/lethal-company/p/ProjectSCP/HeavyItemSCPs/) 2.0.0 | `HallucinationManager.SpawnFakeLandminesAroundPlayer` via SnowyLib | `Traps/Landmines`: removed after they spawn |
| Vanilla turrets, landmines, spike traps in modded interiors and moons | LethalLevelLoader 1.7.13 interiors (Site112, SCP Foundation), and moon bundles | The level's or interior's hazard list | Their vanilla switches |

**Load-order hooks (so the filter isn't undone):**
- **LethalLevelLoader 1.7.13** (`imabatby.lethallevelloader`) adds each interior's own hazards in a `SpawnMapObjects`
  prefix (priority 200) and takes them out in a postfix (200). Our prefix runs last (`Priority.Last`,
  `HarmonyAfter`) so it sees them; the real list is put back in a postfix that runs first (`Priority.First`,
  `HarmonyBefore`) so LLL's postfix can take its entries out of the real list; a finalizer does it after an error.
- **DawnLib 0.9.27** (`com.github.teamxiaolan.dawnlib`) sets its inside traps' curves, and adds missing entries, in its
  MonoMod hook on `SpawnMapObjects` (`MapObjectRegistrationHandler.UpdateMapObjectSpawnWeights`, which calls
  `UpdateIndoorMapHazardSpawnWeightsOnLevel`), whose order against Harmony isn't fixed. A transpiler on that hook adds a
  call right after the curve update that filters the list again. Outside, a transpiler on its `SpawnOutsideHazards` hook
  (`SpawnOutsideMapObjects`) sends each `HandleSpawningOutsideObjects` call through No Unfair Traps, which skips
  switched-off traps on the host, **only for networked ones**: non-networked outside objects are placed by every player
  from the same random numbers, and skipping one on the host alone would move everyone else's.
  0.3.0 patched the two called methods directly; on the game's Mono a Harmony copy of them fails to compile ("IL Compile
  Error"; both call DawnLib's generic `GetFor(in SpawnWeightContext)`), so 0.3.1 patches the hooks that call them instead.

**Found and not covered:**
- Non-networked DawnLib outside objects that are switched off still appear (see above). Whether the Bozoros banana
  peel is networked outside wasn't checked.
- Moonswept 1.4.0's "Mobile Turret" is an enemy (`EnemyAI`), not a trap: use Moonswept's own enemy setting.
- Enemy-placed webs (Wesley's Enemy Variants, Arachnophilia) are part of their monsters.
- Code with no installed content: Wesley's InteriorTools (MoldSpikes, CuttableWire), JLL `JBlowerFan`,
  WesleyMoonScripts `LoneTrap`. If a moon using them is added, networked ones with `IIndoorMapHazard` or in a hazard
  list get switches automatically; others would need a hook.
- SCP Foundation's tesla tiles have no damage component (look decorative; unverified). Fans, flames and steam on
  Summit, Crest and Secret Labs are meshes and particles. Scald's JLL `DamageTrigger` zones are terrain, not traps.
- The Thing 1.0.8's escape room holds 18 steam valves; it's built after level generation, so they probably never spawn
  (unverified); if they do, `Traps/SteamValves` removes them.
- Mods that only read, patch or react to traps: Company R&D, Modpack Harmonizer, Coroner (+ Integrations),
  EverythingCanDieAlternative, SpectateEnemies, LandMineFartReverb, HazardControl, Kill It With Shovel, Lategame
  Upgrades, SCPContainer, Wheelbarrow, SolidLib, SnowyLib, TestAccountCore, itolib, Biodiversity, Locker, Lethal
  Anomalies.

## Other mods' trap events

Both are soft dependencies (GUID via `Chainloader.PluginInfos`, reflection). A version other than the one checked
logs one warning and is still tried; anything not found is skipped.

| Mod | Version checked | Events / effects and the switch they follow | What No Unfair Traps does |
|---|---|---|---|
| [Brutal Company Minus](https://thunderstore.io/c/lethal-company/p/DrinkableWater/Brutal_Company_Minus/) | 0.13.22 (`Drinkable.BrutalCompanyMinus`) | Turrets: `Turrets`, `OutsideTurrets`, `GrabbableTurrets`, `MobileTurrets` (Moonswept's walking turret). Landmines: `Landmines`, `OutsideLandmines`, `GrabbableLandmines`, `Roomba` (moving landmines). Both: `Warzone`. Spike roof traps: `SpikeTraps`. `Hell`, `OldBirds`, `Nutcracker` and any event set up to "spawn with" one of these no longer pull it in. Its `NoTurrets`, `NoLandmines`, `NoSpikeTraps` stay. `RealityShift` (scrap may turn into a landmine) isn't covered. | Left out of the pick for that day (the other weights renormalize) and removed from every "spawn with" list for the pick; `Execute` of each is skipped as a backstop (events forced from its terminal). |
| [Emergency Dice Updated](https://thunderstore.io/c/lethal-company/p/slayer6409/Emergency_Dice_Updated/) | 1.14.2 (`Theronguard.EmergencyDice`) | Turrets: `Ship Turret`, `Turret hell`. Landmines: `Mine overflow`, `Mine overflow outside`, `Moving Landmines`, `Silent mine`. Spike roof traps: `BS` (a big spike drop), `Spike overflow outside`. Custom trap effects (`DynamicTrapEffect`, from its config; none in the checked pack) follow the switch of any trap they name. `Turret Exploder` and `Mine Exploder` stay. Code Rebirth's flash turret effects (`Flashers`, `Paparazzi`, `Chrome Dome`) aren't gun turrets and stay. | Taken out of the lists a die rolls from (other effects come up instead); the methods that place the traps are skipped on the host as a backstop. Clients get the host's list. A trap switched back on needs a game restart for its effects to return. |

### Patched methods

**The game (v81, `Assembly-CSharp`, `Unity.Netcode.Runtime`):**

| Method | Patch |
|---|---|
| `StartOfRound.Start()` | Postfix (last): gives every trap in every moon's `indoorMapHazards` its switch and remembers its prefab hash. |
| `RoundManager.SpawnMapObjects()` | Prefix (last, after LLL) + postfix (first, before LLL) + finalizer: swaps `currentLevel.indoorMapHazards` for a filtered copy and always puts the real array back, so the level asset is never left changed. Entries keep their indexes (`increasedMapHazardSpawnRateIndex` still points at the same one). Only runs on the server. |
| `NetworkObject.SpawnInternal(bool, ulong, bool)` | Postfix: on the server, a spawned object that is a switched-off trap (by prefab hash, then components) is removed two frames later. |
| `Turret.Start()`, `Landmine.Start()`, `SpikeRoofTrap.Start()` | Postfix: the same check, for in-scene traps that don't go through `SpawnInternal` on the host. |
| `RoundManager.DespawnPropsAtEndOfRound(bool)` | Prefix: the round's log line. |

**Other mods (only when installed):**

| Method | Patch |
|---|---|
| `BrutalCompanyMinus.Minus.EventManager.ChooseEvents(out List<MEvent>)` | Prefix + finalizer (host): `EventManager.events` and each event's `EventsToSpawnWith` swapped for filtered copies, put back afterwards. |
| `BrutalCompanyMinus.Minus.Events.<event>.Execute()` for the ten events above | Prefix: skipped on the host while its trap is off. |
| `MysteryDice.Dice.DieBehaviour.Config()`, `MysteryDice.MysteryDice.RegisterNewEffect`, `MainRegisterNewEffect` | Postfix: removes blocked effects from `DieBehaviour.AllowedEffects`, `AwfulEffects`, `BadEffects`, `GoodEffects`, `GreatEffects`, `MixedEffects` and `DiceGalAI.GalEffects` (also once at start-up). `AllEffects` / `CompleteEffects` are left alone: its debug menu looks effects up there by name. |
| `MysteryDice.Dice.DieBehaviour.SetupDiceEffects()` | Prefix: the same clean-up before a die copies `AllowedEffects`. |
| `MysteryDice.Effects.ShipTurret.SpawnTurretsShip`, `TurretHell.SpawnTurrets`, `MineOverflow.SpawnMoreMines`, `MineOverflowOutside.SpawnMoreMinesOutside`, `BIGSpike.SpawnBIGSpike`, `SpikeOverflowOutside.SpawnSpikeOutside` | Prefix: skipped on the host while its trap is off. |
| `Dawn.MapObjectRegistrationHandler.UpdateMapObjectSpawnWeights(orig_SpawnMapObjects, RoundManager)` (DawnLib's hook) | Transpiler: after its `UpdateIndoorMapHazardSpawnWeightsOnLevel` call, filters the swapped list again. |
| `Dawn.MapObjectRegistrationHandler.SpawnOutsideMapObjects(orig_SpawnOutsideHazards, RoundManager)` (DawnLib's hook) | Transpiler: its `HandleSpawningOutsideObjects` call goes through No Unfair Traps, which skips a switched-off networked outside trap on the host. |
| `SCP106.Scripts.SCP106EnemyAI.Update()` | Prefix (host): keeps `createTrapTimer` at `createTrapDelay` while its trap is off. |

Notes:
- `SelectableLevel.spawnableMapObjects` still exists in v81 but the game's own code no longer reads it; indoor traps
  come from `indoorMapHazards`. (Some mods still read or write the old field, such as Emergency Dice's trap list.)
- The traps before a switched-off entry are placed exactly as in vanilla; later ones can land elsewhere, because the
  zeroed entry draws no positions. Only the host places traps, so this doesn't matter for multiplayer.
- The log can't say how many traps the game would have rolled; it counts switched-off entries, plus removed spawns.

## Files

- `src/NoUnfairTraps/Plugin.cs`: settings, start-up.
- `src/NoUnfairTraps/Traps.cs`: recognising traps, their switches, picking replacements.
- `src/NoUnfairTraps/TrapBlocker.cs`: the game patches; `Runner` (hidden `DontDestroyOnLoad` object for the waits).
- `src/NoUnfairTraps/TrapEvents.cs`: Brutal Company Minus and Emergency Dice.
- `src/NoUnfairTraps/ModHooks.cs`: DawnLib, PSCP106, Emergency Dice custom trap effects.
- `src/NoUnfairTraps/LethalConfigSupport.cs`: the LethalConfig helper shared with our other mods.

## Building

```
dotnet build -c Release src/NoUnfairTraps
python -I tools/package_release.py          # builds, checks for test code, makes release/No_Unfair_Traps-<version>.zip
python -I tools/package_release.py --check  # only the build and the check
python -I tools/make_icon.py                # draws release/icon.png
```

The csproj reads the game's DLLs from the default Steam folder, BepInEx and Harmony from a mod-manager profile, and
LethalConfig from a profile that has it (properties `GameManaged`, `Profile`, `LethalConfigDll`). It never copies the
build anywhere. The release zip holds only `manifest.json`, `icon.png`, `README.md` (the store page),
`CHANGELOG.md`, `LICENSE` and `BepInEx/plugins/NoUnfairTraps/NoUnfairTraps.dll`.

## Testing

**0.3.1 (2026-12-05), one automated solo run** (a profile with only Bozoros 3.0.4, DawnLib 0.9.27, LethalLevelLoader and their
libraries, Banana peels and Gullible writing switched off; Modpack Builder smoke test with Blame Finder): main menu, new save,
landing on Experimentation, death, ship leaving: 0 errors, 0 exceptions. The log showed "DawnLib found: its traps follow
their switches inside and (networked ones) outside" (0.3.0's "IL Compile Error" warning is gone), "DawnLib outside trap
BozorosBananaPeel not placed: BananaPeels is switched off", and the round line "the game's trap entries switched off:
Turrets x1, BananaPeels x1, GullibleWriting x1". Still not tested: a replacement trap, removal of traps spawned another way, the
Brutal Company Minus / Emergency Dice events in play, and multiplayer.

**Status for 0.3.0: no game run at all.**

- Done: the Release build compiles with no warnings; every patched method and field was checked in decompiled code:
  the game (v81), Brutal Company Minus 0.13.22, Emergency Dice Updated 1.14.2, LethalLevelLoader 1.7.13, DawnLib
  0.9.27, PSCP106 1.1.4, Surfaced 1.7.1, Bozoros 3.0.4, Rats 1.4.2, HeavyItemSCPs 2.0.0 (from that pack's copies).
- Not done: any game run. So untested: that the patches attach, the LLL/DawnLib ordering at run time, the "Traps on"
  and "New trap found" lines, any replacement trap, removal of spawned traps (including in-scene ones and steam
  valves), every mod hook above, LethalConfig showing switches added after start-up, and multiplayer. A two-player
  session is planned before this stops being a pre-release.

## Licence

GPL-3.0. Contains nothing from the game or other mods. An unofficial fan mod, not connected to the game's developer.
