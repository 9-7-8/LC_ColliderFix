# Collider Fix

![Lethal Company: tested on v81](https://img.shields.io/badge/Lethal%20Company-tested%20on%20v81-3f9b57?style=flat-square&labelColor=1d1f24)
[![needs: BepInEx 5](https://img.shields.io/badge/needs-BepInEx%205-3f9b57?style=flat-square&labelColor=1d1f24)](https://thunderstore.io/c/lethal-company/p/BepInEx/BepInExPack/)
![status: experimental](https://img.shields.io/badge/status-experimental-3f9b57?style=flat-square&labelColor=1d1f24)
[![licence: GPL-3.0](https://img.shields.io/badge/licence-GPL--3.0-3f9b57?style=flat-square&labelColor=1d1f24)](https://github.com/9-7-8/LC_ColliderFix/blob/HEAD/LICENSE)

A small, **experimental** mod that tries to **fix** the cause of some of these Unity warnings. **It never hides a warning:**

> BoxCollider does not support negative scale or size.

## Read this first

**One early test result is still unexplained.** We haven't found any collision it changes, but we can't promise there aren't any.

- **What happened:** in our first test on six moons with the fix on, two pieces of scrap on Assurance came to rest **1.2 cm and 2.6 cm higher** than without it. That test also had a private helper mod, and the ones we compared it with didn't. The helper only reads data, but it could affect timing.
- **Since then:** we ran the test twice with the fix and without the helper, and compared both with a matching run without either mod. Both pieces were in their usual spots in all three.
- **What we don't know:** what caused the difference. We haven't repeated the run with both mods. Two clean runs can't rule out something that only happens sometimes.

**To turn it off:** set `Enabled` to `false` in `BepInEx/config/nine78.colliderfix.cfg`, then restart the game. **With other players, it's safest if everyone has it on, or everyone has it off (or doesn't have the mod).** It hasn't been tested with other players.

## What's wrong

Some of the game's objects are mirrored by giving them a negative size. A box collider's real size is its own size times its object's scale. When that comes out negative, Unity logs a warning and uses the positive size instead.

## What it does

On prefabs (the originals that objects are copied from), if a box's real size is negative in some direction, it also flips the sign of the box's own size in that direction. The two negatives cancel out, so Unity has nothing to warn about. **The boxes we measured kept the same physics shapes.** It does this as the ship loads, and again just before each building is made.

## What it doesn't fix

- **Objects that are part of a scene,** such as parts of the ship and the moons' maps. Their warnings seem to appear before a mod can change them. **They stay visible.**
- **Things you can move in the ship's build mode,** because build mode reads their boxes' sizes.
- **Objects that are mirrored after they're made.** In some cases, the fix could even cause a new warning.

**For other modders:** on the boxes it fixes, `BoxCollider.size` is negative in some directions. If your mod reads it, use `Mathf.Abs`, or use `bounds`.

## Testing

**Nobody has played it by hand yet, and multiplayer hasn't been tested.** So far there are only our own automated checks, with one player on Lethal Company v81: the game landed on six moons (Experimentation, Rend, March, Offense, Assurance, Vow) with and without the fix, and recorded the buildings, box colliders, walkable areas, items and warnings. Warnings went from 633 to 82, and no box we measured changed shape, but one early run is still unexplained (see "Read this first"). Every run is listed in [TESTING.md on GitHub](https://github.com/9-7-8/LC_ColliderFix/blob/main/TESTING.md).

**If something breaks,** turn it off, then please [report it on GitHub](https://github.com/9-7-8/LC_ColliderFix/issues) and include your `LogOutput.log`. Check it for anything private first.

## Licence

GPL-3.0. The source code is [on GitHub](https://github.com/9-7-8/LC_ColliderFix). It contains nothing from the game or other mods. This is an unofficial fan mod, not connected to the game's developer. Most of it was made with Claude, an AI.

## Making a video?

**We'd love to see our mods in YouTube videos!** If you use one, please [open an issue on GitHub](https://github.com/9-7-8/LC_ColliderFix/issues/new) and leave us a comment with the link, so we can watch it.
