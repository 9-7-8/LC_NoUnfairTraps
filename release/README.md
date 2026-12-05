# No Unfair Traps

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_NoUnfairTraps/blob/HEAD/LICENSE)

**Shredded by a turret you never saw? Flattened by a ceiling that dropped out of nowhere?** No Unfair Traps lets
you switch off the traps you think are cheap. Out of the box it removes the two worst offenders, **turrets** and
**spike roof traps** (the ceiling-to-floor crushers), and gives every other trap its own switch: landmines, steam
valves, and the traps your other mods add.

## Why install it

- **Pick your own danger.** One on/off switch per trap. Turrets and spike roof traps start off; everything else stays
  until you say so.
- **Works with modded traps.** Traps from other mods get their own switch automatically, by name: Big Bertha and the
  Old Seamine (Surfaced), banana peels and gullible writing (Bozoros), SCP-106's corrosion traps, and anything new a
  moon or interior brings.
- **No more trap days.** With Brutal Company Minus or Emergency Dice installed, their events for switched-off traps
  (Turrets, Warzone, Spike Traps, Turret hell, Mine overflow and the rest) never come up: you get their other events
  instead, so the chaos stays.
- **Or swap them.** Set `ReplaceRemovedWith` to `Landmine`, `Random` or any trap you kept, and the facility stays just
  as dangerous, only fairer.
- **Only the host needs it.** Friends don't have to install anything.

## Problems this fixes

If you've searched for any of these, this mod is for you:

- How to remove or disable turrets in Lethal Company
- Disable spike roof trap / ceiling crusher trap / spike trap instakill
- Turn off landmines, remove traps from the facility
- Lethal Company traps unfair, turret too strong, v81 trap mod
- Brutal Company Minus Warzone / Turrets / Spike Traps event, how to turn off
- Emergency Dice Turret hell / Mine overflow, how to disable

## Settings

| Setting | Default | What it does |
|---|---|---|
| `Traps/Turrets` | **off** | The game's turrets. |
| `Traps/SpikeRoofTraps` | **off** | The ceiling-to-floor spike crushers. |
| `Traps/Landmines` | on | Landmines. |
| `Traps/SteamValves` | on | Steam valves. |
| `Traps/<modded trap>` | on | One switch per trap from other mods. The log says "New trap found" when one gets a switch. |
| `ReplaceRemovedWith` | `None` | `None`, `Random`, or the name of a trap you kept. The log lists every trap's name when you land. |
| `RemoveTrapEvents` | on | Other mods' events for switched-off traps never come up. |

Change them in `BepInEx/config/nine78.nounfairtraps.cfg` or in LethalConfig. Only the host's settings count.

**Coming from No Turrets?** This is the same mod, renamed. Its settings start fresh: turrets are still off by default.

## What it leaves alone

Traps that are part of a monster (a turret riding on an enemy), an item, a player or a vehicle, so the mods that own
them keep working. The log says each time it leaves one.

## Multiplayer and compatibility

- **Host only:** clients don't need it.
- **Not played in multiplayer yet, and not run in the game yet.** This is a pre-release. If something breaks,
  please [report it on GitHub](https://github.com/9-7-8/LC_NoUnfairTraps/issues) with your `LogOutput.log` (check it
  for anything private first).

## Links

- Source code, every trap it knows and how: [LC_NoUnfairTraps on GitHub](https://github.com/9-7-8/LC_NoUnfairTraps)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_NoUnfairTraps/issues)

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_NoUnfairTraps/issues/new) and leave us a comment with the link, so we can watch it.

## Licence

GPL-3.0. It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer.

## Testing

**Not tested in the game yet, and not tested in multiplayer.** 0.3.0 was built and checked against the code of the
game and of every mod it hooks; no game run has been made with it so far.

<details>
<summary>Every test run</summary>

| Date | What | Result |
|---|---|---|
| 2026-12-04 | No Turrets 0.1.0: Release build, patch targets checked in the decompiled v81 code | Builds, 0 warnings. No game run. |
| 2026-12-04 | No Turrets 0.2.0: hooks checked against Brutal Company Minus 0.13.22 and Emergency Dice Updated 1.14.2 | Builds, 0 warnings. No game run. |
| 2026-12-04 | 0.3.0: hooks checked against the game, LethalLevelLoader, DawnLib, PSCP106 and the trap mods in a 222-mod pack | Builds, 0 warnings. No game run. |

</details>
