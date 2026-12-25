# No Unfair Traps

A BepInEx plugin for Lethal Company v81 that gives **every trap four choices**: the game's turrets, landmines, spike
roof traps and steam valves, and the traps other mods add. Each trap can be **hidden** (never spawns), **spawned
switched off** (hold E at it, or type its code at the terminal, to switch it back on), **switched off once Company R&D
has researched it** (the default for every known trap), or left **as in the game**. Hidden traps' copies spawned later
by other mods are removed, and other mods' events for them (Brutal Company Minus, Emergency Dice) are kept from being
picked. Optionally, hidden traps are replaced with a kept one. This page is for developers and modders. Players want
the store page.

- **Store page (player-facing):** [release/README.md](release/README.md). Not on Thunderstore yet; the
  Thunderstore-format zip is on the [GitHub releases](https://github.com/9-7-8/LC_NoUnfairTraps/releases) page.
- **Changelog:** [release/CHANGELOG.md](release/CHANGELOG.md). **Licence:** GPL-3.0, [LICENSE](LICENSE).
- Plugin GUID `nine78.nounfairtraps`, version 0.4.9. Was **No Turrets** (`nine78.noturrets`, repo LC_NoTurrets,
  0.1.0 and 0.2.0) until 0.3.0: new GUID, so settings start fresh.
- Hard dependency: BepInEx 5. Soft dependencies (only so they load first when installed): LethalConfig, Brutal
  Company Minus, Emergency Dice Updated, Company R&D (0.4.0: its `Api.AddUnlock` / `Api.IsResearched`, in the Company R&D build after 2026-12-08), Extermination Crew (0.4.4: its `Api.IsTrap`). Other mods are found at run time by GUID and reached by reflection.
- **Status: pre-release.** 0.4.1 ran in the game without Company R&D on its defaults (solo Titan, LAN). 0.4.0 ran in the game: solo on Titan and Artifice (with and without Company R&D) and with two
  game copies over LAN; not played by two people yet. See [Testing](#testing).

## What it does

- **Four modes per trap (0.4.0)**, each trap in its own settings section `[Trap: <name>]`, key `Mode`:
  - `Hide`: never spawns (everything below about switched-off traps in 0.3.x now means `Hide`).
  - `SpawnOff`: spawns, then the host switches it off through the game's own toggle (`Turret.ToggleTurretEnabled`,
    `Landmine.ToggleMine`, `SpikeRoofTrap.ToggleSpikesEnabled`, synced to everyone), once the ship has landed (by then
    every player has the trap) or 2 s after a later spawn. Once only, so a trap a player switched on stays on. Traps
    with no off state of their own (steam valves, modded traps) are hidden instead.
  - `CompanyRnD` (default for every known trap, her answer to queue question 38, 2026-12-08): as in the game until
    Company R&D has researched that trap's project ("Turret Shut-Off", "Landmine Shut-Off", "Spike Trap Shut-Off", ...,
    added through `CompanyRnD.Api.AddUnlock` by reflection while the Mode is CompanyRnD), then like `SpawnOff`. Without
    Company R&D (0.4.1, her answer Q54, "Like 0.3"): turrets and spike roof traps act as `SpawnOff`, every other trap as
    `Vanilla` (`Traps.NoCrdDefault`), with one warning in the log; the start-up line says which. A trap found only in a moon's trap list starts as
    `Vanilla`, because those lists also hold things that aren't traps (a 2026-12-08 run found `MedKitMap` and `DataPC`).
  - `Vanilla`: as in the game.
- **Switching one back on** (both ways, her answer to Q38): hold E at it (`Switch on : [E]`, a trigger box at the
  trap, shown only while it's off), or type its code at the terminal, which switches it on at once (the game would
  switch it off again and back on after the cooldown). A player without the mod can still use the code: the game then
  switches the trap on when the code's cooldown ends. A trap that's on still goes off for the cooldown, as in the game.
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
| `Trap: Turrets/Mode` | `SpawnOff` (since 0.4.3) | The game's turrets (any prefab with a `Turret` component). |
| `Trap: Landmines/Mode` | `CompanyRnD` | The game's landmines (`Landmine` component). |
| `Trap: SpikeRoofTraps/Mode` | `CompanyRnD` | The game's spike roof traps, the ceiling-to-floor crushers (`SpikeRoofTrap` component, prefab `SpikeRoofTrapHazard`). |
| `Trap: SteamValves/Mode` | `CompanyRnD` | The game's steam valves (`SteamValveHazard`; no off state, so switched off = hidden). |
| `Trap: BigBertha/Mode`, `OldSeamine`, `BananaPeels`, `GullibleWriting`, `SCP106CorrosionTraps`, `RatNests` | `CompanyRnD` | Known traps from other mods (table below), bound at start-up so they show in LethalConfig before the first landing. No off state known, so switched off = hidden. |
| `Trap: <PrefabName>/Mode` | `Vanilla` | Anything else found in a moon's trap list (named after its prefab), or any spawned object with a component implementing the game's `IIndoorMapHazard` (named after that class). Bound the first time it's seen. |

0.3.x's `[Traps]` on/off keys are dropped from the file at start-up (BepInEx's orphaned entries), so 0.4.0 starts from
the new defaults.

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

## Mobs that are traps (0.4.4)

The owner's rule (2026-12-13): a mob that can't move at all counts as a trap in all of our mods, and "our No Unfair Traps mod should
cover these new things considered as traps". Extermination Crew decides which mobs those are; this mod asks it by reflection
(`ExterminationCrew.Api.IsTrap(EnemyType)`, Extermination Crew 0.4.20 or later, soft dependency `nine78.exterminationcrew`), so its
lists and its `Counting/Traps` / `Counting/NotTraps` settings decide here too. Without it, nothing here runs. `EnemyTraps.cs`.

How each rule of this mod applies to them:

| Rule | For trap mobs |
|---|---|
| A `[Trap: <name>]` Mode per trap | Yes: bound when the moons' enemy lists are read (`StartOfRound.Start`), named after the mob (`Trap: VileVendingMachine`), logged "Trap mob found". Default `CompanyRnD`, like every known trap. |
| `Hide` | Yes: on the host, two frames after the mob spawns, `RoundManager.DespawnEnemyOnServer` (its spawn power is given back). Logged and counted in the round's "removed" line. |
| `SpawnOff` | As `Hide`: a mob has no off state this mod can set (the same as the modded traps). |
| `CompanyRnD` | Yes: a Company R&D project "<name> Shut-Off" ("... stop spawning"); once researched, as `Hide`. Without Company R&D: as in the game (only turrets and spike roof traps are switched off then). |
| Hold E / terminal code to switch on | No: nothing is left to switch on. |
| The game's trap placement (`indoorMapHazards`) | No: mobs spawn from the enemy lists, not the trap list; they are removed after spawning instead. |
| At the Company (0.4.6) | Never removed there, whatever the Mode: the only trap mob at the Company is the Vile Vending Machine that [Vile Vending At The Company](https://github.com/9-7-8/LC_ModForks/tree/main/VileVendingAtCompany) places on purpose (scene `CompanyBuilding`, checked when it spawns and again before removal). |
| `ReplaceRemovedWith` | No: a map trap where a mob stood (often outside, where map traps never go) isn't a fair swap. |
| Other mods' trap events (`RemoveTrapEvents`) | No: Brutal Company Minus and Emergency Dice have no events that spawn these mobs. |
| Left alone when part of a monster, player, item or vehicle | Not needed: the check is on the mob itself. |
| The landing and end-of-round log lines | Yes: "Trap mobs: Vile Vending Machine (off), ..." on landing; removals in the round's line. |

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
| (same postfixes as above since 0.4.2; 0.4.0 to 0.4.1 had their own) `Turret.Start()`, `Landmine.Start()`, `SpikeRoofTrap.Start()`, every player | Postfix: a `Switch on : [E]` trigger (`InteractTrigger`, layer InteractableObject, tag InteractTrigger) next to the trap, not a child of it (a landmine reacts to colliders on it), enabled only while the trap is off. |
| `TerminalAccessibleObject.CallFunctionFromTerminal()` (0.4.0, every player) | Prefix: a trap that's off while its code isn't cooling down is switched on at once, and the original is skipped; otherwise the original runs. |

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
- `src/NoUnfairTraps/Traps.cs`: recognising traps (each trap-list prefab is looked at once and its kind remembered), their switches, picking replacements.
- `src/NoUnfairTraps/SwitchOn.cs`: switching a trap back on (E and the terminal code).
- `src/NoUnfairTraps/SelfTest/SelfTest.cs`: the game test, Debug builds only (the Release build leaves the folder out).
- `src/NoUnfairTraps/TrapBlocker.cs`: the game patches.
- `src/NoUnfairTraps/Runner.cs`: `Runner`, the hidden `DontDestroyOnLoad` object the short waits run in.
- `src/NoUnfairTraps/TrapEvents.cs`: Brutal Company Minus and Emergency Dice.
- `src/NoUnfairTraps/EnemyTraps.cs`: mobs Extermination Crew counts as traps (0.4.4).
- `src/NoUnfairTraps/ModHooks.cs`: DawnLib, PSCP106, Emergency Dice custom trap effects.
- `src/NoUnfairTraps/LethalConfigSupport.cs`: the LethalConfig helper shared with our other mods.
- `src/NoUnfairTraps/TypeFinder.cs`: finds other mods' types by full name without `AccessTools.TypeByName` (nor its hidden form, `AccessTools.Method("Type:Method")`), which walks every loaded type.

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

**0.4.2 (2026-12-09), slimmer patches** (the hold-E switch is now added from the same Turret/Landmine/SpikeRoofTrap.Start
postfixes that check each trap: 10 game patches instead of 13). Debug build, `--nut-test`, two game copies on Titan with
the Core essentials and Blame Finder: host and client each pass every check (turrets and spike traps off, landmines hidden,
prompts on every switched-off trap, E and the terminal code switch one on, a trap that's on still goes off with its code);
0 host/client differences, 0 reparent errors, nothing from No Unfair Traps in Blame Finder's reports.

**0.4.1 (2026-12-09), game test without Company R&D on the default modes** (Debug build, `--nut-test --nut-defaults`,
Modpack Builder's smoke test with the Core essentials set and Blame Finder; every Mode left on `CompanyRnD`):

| Run | Moon | Result |
|---|---|---|
| solo 1 | Titan | No turrets rolled, so the turret check failed (a test fault: it needed one). 2 spike traps off, 2 landmines on as in the game, one warning in the log, E and terminal codes work. The start-up line listed Landmines as switched off: fixed to say what each trap does. |
| solo 2 | Titan | 2 turrets and 1 spike trap off, 1 landmine on. All pass. |
| solo 3 | Titan | 1 turret and 1 spike trap off, no landmines rolled. All pass. |
| LAN, two game copies, release zip | Titan | Smoke test (menu, join, land, client death, orbit): 0 host/client differences, the warning once on each side, 0 reparent errors, nothing from No Unfair Traps in Blame Finder's reports. |

**0.4.0 (2026-12-08), game test** (Debug build, `--nut-test`, Modpack Builder's smoke test with the Core essentials set,
Modpack Harmonizer 0.1.24 and Blame Finder; Turrets and SpikeRoofTraps on SpawnOff, Landmines on Hide):

| Run | Moon | Result |
|---|---|---|
| solo 1 | Titan | 26 turrets and 1 landmine (SpawnOff then) all off, 27 of 27 with the prompt, E and the terminal code each switch one on, a trap that's on still goes off with its code. The E box was 6 m long (it took in the turret's laser): now sized at the trap. |
| solo 2 | Titan | 4 turrets off, no landmines (Hide), prompt box 1.3 x 1.6 x 1.3 m at the turret. No spike trap rolled. |
| solo 3 | Artifice | 5 turrets off, all checks pass. No spike trap rolled. |
| solo 4 | Titan | The test spawns a spike trap mid-round: switched off 2 s later, prompt box 0.9 x 2.5 x 2.5 m around plate and spikes, its terminal code switches it on. All pass. |
| solo 5, with Company R&D | Titan | Default modes: 10 research projects added (4 game traps, 6 known modded), traps as in the game while not researched. All pass. |
| LAN, two game copies | Titan | Host and client each pass every check (the client sees the host's switched-off traps, its own E and terminal code switch traps on for everyone); 0 host/client differences. |

0 "Only the server can reparent" errors and no errors from No Unfair Traps in Blame Finder's reports. Not tested in
the game: a trap switched off by a finished Company R&D research (the API is covered by Company R&D's own test), and
a real player's hold-E reach (the test calls the trigger's action).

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
