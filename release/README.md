# No Unfair Traps

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_NoUnfairTraps/blob/HEAD/LICENSE)

**Shredded by a turret you never saw? Flattened by a ceiling that dropped out of nowhere?** No Unfair Traps gives
every trap a switch: hide it, spawn it switched off, let your crew earn the off switch with Company R&D, or leave it
as in the game. Turrets spawn switched off by default.

## What you get

- **Four choices per trap.** `Hide` (never spawns), `SpawnOff` (spawns switched off), `CompanyRnD` (switched off once
  your crew has researched it with Company R&D) or `Vanilla` (as in the game). Turrets, landmines, spike roof traps,
  steam valves, and the traps your other mods add.
- **Switched off, not gone.** Walk up to a switched-off turret, landmine or spike trap and hold E, or type its code at
  the terminal, to switch it back on.
- **Works with modded traps.** Big Bertha and the Old Seamine (Surfaced), banana peels and gullible writing (Bozoros),
  SCP-106's corrosion traps and rat nests (Rats) have their own switch, and anything new a moon or interior brings gets
  one by name. Traps with no off state are hidden when switched off.
- **Mobs that can't move count too.** With Extermination Crew installed, the mobs it calls traps (such as the Vile
  Vending Machine and the Spark Tower) get the same choice.
- **No more trap days.** With Brutal Company Minus or Emergency Dice installed, their events for switched-off traps
  (Turrets, Warzone, Spike Traps, Turret hell, Mine overflow and the rest) never come up. You get their other events.
- **Or swap them.** Set `ReplaceRemovedWith` to `Random` or a trap you kept, and hidden traps are replaced.
- **Left alone:** traps that are part of a monster, an item, a player or a vehicle, so the mods that own them keep
  working.

Problems this fixes: how to remove or disable turrets in Lethal Company, disable the spike roof trap or ceiling
crusher, turn off landmines, remove traps from the facility, turn off Brutal Company Minus's Warzone, Turrets and Spike
Traps events, disable Emergency Dice's Turret hell and Mine overflow.

## What it needs

- Lethal Company v81 and [BepInEx 5](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/).
- **Only the host needs it.** Friends without it see the same switched-off traps and can use the terminal codes.
  Holding E needs the mod. Only the host's settings count.
- Works with [Company R&D](https://github.com/9-7-8/company-rnd) (each trap's shut-off is a research project),
  [Extermination Crew](https://github.com/9-7-8/LC_ExterminationCrew), Brutal Company Minus, Emergency Dice Updated,
  DawnLib, LethalLevelLoader and [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/).

## Settings

In `BepInEx/config/nine78.nounfairtraps.cfg` or LethalConfig's menu.

| Setting | Default | What it does |
|---|---|---|
| `[Trap: Turrets] Mode` | `SpawnOff` | The game's turrets. |
| `[Trap: Landmines] Mode`, `[Trap: SpikeRoofTraps] Mode`, `[Trap: SteamValves] Mode` | `CompanyRnD` | The game's other traps. |
| `[Trap: <modded trap>] Mode` | `CompanyRnD` for known ones, `Vanilla` for new finds | One section per trap from other mods. The log says "New trap found" when one gets its section. |
| `ReplaceRemovedWith` | `None` | `None`, `Random`, or the name of a trap you kept. The log lists every trap's name when you land. |
| `RemoveTrapEvents` | on | Other mods' events for switched-off traps never come up. |

**Without Company R&D, `CompanyRnD` switches off spike roof traps (and turrets, if set to it) and leaves the rest as in
the game.** The log says so once. Set each trap's Mode to choose yourself.

## Install

Download the zip from the [releases page](https://github.com/9-7-8/LC_NoUnfairTraps/releases) and import it in your mod
manager (r2modman or Gale: import local mod), or copy the zip's `BepInEx` folder into the game folder.

## Known limits

- Some outside objects from DawnLib mods that every player places on their own computer can't be removed by the host
  alone, so they still appear when switched off.
- Emergency Dice: a trap switched back on needs a game restart for its dice effects to return.
- Brutal Company Minus's `RealityShift` (scrap may turn into a landmine) isn't covered.

## Testing

Tested with automated game runs on v81 with the Core essentials of the Modpack Builder list and Blame Finder: solo on
Titan and Artifice, with and without Company R&D, and with two game copies over LAN. Those runs covered the four modes,
the E prompt and the terminal codes. The trap mobs, replacement traps and the Brutal Company Minus and Emergency Dice
events have not been tested in the game. Not yet played by two people; it stays a pre-release until then.

## Licence

[GPL-3.0](https://github.com/9-7-8/LC_NoUnfairTraps/blob/HEAD/LICENSE). It contains nothing from the game or other mods.
This is an unofficial fan mod, not connected to the game's developer.

Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_NoUnfairTraps/issues) (check your `LogOutput.log` for
anything private before you attach it). Making a video with our mods? Please open an issue with the link, so we can
watch it. Developers: see [DEVELOPERS.md](https://github.com/9-7-8/LC_NoUnfairTraps/blob/HEAD/DEVELOPERS.md).
