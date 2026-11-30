# Collider Fix

A small Lethal Company mod that **tries to fix** the cause of some of this Unity warning. **It never hides a warning:**

> BoxCollider does not support negative scale or size.

## Read this first

**This is experimental.** It's also [on Thunderstore](https://thunderstore.io/c/lethal-company/p/9_7_8/ColliderFix/). We haven't found any collision it changes, but **one early result is still unexplained**:

- **What happened:** in our first six-moon test with the fix, two pieces of scrap on Assurance came to rest 1.2 cm and 2.6 cm higher. For a while, this page said the fix changes collisions. **That wasn't proven:** that run also had a private helper mod, and the runs we compared it with didn't. The helper only reads data, but it could affect timing.
- **Since then:** we ran the test twice with the fix and without the helper, and compared both with a matching run without either. In all three, both pieces were back in their usual spots. Nothing else we measured points to the fix (see below).
- **What we don't know:** what caused the difference. We haven't repeated the run with both mods. Two clean runs can't rule out something that only happens sometimes.

## What's wrong

Some of the game's objects are mirrored by giving them a negative size. A box collider's real size is its own size times its object's scale. When that comes out negative, Unity logs a warning and uses the positive size instead.

## What it changes

On prefabs (the originals that objects are copied from), if a box's real size is negative in some direction, the mod also flips the sign of the box's own size in that direction. The two negatives cancel out, so Unity has nothing to warn about. **The boxes we measured kept the same physics shapes** (see below).

It does this as the ship loads, and again just before each building is made, for anything loaded since then.

## What it doesn't fix

- **Objects that are part of a scene,** like parts of the ship and the moons' maps. Their warnings seem to appear while the scene loads, before a mod can change them. **They stay visible.**
- **Things you can move in the ship's build mode,** because build mode reads their boxes' sizes.
- **Objects that are mirrored after they're made.** In some cases, the fix could even cause a new warning. Our comparison tool checks for that.

**For other modders:** on the boxes it fixes, `BoxCollider.size` is now negative in some directions. If your mod reads it, use `Mathf.Abs`, or use `bounds`.

## What's been tested

Each test runs the game twice, with and without the fix, using the same moon and seed. `tools/compare.py` then compares the building's pieces, every box collider (including its actual physics shape, measured with rays), where monsters can walk, and every warning.

**Six moons, covering all four kinds of building they use (game v81, one player, with only LethalLib and what it needs).** These are from one run without the fix and two with it. All three used the same test build:

| Moon | Warnings without the fix | With it (both runs) |
|---|---|---|
| Experimentation | 162 | 48 |
| Rend | 93 | 2 |
| March | 171 | 23 |
| Offense | 5 | 5 |
| Assurance | 92 | 3 |
| Vow | 110 | 1 |
| **Total** | **633** | **82** |

- **Actual physics shapes:** in the run without the fix, we measured 595 negative boxes with 30 rays each (five on each side, including near the corners). Then we flipped each size's sign, as the fix does, and measured again. **None of them changed.** This was on boxes already in the level, while the fix changes the prefabs they're copied from. The full comparison below covers boxes made from fixed prefabs.
- **Where items rest:** 145 items on the six moons were in the same places in all three runs, apart from one that was 0.1 mm off in both runs with the fix. Each item was on the same surface every time.
- **Every box, with the fix and without it** (both runs with the fix): apart from things that move by themselves, the only differences were turrets, bees, locusts and a Giant Kiwi. Earlier runs without the fix also differed in those ways. **Our comparison tool still reports them, so it doesn't pass on March, Offense, Assurance or Vow.** Offense also fails because it has no warnings this can fix. We haven't loosened the tool to make it pass.
- **The building and the areas where monsters can walk** were the same in all three runs.

**Not tested:** multiplayer, or anything that happens after landing. No test can cover every moon, building and mod.

## Setting

`[General] Enabled` (on by default). If something seems wrong, turn it off. Restart the game after changing it.

## Building and testing

- `dotnet build -c Release src/ColliderFix`. The paths in the project file may need changing for your computer.
- `sh tools/run.sh control`, then `sh tools/run.sh fixed`. Each one starts the game in a test profile called `ColliderFix-Test`, visits up to six moons, and quits. It uses its own save file, which it deletes.
- `python -I tools/compare.py <folder>` compares the two. It tests itself first.

## Licence

GPL-3.0, see [LICENSE](LICENSE). It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer. Most of it was made with Claude, an AI.
