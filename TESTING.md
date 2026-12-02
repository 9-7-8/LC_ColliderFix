# Collider Fix: every test run

These are our own automated checks: a test mode in the mod (only in Debug builds) drove the game by itself. None of them was hand play, and all of them had one player. Multiplayer hasn't been tested. What the runs check, and what they don't, is in the README's [Testing](README.md#testing) section.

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
