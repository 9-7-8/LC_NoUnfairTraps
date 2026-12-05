# No Turrets

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_NoTurrets/blob/HEAD/LICENSE)

**Sick of turning a corner in the facility and getting shredded by a turret you never had a chance to see?** No
Turrets takes them out of Lethal Company. No more spinning red lasers, no more crawling past doorways, no more losing
a full bag of scrap to a machine gun in a hallway. Install it and they're gone.

## Why install it

- **No more turret deaths.** The game's turrets simply never spawn, on every moon, vanilla or modded.
- **No more turret days.** With [Brutal Company Minus](https://thunderstore.io/c/lethal-company/p/DrinkableWater/Brutal_Company_Minus/)
  or [Emergency Dice](https://thunderstore.io/c/lethal-company/p/slayer6409/Emergency_Dice_Updated/) installed, their
  turret events (Turrets, Outside Turrets, Grabbable Turrets, Mobile Turrets, Warzone; Ship Turret, Turret hell) simply
  never come up: you get one of their other events instead, so the chaos stays and the turrets don't.
- **Turrets from any other mod too.** Anything else that drops turrets on you gets them removed a moment after they
  appear.
- **Or keep the danger, just change it.** Prefer landmines? Spike traps? Set `ReplaceTurretsWith` and every turret
  becomes that trap instead, or a random one, so the facility stays just as dangerous, only fairer.
- **Only the host needs it.** Your friends don't have to install anything: they just won't see turrets in your lobby.
- **Works out of the box.** On by default, no setup.

## Problems this fixes

If you've searched for any of these, this mod is for you:

- How to remove or disable turrets in Lethal Company
- Lethal Company turret too strong / turrets are annoying / turret one-shot
- No turrets mod for v81
- Replace turrets with landmines
- Turret events from other mods ruining runs
- Brutal Company Minus turrets / Warzone / outside turrets event, how to disable
- Emergency Dice "Turret hell" or "Ship Turret", how to turn off

## Settings

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | on | Turrets are removed. |
| `RemoveTurretEvents` | on | Brutal Company Minus and Emergency Dice never pick their turret events. Their "No Turrets" and "Turret Exploder" stay. |
| `ReplaceTurretsWith` | `None` | `None` = just remove them. `Random` = a random other trap from that moon. Or the name of one trap, like `Landmine` or `SpikeRoofTrapHazard`. Modded traps work too: the log lists every trap's name when you land. |

Change them in `BepInEx/config/nine78.noturrets.cfg` or in LethalConfig (if you have it). Only the host's settings count.

## What it leaves alone

**Turrets that are part of another mod's monster** (a turret riding on an enemy, for example), or that belong to
an item, a player or a vehicle, are left alone, so that mod keeps working. The log says each time it leaves one.

## Multiplayer and compatibility

- **Host only:** clients don't need it. If they have it, it does nothing on their side.
- **Not played in multiplayer yet, and not run in the game yet.** This is a pre-release. If something breaks,
  please [report it on GitHub](https://github.com/9-7-8/LC_NoTurrets/issues) with your `LogOutput.log` (check it for
  anything private first).

## Links

- Source code and how it works: [LC_NoTurrets on GitHub](https://github.com/9-7-8/LC_NoTurrets)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_NoTurrets/issues)

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_NoTurrets/issues/new) and leave us a comment with the link, so we can watch it.

## Licence

GPL-3.0. It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer.

## Testing

**Not tested in the game yet, and not tested in multiplayer.** 0.2.0 was built and checked against the game's v81
code and the two event mods' code; no game run has been made with it so far. Test runs will be listed here as they happen.

<details>
<summary>Every test run</summary>

| Date | What | Result |
|---|---|---|
| 2026-12-04 | 0.1.0: Release build against v81, patch targets checked in the decompiled game code | Builds, 0 warnings. No game run. |
| 2026-12-04 | 0.2.0: hooks checked in the decompiled code of Brutal Company Minus 0.13.22 and Emergency Dice Updated 1.14.2 | Builds, 0 warnings. No game run. |

</details>
