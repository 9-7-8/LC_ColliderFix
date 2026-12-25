# Collider Fix

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: experimental](https://img.shields.io/badge/status-experimental-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_ColliderFix/blob/HEAD/LICENSE)

**Tired of your Lethal Company log filling up with yellow "BoxCollider does not support negative scale or size" warnings every time you land?** Collider Fix goes after the cause of that warning on Lethal Company v81, so your console and `LogOutput.log` stay readable and the errors that matter are easier to spot. In our tests on six moons it cut these warnings from **633 to 82**, and it does it by **fixing** the mirrored boxes, never by hiding warnings.

## Problems this fixes

- `BoxCollider does not support negative scale or size. The effective box size has been forced positive and is likely to give unexpected collision geometry.`
- Lethal Company log spam on v81: the same warning hundreds of times after landing
- The BepInEx console or `LogOutput.log` full of yellow warnings
- "Negative scale" warnings on the interior (facility, mansion, mineshaft) as the level is generated

## What you get

- **A cleaner log.** Most of the BoxCollider warnings that appear as each building is made are gone.
- **Easier troubleshooting.** When a mod breaks, the real error isn't buried under hundreds of identical warnings.
- **Nothing is hidden.** It doesn't filter the log or switch warnings off. Any warning it can't fix still shows.
- **Works on its own.** Install it and it is on. It needs no other mod besides BepInEx.

Warnings per moon in our tests:

| Moon | Without the fix | With it |
|---|---|---|
| Experimentation | 162 | 48 |
| Rend | 93 | 2 |
| March | 171 | 23 |
| Offense | 5 | 5 |
| Assurance | 92 | 3 |
| Vow | 110 | 1 |
| **Total** | **633** | **82** |

## How it works, in short

Some of the game's objects are mirrored by giving them a negative size. Unity warns about that and uses the positive size anyway. Collider Fix makes the same correction on the originals the game copies objects from, before they are copied, so Unity has nothing to warn about. In our measurements every box kept the same physical shape.

It leaves alone the parts of the ship and the moons' maps that are built into the scene (most of the 82 warnings that are left), furniture you can move in the ship's build mode, and objects that are mirrored after they are made.

## What it needs

- Lethal Company v81 and BepInEx 5. LethalConfig is optional.
- Each player's game fixes its own objects, and nothing is sent between players. With friends it is safest if everyone has it on, or nobody does.
- Modded moons and interiors are not tested. Pieces they load later are still checked before each building is made.
- For other modders: on the boxes it fixes, `BoxCollider.size` is negative in some directions. If your mod reads it, use `Mathf.Abs` or `bounds`.

## Settings

In `BepInEx/config/nine78.colliderfix.cfg`, or in LethalConfig in game.

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | on | The fix. Restart the game after changing it. |
| `CheckEverythingEachLanding` | off | Off: before each building the mod checks what that landing is made from. On: it checks everything loaded in the game each time, which is slower in big packs. Turn it on if a mod's late-loaded object keeps its warning. |

## Before you install

- **It is experimental, and one early result is unexplained.** In our first six-moon test with the fix, two pieces of scrap on Assurance came to rest 1.2 cm and 2.6 cm higher than usual. That run also had a private read-only helper mod that the comparison runs didn't have. Two more runs with the fix and without the helper put both pieces back in their usual spots, and no box we measured changed shape. We don't know what caused the first difference, and a few clean runs can't rule out something that only happens sometimes.
- Warnings from the ship and the moons' maps stay: about 82 of 633 on the six moons tested.
- An object a mod loads after the ship and creates by itself is only reached with `CheckEverythingEachLanding` on, or in the next lobby.
- If something breaks, turn it off and [report it on GitHub](https://github.com/9-7-8/LC_ColliderFix/issues) with your `LogOutput.log` (check it for anything private first).

## Testing

Checked by our own automated runs on Lethal Company v81 with one player: the game landed on six moons with and without the fix and recorded the buildings, box colliders, walkable areas, items and warnings. Those runs used the build that became 0.1.0. The lighter per-landing check has not been run in the game yet. Automated two-copies-on-one-PC LAN checks have also run. It has not yet been played with a second player. Every run: [TESTING.md on GitHub](https://github.com/9-7-8/LC_ColliderFix/blob/main/TESTING.md).

## Links

- Source code and developer notes: [LC_ColliderFix on GitHub](https://github.com/9-7-8/LC_ColliderFix)
- Bugs and ideas: [GitHub issues](https://github.com/9-7-8/LC_ColliderFix/issues)

## Making a video?

We'd love to see our mods in YouTube videos. If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_ColliderFix/issues/new) and leave us a comment with the link, so we can watch it.

## Licence and credits

GPL-3.0. It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer. Uses [BepInEx](https://github.com/BepInEx/BepInEx) and [Harmony](https://github.com/pardeike/Harmony); optional [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/).
