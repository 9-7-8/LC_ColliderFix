# Collider Fix

A small Lethal Company mod that **fixes** the cause of some of this Unity warning. **It never hides a warning:**

> BoxCollider does not support negative scale or size.

**This is an early version, and it isn't on Thunderstore yet.** See [what's been tested](#whats-been-tested).

## What's wrong

Some of the game's objects are mirrored by giving them a negative size. A box collider's real size is its own size times its object's scale. When that comes out negative, Unity logs a warning and uses the positive size instead.

## How it's fixed

On prefabs (the originals that objects are copied from), if a box's real size is negative in some direction, the mod also flips the sign of the box's own size in that direction. The two negatives cancel out, so **the box stays the same size, in the same place, and there's nothing to warn about.**

It does this as the ship loads, and again just before each building is made, for anything loaded since then.

## What it doesn't fix

- **Objects that are part of a scene,** like parts of the ship and the moons' maps. Their warnings seem to appear while the scene loads, before a mod can change them. **They stay visible.**
- **Things you can move in the ship's build mode,** because build mode reads their boxes' sizes.
- **Objects that are mirrored after they're made.** In some cases, the fix could even cause a new warning. Our comparison tool checks for that.

**For other modders:** on the boxes it fixes, `BoxCollider.size` is now negative in some directions. If your mod reads it, use `Mathf.Abs`, or use `bounds`.

## What's been tested

Each test runs the game twice, with and without the fix, using the same moon and seed. `tools/compare.py` then compares the building's pieces, every box collider, where monsters can walk, and every warning.

<!-- results -->
**Experimentation, seed 7245 (game v81, one player, with only LethalLib and what it needs):**

| | Without the fix | With it |
|---|---|---|
| Warnings | 194 | **60** |
| ...from copied objects | 134 | **0** |
| ...from the ship and the moon's map | 60 | 60 |

- Both buildings had the same 79 pieces.
- 2,502 of 2,547 boxes matched, including all 118 the fix changed. The other 45 are on things that move by themselves and weren't in the same place. None of them had a negative size.
- Where monsters can walk was exactly the same (9,024 triangles).
<!-- /results -->

**Not tested:** multiplayer, or anything that happens after landing. No test can cover every moon, building and mod.

## Setting

`[General] Enabled` (on by default). Restart the game after changing it.

## Building and testing

- `dotnet build -c Release src/ColliderFix`. The paths in the project file may need changing for your computer.
- `sh tools/run.sh control`, then `sh tools/run.sh fixed`. Each one starts the game in a test profile called `ColliderFix-Test`, visits up to six moons, and quits. It uses its own save file, which it deletes.
- `python -I tools/compare.py <folder>` compares the two. It tests itself first.

## Licence

GPL-3.0, see [LICENSE](LICENSE). It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer. Most of it was made with Claude, an AI.
