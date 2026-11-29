# Collider Fix

A small Lethal Company mod that **tries to fix** the cause of some of this Unity warning. **It never hides a warning:**

> BoxCollider does not support negative scale or size.

## Don't use this yet

**The fix changes some collisions, so it's turned off by default.** We found this on 2026-11-29, after first saying here that the boxes stay the same. **That was wrong.** Unity reports the same position and size for each box, and our first comparison only checked those numbers. But on Assurance, two pieces of scrap landed on catwalk colliders the fix had changed. With the fix, they came to rest **1.2 cm and 2.6 cm higher**. Without it, they landed in the same places in both runs.

We're now measuring the boxes' actual physics shapes to find out why. The mod isn't on Thunderstore.

## What's wrong

Some of the game's objects are mirrored by giving them a negative size. A box collider's real size is its own size times its object's scale. When that comes out negative, Unity logs a warning and uses the positive size instead.

## What it changes (when it's turned on)

On prefabs (the originals that objects are copied from), if a box's real size is negative in some direction, the mod also flips the sign of the box's own size in that direction. The two negatives cancel out, so Unity has nothing to warn about. **Unity reports the same box, but its actual physics shape seems to change.**

It does this as the ship loads, and again just before each building is made, for anything loaded since then.

## What it doesn't fix

- **Objects that are part of a scene,** like parts of the ship and the moons' maps. Their warnings seem to appear while the scene loads, before a mod can change them. **They stay visible.**
- **Things you can move in the ship's build mode,** because build mode reads their boxes' sizes.
- **Objects that are mirrored after they're made.** In some cases, the fix could even cause a new warning. Our comparison tool checks for that.

**For other modders:** on the boxes it fixes, `BoxCollider.size` is now negative in some directions. If your mod reads it, use `Mathf.Abs`, or use `bounds`.

## What's been tested

Each test runs the game twice, with and without the fix, using the same moon and seed. `tools/compare.py` then compares the building's pieces, every box collider (including its actual physics shape, measured with rays), where monsters can walk, and every warning.

**Six moons, covering all four kinds of building they use (game v81, one player, with only LethalLib, what it needs and, in one run, a private helper that only reads).** We ran it twice without the fix, and once with it:

| Moon | Warnings without the fix | With it |
|---|---|---|
| Experimentation | 162 | 48 |
| Rend | 93 | 2 |
| March | 171 | 23 |
| Offense | 5 | 5 |
| Assurance | 92 | 3 |
| Vow | 110 | 1 |
| **Total** | **633** | **82** |

- **Where scrap lands changed on Assurance** (see above). That's why it's off by default.
- The buildings and the areas where monsters can walk were the same in every run.
- Some turrets, bees, locusts and a Giant Kiwi were in different positions, but they also differ between the two runs without the fix.
- The comparison didn't measure the boxes' actual physics shapes. It does now, but these results are from before that.

**Not tested:** multiplayer, or anything that happens after landing. No test can cover every moon, building and mod.

## Setting

`[General] Enabled` (**off by default**, see above). Restart the game after changing it.

## Building and testing

- `dotnet build -c Release src/ColliderFix`. The paths in the project file may need changing for your computer.
- `sh tools/run.sh control`, then `sh tools/run.sh fixed`. Each one starts the game in a test profile called `ColliderFix-Test`, visits up to six moons, and quits. It uses its own save file, which it deletes.
- `python -I tools/compare.py <folder>` compares the two. It tests itself first.

## Licence

GPL-3.0, see [LICENSE](LICENSE). It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer. Most of it was made with Claude, an AI.
