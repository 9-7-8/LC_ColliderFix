# Collider Fix

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: experimental](https://img.shields.io/badge/status-experimental-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_ColliderFix/blob/HEAD/LICENSE)

**Tired of your Lethal Company log filling up with yellow "BoxCollider does not support negative scale or size" warnings every time you land?** Collider Fix goes after the cause of that warning on Lethal Company v81, so your console and `LogOutput.log` stay readable and the errors that actually matter are easier to spot. In our tests on six moons it cut these warnings from **633 to 82**, and it does it by **fixing** the mirrored boxes, never by hiding warnings.

## Why install it

- **A cleaner log.** Most of the BoxCollider warnings that show up as each building is made are gone, so you scroll past far less noise.
- **Easier modpack troubleshooting.** When a mod breaks, the real error isn't buried under hundreds of identical warnings.
- **Nothing is hidden.** It doesn't filter the log or switch warnings off. Any warning it can't fix still shows, so you always see the truth.
- **Works on its own.** Install it and it's on: no setup, no other mods needed besides BepInEx.

## Problems this fixes

If you've searched for any of these, this mod is for you:

- `BoxCollider does not support negative scale or size. The effective box size has been forced positive and is likely to give unexpected collision geometry.`
- Lethal Company log spam on v81: the same warning hundreds of times after landing
- The BepInEx console or `LogOutput.log` full of yellow warnings
- "Negative scale" warnings on the interior (facility, mansion, mineshaft) as the level is generated

Warnings per moon in our tests, without the fix and with it:

| Moon | Without the fix | With it |
|---|---|---|
| Experimentation | 162 | 48 |
| Rend | 93 | 2 |
| March | 171 | 23 |
| Offense | 5 | 5 |
| Assurance | 92 | 3 |
| Vow | 110 | 1 |
| **Total** | **633** | **82** |

## How it works (the short version)

Some of the game's objects are mirrored by giving them a negative size. Unity warns about that and quietly uses the positive size instead. Collider Fix makes the same correction on the originals the game copies objects from, before they're copied, so Unity has nothing left to warn about. **In our measurements, every box kept exactly the same physical shape**, and items came to rest in the same places.

## What it leaves alone

- **Parts of the ship and the moons' maps** that are built into the scene. Their warnings seem to appear before any mod can reach them, so they stay visible (that's most of the 82 that are left).
- **Furniture you can move in the ship's build mode,** because build mode reads those sizes.
- **Objects that get mirrored after they're made.**

## Before you install: one unexplained result

This mod is **experimental**, and we want you to know exactly where it stands. In our very first six-moon test with the fix, two pieces of scrap on Assurance came to rest 1.2 cm and 2.6 cm higher than usual. That run also had a private read-only helper mod that the comparison runs didn't. We then ran the test twice more with the fix and without the helper: both pieces were back in their usual spots, and no box we measured changed shape. We still don't know what caused the first difference, and a few clean runs can't rule out something that only happens sometimes.

## Settings

Two settings. `Enabled`, on by default: turn it off in `BepInEx/config/nine78.colliderfix.cfg` (or in LethalConfig, if you have it), then restart the game. `CheckEverythingEachLanding`, off by default: before each building the mod checks what that landing is made from; turn this on to check everything loaded in the game again each time (slower in big packs), if a mod's late-loaded object keeps its warning.

## Multiplayer and compatibility

- **Nobody has played it by hand with other people yet.** With friends, it's safest if everyone has it on, or everyone has it off (or doesn't have it).
- Modded moons and interiors haven't been tested. Pieces they load later still get fixed just before each building is made.
- **For other modders:** on the boxes it fixes, `BoxCollider.size` is negative in some directions. If your mod reads it, use `Mathf.Abs` or `bounds`.

**If something breaks,** turn it off, then please [report it on GitHub](https://github.com/9-7-8/LC_ColliderFix/issues) with your `LogOutput.log` (check it for anything private first).

## Links

- Source code and full test notes: [LC_ColliderFix on GitHub](https://github.com/9-7-8/LC_ColliderFix)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_ColliderFix/issues)

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_ColliderFix/issues/new) and leave us a comment with the link, so we can watch it.

## Licence

GPL-3.0. It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer.

## Testing

**Nobody has played it by hand yet, and multiplayer hasn't been tested.** All runs below are our own automated checks on Lethal Company v81 with one player, on a throwaway save, with only LethalLib (and what it needs) installed except where a row says otherwise: the game landed on six moons (Experimentation, Rend, March, Offense, Assurance, Vow) with and without the fix, and recorded the buildings, box colliders, walkable areas, items and warnings. They used the test build that became 0.1.0 (the same fix). 0.1.1 only added LethalConfig support and 0.1.2 only removed the test code; neither was run in these checks.

On 2026-12-02 there were also two automated two-client LAN checks (two copies of the game on one PC, driven by a test plugin; not human play): 0.1.1 alone passed (the client joined, died, and was back in orbit, with only the errors every session that day showed); in the combined pack of all our mods the client couldn't join because of another mod (the Diversity v81 Patch), not this one. Their logs are in [test-logs on GitHub](https://github.com/9-7-8/LC_ColliderFix/tree/main/test-logs).

<details><summary>Every test run (9)</summary>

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
