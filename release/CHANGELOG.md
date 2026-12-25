# Changelog

## 0.1.4

- Code clean-up; no change in behaviour.

## 0.1.3

- Lighter on every landing in big packs. The check before each building used to list every box collider loaded in the game (a few hundred thousand in a large pack: a short pause and several MB of memory to clean up each time). It now looks only at what that landing is made from (the building's pieces with their doors and props, the moon's traps, scrap, monsters and outside objects), each once. The full check still runs once as the ship loads.
- New setting `CheckEverythingEachLanding` (off): turn it on to get the full check before every building back, if a mod loads something late that keeps its warning.

## 0.1.2

- Test code is no longer included in the release build. No changes to how the mod plays.

## 0.1.1

- **New: LethalConfig support.** With LethalConfig installed, every setting shows in its in-game menu with the right control (sliders, dropdowns, checkboxes) and its description. Nothing changes without it, and no setting was renamed, so your settings file keeps working.

## 0.1.0

First release, made for Lethal Company v81. **It's experimental.** Please read the store page first: one early test result is still unexplained.

- Tries to fix the cause of some "BoxCollider does not support negative scale or size" warnings, and never hides them
