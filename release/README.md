# No Unfair Traps

![Lethal Company: made for v81](https://img.shields.io/badge/Lethal%20Company-made%20for%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: pre-release](https://img.shields.io/badge/status-pre--release-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_NoUnfairTraps/blob/HEAD/LICENSE)

**Shredded by a turret you never saw? Flattened by a ceiling that dropped out of nowhere?** No Unfair Traps gives
every trap four choices: **hide it**, **spawn it switched off** (hold E at it, or type its code at the terminal, to
switch it back on when you want the danger), **let your crew earn the off switch** by researching it with Company R&D,
or leave it **as in the game**. Turrets, landmines, spike roof traps, steam valves, and the traps your other mods add.

## Why install it

- **Pick your own danger.** Four choices per trap. Turrets start switched off. With Company R&D installed, every other
  trap starts as a research project: research "Landmine Shut-Off" and landmines spawn switched off from then on.
- **Switched off, not gone.** A switched-off turret or mine is still there: walk up and hold E, or punch in its code
  at the terminal, to switch it back on (for the brave, or for the monsters).
- **Works with modded traps.** Traps from other mods get their own switch automatically, by name: Big Bertha and the
  Old Seamine (Surfaced), banana peels and gullible writing (Bozoros), SCP-106's corrosion traps, and anything new a
  moon or interior brings.
- **Mobs that can't move count too.** With Extermination Crew installed, the mobs it calls traps (the Vile Vending
  Machine, Spark Tower, Tour Bus, Cadaver Growths) get the same choice: research their shut-off, or hide them outright.
- **No more trap days.** With Brutal Company Minus or Emergency Dice installed, their events for switched-off traps
  (Turrets, Warzone, Spike Traps, Turret hell, Mine overflow and the rest) never come up: you get their other events
  instead, so the chaos stays.
- **Or swap them.** Set `ReplaceRemovedWith` to `Landmine`, `Random` or any trap you kept, and the facility stays just
  as dangerous, only fairer.
- **Only the host needs it.** Friends without it see the same switched-off traps and can use the terminal codes; holding E needs the mod.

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
| `[Trap: Turrets] Mode` | `CompanyRnD` | The game's turrets. |
| `[Trap: SpikeRoofTraps] Mode` | `CompanyRnD` | The ceiling-to-floor spike crushers. |
| `[Trap: Landmines] Mode` | `CompanyRnD` | Landmines. |
| `[Trap: SteamValves] Mode` | `CompanyRnD` | Steam valves (switched off = hidden: they have no off state). |
| `[Trap: <modded trap>] Mode` | `CompanyRnD` for known ones, `Vanilla` for new finds | One section per trap from other mods. The log says "New trap found" when one gets its section. |
| `ReplaceRemovedWith` | `None` | `None`, `Random`, or the name of a trap you kept: put in place of hidden traps. The log lists every trap's name when you land. |
| `RemoveTrapEvents` | on | Other mods' events for hidden traps never come up. |

Each Mode is `Hide`, `SpawnOff`, `CompanyRnD` or `Vanilla`. **Without Company R&D, `CompanyRnD` switches off turrets and
spike roof traps and leaves the rest as in the game** (the log says so once): set each trap's Mode to choose yourself.

Change them in `BepInEx/config/nine78.nounfairtraps.cfg` or in LethalConfig. Only the host's settings count.

**Coming from 0.3 or No Turrets?** Settings start fresh with the new modes.

## What it leaves alone

Traps that are part of a monster (a turret riding on an enemy), an item, a player or a vehicle, so the mods that own
them keep working. The log says each time it leaves one.

## Multiplayer and compatibility

- **Host only:** clients don't need it.
- **Not played by two people yet** (tested solo and with two game copies over LAN). This is a pre-release. If something breaks,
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

Tested in game on v81 with the Core essentials of the Modpack Builder list and Blame Finder: solo on Titan and
Artifice (with and without Company R&D, including a spike trap spawned mid-round) and with two game copies over LAN.
Not yet played by two people; this is a pre-release until then.

<details>
<summary>Every test run</summary>

| Date | What | Result |
|---|---|---|
| 2026-12-04 | No Turrets 0.1.0: Release build, patch targets checked in the decompiled v81 code | Builds, 0 warnings. No game run. |
| 2026-12-04 | No Turrets 0.2.0: hooks checked against Brutal Company Minus 0.13.22 and Emergency Dice Updated 1.14.2 | Builds, 0 warnings. No game run. |
| 2026-12-04 | 0.3.0: hooks checked against the game, LethalLevelLoader, DawnLib, PSCP106 and the trap mods in a 222-mod pack | Builds, 0 warnings. No game run. |
| 2026-12-05 | 0.3.1: solo, Experimentation, with DawnLib and Bozoros | 0 errors; DawnLib's traps follow the switches. |
| 2026-12-08 | 0.4.0: four solo runs on Titan and Artifice | Spawned-off turrets and spike traps, hidden landmines, E and terminal codes switch them on: all checks pass. |
| 2026-12-09 | 0.4.1: three solo runs on Titan without Company R&D, default modes | Turrets and spike traps off, landmines as in the game, one log warning, E and terminal codes work. The first run rolled no turrets (a test fault, fixed); the other two pass. |
| 2026-12-09 | 0.4.2: two game copies (host + client) on Titan | Every check passes on both: traps off, prompts, E and terminal codes; 0 host/client differences. |
| 2026-12-09 | 0.4.1: two game copies over LAN, Titan | 0 differences. |
| 2026-12-08 | 0.4.0: solo with Company R&D, Titan | Research projects added, traps as in the game until researched. All pass. |
| 2026-12-08 | 0.4.0: two game copies over LAN, Titan | Every check passes on host and client; 0 differences. |

</details>
