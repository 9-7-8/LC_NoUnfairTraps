# Changelog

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
