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

## Testing

All tests were on Lethal Company **v81**, on one Windows PC, with **one player**. **Multiplayer hasn't been tested.** They used the test build that became 0.1.0 (the same fix; 0.1.0 only turned it on by default). **0.1.1** only adds LethalConfig support and wasn't part of these runs. The only other mods installed were **LethalLib and what it needs**, in a test profile called `ColliderFix-Test`, except where the table says otherwise.

### How a test run works
1. `sh tools/run.sh control` (fix off) or `sh tools/run.sh fixed` (fix on) copies the build into the `ColliderFix-Test` profile and starts the game through Steam. It refuses to start if the game is already open, and only uses profiles called `ColliderFix-something`.
2. A test mode in the mod takes over: it hosts a LAN game on a throwaway save (deleted afterwards) and lands on each moon in turn with a fixed seed (7245 for the first). It waits until the level is built.
3. Just after landing, it writes down every building piece, every box collider (position, turn, size, Unity's bounds), the triangles where monsters can walk, where each item came to rest, and every BoxCollider warning in the log. Later runs also measured each negative box's real physics shape with 30 rays (five on each side, including near the corners), flipped its sign the way the fix does, and measured again.
4. The game quits by itself. The results and `LogOutput.log` are saved to a folder, with a one-line status (for example `OK: 6 places, 148 fixed`).
5. `python -I tools/compare.py <folder>` compares a run without the fix with a run with it. It first passes its own 12 tests. It fails if anything it checks changed, or if the fix didn't lower the warnings.

### Runs
| Date | Runs | Mods installed | What was checked | Result |
|---|---|---|---|---|
| 2026-11-29 | 1 without, 1 with | LethalLib (and what it needs) | Experimentation, seed 7245: building, boxes (Unity's numbers only), walkable area, warnings | Warnings 194 → 60. Same 79 pieces and 9,024 walkable triangles; 2,502 of 2,547 boxes matched, including all 118 fixed (45 on moving things couldn't be compared). No errors |
| 2026-11-29 | 1 without, 1 with | Same, **plus a private read-only helper in the run with the fix** | Six moons: Experimentation, Rend, March, Offense, Assurance, Vow (all four kinds of building) | Two pieces of scrap on Assurance came to rest 1.2 cm and 2.6 cm higher with the fix. **Still unexplained** (see "Read this first") |
| 2026-11-29 | 1 more without | LethalLib | Same six moons | Scrap in its usual spots, as in all four runs without the fix |
| 2026-11-29 | 1 without (rays) | LethalLib | 595 negative boxes measured with rays, flipped, measured again | None changed shape |
| 2026-11-29 | 1 without, 2 with | LethalLib (no helper) | Same six moons, corner rays | Warnings 633 → 82 in both runs with the fix. 145 items in the same places (one 0.1 mm off in both runs with the fix). Same building and walkable area. Both Assurance pieces back in their usual spots |

Warnings per moon, without the fix and with it (the same in both clean runs with it):

| Moon | Without the fix | With it |
|---|---|---|
| Experimentation | 162 | 48 |
| Rend | 93 | 2 |
| March | 171 | 23 |
| Offense | 5 | 5 |
| Assurance | 92 | 3 |
| Vow | 110 | 1 |
| **Total** | **633** | **82** |

- **The comparison tool doesn't pass on March, Offense, Assurance or Vow.** Apart from things that move by themselves, it reports turrets, bees, locusts and a Giant Kiwi, which also differed between runs without the fix. Offense also fails because it has no warnings this can fix. We haven't loosened the tool to make it pass.
- **The rays measured boxes already in the level**, while the fix changes the prefabs they're copied from. The full comparison covers boxes made from fixed prefabs.

### Not tested
- Other players (multiplayer).
- Anything that happens after landing: the test only looks just after the level is built.
- Other moons, buildings and seeds, including modded ones, and big modpacks. No test can cover every moon, building and mod.
- A repeat of the run with both the fix and the read-only helper, so the cause of the first difference is still unknown.
- The on-by-default setting of 0.1.0 and the LethalConfig menu of 0.1.1, in a game run.
- Other mods that read `BoxCollider.size`.

## Setting

`[General] Enabled` (on by default). If something seems wrong, turn it off. Restart the game after changing it.

## Building

`dotnet build -c Release src/ColliderFix`. The paths in the project file may need changing for your computer. To run the tests, see [Testing](#testing).

## Licence

GPL-3.0, see [LICENSE](LICENSE). It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer. Most of it was made with Claude, an AI.

<details>
<summary>Every test run (9)</summary>

All runs used test builds made before the 0.1.0 release (the last three used the same build), one player, and a throwaway save. Times are when each run started. "Six moons" means Experimentation, Rend, March, Offense, Assurance and Vow, with seeds 7245, 7346, 7447 and so on.

| Date | Mod version | Game | Players | Other mods installed | What was done | Result |
|---|---|---|---|---|---|---|
| 2026-11-29 14:16 | Test build, fix off | v81 | 1 | LethalLib (and what it needs) | Experimentation, seed 7245: recorded building, boxes, walkable area, warnings | OK: 194 warnings, 2,547 boxes, 79 pieces, 9,024 walkable triangles |
| 2026-11-29 14:17 | Test build, fix on | v81 | 1 | LethalLib (and what it needs) | The same, with the fix | OK: 60 warnings, 148 boxes fixed. Same pieces and walkable area; 2,502 boxes matched (45 on moving things couldn't be compared) |
| 2026-11-29 14:26 | Test build, fix off | v81 | 1 | LethalLib (and what it needs) | Six moons | OK, 6 of 6 places |
| 2026-11-29 14:35 | Test build, fix on | v81 | 1 | LethalLib, **plus a private read-only helper** | Six moons | OK, 6 of 6 places, 148 fixed. Two Assurance items 1.2 and 2.6 cm higher: still unexplained |
| 2026-11-29 14:44 | Test build, fix off | v81 | 1 | LethalLib (and what it needs) | Six moons again | OK, 6 of 6 places. Items in their usual spots |
| 2026-11-29 14:55 | Test build, fix off | v81 | 1 | LethalLib (and what it needs) | Six moons: 595 negative boxes measured with rays, flipped as the fix does, measured again | OK, 6 of 6 places. No box changed shape (rays only through the middle) |
| 2026-11-29 15:04 | Test build, fix on | v81 | 1 | LethalLib (and what it needs) | Six moons, with corner rays | OK, 6 of 6 places, 148 fixed. 633 warnings down to 82 |
| 2026-11-29 15:13 | Test build, fix off | v81 | 1 | LethalLib (and what it needs) | Six moons, with corner rays (matching control) | OK, 6 of 6 places. 0 of 595 boxes changed when flipped |
| 2026-11-29 (finished 15:30) | Test build, fix on | v81 | 1 | LethalLib (and what it needs) | Six moons, with corner rays, repeated | OK, 6 of 6 places, 148 fixed. Matched the control: 145 items in place (one 0.1 mm off), same building and walkable area |

</details>
