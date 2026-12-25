# Changelog

## 0.4.9
- Code clean-up; no change in behaviour.

## 0.4.8
- Starts about 2 seconds faster in big packs when Emergency Dice is installed: finding its six trap effects no longer searches every type of every loaded mod (0.4.5 missed these six).
- A little less work on each landing: each moon's trap prefabs are looked at once per game session, not again on every landing.

## 0.4.7
- Game test only (Debug builds; nothing changes in play): with Company R&D, the research check now expects a project only for traps whose Mode is `CompanyRnD`. Since 0.4.3 turrets default to `SpawnOff`, so they are rightly not a project, and the test reported "3 of 4". The not-researched check also follows each trap's Mode, and the log lists the modes and any trap that isn't a project.

## 0.4.6
- At the Company, trap mobs are left alone, whatever their Mode. The only one there is the Vile Vending Machine that the new add-on Vile Vending At The Company places on purpose (it never spawns on moons with that add-on); with its Shut-Off researched, it used to be removed again. Moons are unchanged.

## 0.4.5
- Loads faster in big packs. Looking up other mods' types no longer searches every type of every loaded mod each time.

## 0.4.4
- New: mobs that can't move at all are traps here too. With Extermination Crew 0.4.20 or later installed, every mob it counts as a trap (the Vile Vending Machine, Lethal Anomalies' Spark Tower and Tour Bus, Cadaver Growths, and any you list in its Counting/Traps setting) gets its own `[Trap: <name>]` Mode like any other trap, defaulting to `CompanyRnD`: with Company R&D, research "Vile Vending Machine Shut-Off" (and so on) and it stops spawning; without Company R&D it stays as in the game until you set its Mode. They have no off state, so `SpawnOff` and `Hide` both mean it's removed right after it spawns. The landing log lists each moon's trap mobs. Without Extermination Crew nothing changes.

## 0.4.3
- Changed: turrets now spawn switched off by default (`Trap: Turrets/Mode` = `SpawnOff`), so they are no longer a Company R&D project unless you set them back to `CompanyRnD`. Hold E at one, or type its terminal code, to switch it on. A settings file that already has a turret Mode keeps it.

## 0.4.2
- Smaller: the switch-on prompt is added from the same three trap patches that check each trap, instead of three more of its own (10 game patches instead of 13). No change in what you see.

## 0.4.1

- Changed: without Company R&D, the default `CompanyRnD` mode now works like 0.3 did: turrets and spike roof traps spawn switched off (hold E or type their terminal code to switch one on), every other trap works as in the game. The log says so once. In 0.4.0 it did nothing without Company R&D. Set a trap's Mode to choose yourself.
- The start-up line now says what `CompanyRnD` means for each trap when Company R&D isn't installed.

## 0.4.0

- New: four choices per trap instead of on/off, each trap in its own settings section: `Hide` (never spawns, the old "off"), `SpawnOff` (spawns switched off), `CompanyRnD` (switched off once Company R&D has researched it; as in the game until then, and without Company R&D) or `Vanilla`.
- New: a switched-off turret, landmine or spike trap can be switched back on: hold E at it, or type its code at the terminal.
- New: with Company R&D, every trap is a research project ("Turret Shut-Off" and so on).
- Changed: the default for every known trap is now `CompanyRnD`; traps found only in a moon's trap list start as `Vanilla`. Settings start fresh (the old `[Traps]` switches are dropped).

## 0.3.1

- Fixed: with DawnLib installed, the log said "Couldn't hook DawnLib's trap events, so they can still happen: IL Compile Error", and DawnLib's traps were only removed after they had spawned. No Unfair Traps now hooks DawnLib's own spawn hooks instead of the methods they call (those can't be patched on the game's Mono), so switched-off DawnLib traps aren't placed at all again. Inside and outside are hooked separately, and the log says which one, if either, couldn't be.

## 0.3.0

**Renamed from No Turrets to No Unfair Traps** (new plugin GUID `nine78.nounfairtraps`, so your settings start fresh; remove No Turrets when you install this). Still a pre-release: not run in the game or played in multiplayer yet.

- **New: one on/off switch per trap.** Turrets and spike roof traps are off by default; landmines, steam valves and every modded trap stay on until you switch them off. Modded traps get their switch automatically (Surfaced's Big Bertha and Old Seamine, Bozoros's banana peels and gullible writing, SCP-106's corrosion traps, Rats' nests, and anything in a moon's trap list).
- `ReplaceTurretsWith` is now `ReplaceRemovedWith`, for every switched-off trap.
- `RemoveTurretEvents` is now `RemoveTrapEvents`: Brutal Company Minus and Emergency Dice events follow their trap's switch, landmine and spike trap events included.
- Works with LethalLevelLoader interiors' own traps and DawnLib traps (inside, and networked ones outside).

## 0.2.0

Still a pre-release: not run in the game or played in multiplayer yet.

- **New: `RemoveTurretEvents`** (on by default). Brutal Company Minus never picks its Turrets, OutsideTurrets, GrabbableTurrets, MobileTurrets or Warzone events, and Emergency Dice never rolls Ship Turret or Turret hell. Other events come up instead. Nothing changes when those mods aren't installed.

## 0.1.0

First release, made for Lethal Company v81. A pre-release: not run in the game or played in multiplayer yet.

- Stops the game's turrets from spawning, and removes turrets other mods spawn (not ones that are part of a monster).
- `ReplaceTurretsWith`: None (just remove), Random, or the name of any other trap, modded ones included.
- Host only. LethalConfig support.
