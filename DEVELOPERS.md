# Collider Fix: developer notes

How the mod works, the game methods it patches, how to build it and how it is tested. The player page is [README.md](README.md); the store page is [release/README.md](release/README.md); every test run is in [TESTING.md](TESTING.md).

Plugin GUID `nine78.colliderfix`. Hard dependency: BepInEx 5. Soft dependency: LethalConfig.

## One unexplained result

**This is experimental.** We haven't found any collision it changes, but **one early result is still unexplained**:

- **What happened:** in our first six-moon test with the fix, two pieces of scrap on Assurance came to rest 1.2 cm and 2.6 cm higher. **It isn't proven that the fix caused it:** that run also had a private helper mod, and the runs we compared it with didn't. The helper only reads data, but it could affect timing.
- **The repeat runs:** we ran the test twice with the fix and without the helper, and compared both with a matching run without either. In all three, both pieces were back in their usual spots. Nothing else we measured points to the fix (see [Testing](#testing)).
- **What we don't know:** what caused the difference. We haven't repeated the run with both mods. Two clean runs can't rule out something that only happens sometimes.

## What it does

### The problem
Some of the game's objects are mirrored by giving them a negative size. A box collider's real size is its own
`size` times its transform's `lossyScale`. When that comes out negative on some axis, Unity logs the warning and uses
the positive size instead.

### The fix
On **prefabs** (the originals that objects are instantiated from), if a box's real size is negative on some axis, the
mod also flips the sign of the box's own `size` on that axis. The two negatives cancel out, so the product is already
positive and Unity has nothing to warn about. Unity was already using the positive size, so **the boxes we measured kept
the same physics shapes** (see [Testing](#testing)). It does this for every loaded prefab as the ship loads, and again just
before each building (dungeon) is generated, for the prefabs that landing is made from (with
`CheckEverythingEachLanding` on, for every loaded prefab again).

### What it leaves alone
- **Objects that are part of a scene,** like parts of the ship and the moons' maps. Their warnings seem to appear while the scene loads, before a mod can change them (not proven). **They stay visible.**
- **Anything with the ship's build mode on it** (`PlaceableShipObject` on the box, a parent, or anywhere under the same root), because build mode reads their boxes' sizes.
- **Objects that are mirrored after they're made.** Changing the prefab can't help those. If one's parent is mirrored, the fix could even cause a new warning. Our comparison tool checks for that; none did in our runs.

**For other modders:** on the boxes it fixes, `BoxCollider.size` is negative on some axes. If your mod reads it,
use `Mathf.Abs`, or use `bounds`. In the game's own code, only build mode reads it directly, and those boxes are skipped.

### Settings
Two settings, bound in `Plugin.Awake`:

| Section | Key | Default | What it does |
|---|---|---|---|
| `General` | `Enabled` | `true` | Fix box colliders with negative sizes. When off, the Harmony patches are never applied, so the mod does nothing. Restart the game after changing it. |
| `General` | `CheckEverythingEachLanding` | `false` | Off: before each building only that landing's prefabs are checked, each once per lobby (see [Flow](#flow)). On: every loaded prefab is checked again before each building; it also reaches a prefab another mod loads after the ship and instantiates outside the lists below, at the cost of listing every box collider in the game on each landing (a few hundred thousand in a big pack). Takes effect at the next landing. |

## How it works

### Files and classes
| File | Class | Job |
|---|---|---|
| `src/ColliderFix/Plugin.cs` | `Plugin` (`BaseUnityPlugin`) | Binds the settings, registers them with LethalConfig, and calls `Harmony.PatchAll` only if `Enabled` is on. |
| `src/ColliderFix/Fixer.cs` | `Fixer` | `Prefabs(when)`: walks `Resources.FindObjectsOfTypeAll<BoxCollider>()`, skips anything in a valid scene and anything under build mode, and flips the sign of `size` on each axis where `size × lossyScale` is below 0 (`Fix(box)`). Logs how many it fixed each time. `Landing(round)`: the same `Fix` on the boxes of the landing's prefabs only, each prefab once per lobby (`looked`, cleared as the ship loads). |
| `src/ColliderFix/Fixer.cs` | `Fixer.When` | The two Harmony prefixes that call `Fixer.Prefabs` and `Fixer.Landing` (see [Patched game methods](#patched-game-methods)). |
| `src/ColliderFix/LethalConfigSupport.cs` | `LethalConfigSupport` | Soft LethalConfig support: shows every setting in LethalConfig's menu with a matching control. Only touches LethalConfig's types when it's installed, so the mod works the same without it. |
| `src/ColliderFix/Compare.cs` | `Compare`, `Runner` | **Debug builds only.** The measuring test mode (see [Testing](#testing)). Not compiled into Release. |

### Flow
1. `Plugin.Awake` binds the two settings. If `General/Enabled` is on, `new Harmony("nine78.colliderfix").PatchAll()` applies the two prefixes.
2. **`StartOfRound.Awake` (prefix):** the ship scene is loading; items and furniture prefabs are loaded, but none have been made yet. `Fixer.Prefabs("as the ship loads")` runs.
3. **`RoundManager.GenerateNewFloor` (prefix):** just before each building is generated, its pieces' prefabs (including modded ones loaded later) are loaded. `Fixer.Landing` walks the prefabs this landing is made from and fixes their boxes with the same `Fix`; boxes already fixed are positive, so they're skipped, and a prefab already walked since the ship loaded isn't walked again. The prefabs:
   - the building: `RuntimeDungeon.Generator.DungeonFlow` as it is set now, and every flow in the moon's `SelectableLevel.dungeonFlowTypes` (through `RoundManager.dungeonFlowTypes`; the game picks one of them inside this method). For each flow: the tile sets of its nodes, of its lines' archetypes (`TileSets`, `BranchStartTileSets`, `BranchCapTileSets`) and of its tile injection rules; each tile set's tiles and lock prefabs;
   - from each of those prefabs, the prefabs it makes itself, followed the same way: its `Doorway`s' connector and blocker prefabs, its `RandomPrefab` props, and its `SpawnSyncedObject.spawnPrefab`;
   - the moon: `spawnableMapObjects`, `indoorMapHazards`, `spawnableOutsideObjects`, `spawnableScrap` and the three monster lists (`Enemies`, `OutsideEnemies`, `DaytimeEnemies`).

   Why only the landing's prefabs: `Fixer.Prefabs` lists every box collider loaded in the game (`Resources.FindObjectsOfTypeAll`), and Unity makes a managed object for each one, a few hundred thousand in a pack of 380 mods. In the 305 ship loads in our own logs (45 of them in a pack where 1,419 boxes were fixed as the ship loaded), a full check before the building never found a box left to fix. With `CheckEverythingEachLanding` on, or if the walk throws (a building described in a way it doesn't expect; a warning is logged), `Fixer.Prefabs("before the building")` runs in its place.
4. Every box changed is changed once, in memory, for the rest of the session. Nothing is saved to disk.

### Networking
None. The mod has no network messages and no host-only logic. Each player's game fixes its own prefabs locally; what
it changes is a local Unity component value, not synced state. It doesn't need to be on every player's game, though it
should be for everyone to get the same fix.

### Integrations
- **LethalConfig** (soft dependency, `ainavt.lc.lethalconfig`): if installed, the settings show in its menu. Not shipped; the build references it but doesn't copy it.
- No other mod is referenced (`DunGen.dll`, referenced by the build for the building's data, is the game's own). Modded buildings are covered by the second pass, as long as their prefabs are loaded before `GenerateNewFloor` and the building is one of the moon's `dungeonFlowTypes` or already set on the generator; anything else needs `CheckEverythingEachLanding`.

## Patched game methods

**2 methods**, both prefixes, applied with `Harmony.PatchAll` and only
when `Enabled` is on. There are no manual `Harmony.Patch` calls, transpilers, MonoMod hooks or reflection patches.

| Type::Method | Patch kind | Can skip original? | Why |
|---|---|---|---|
| `StartOfRound::Awake` | Prefix (`Fixer.When.ShipLoading`) | No (returns `void`) | Fix item and furniture prefabs as the ship loads, before any copies are made. |
| `RoundManager::GenerateNewFloor` | Prefix (`Fixer.When.BeforeBuilding`) | No (returns `void`) | Fix the landing's prefabs loaded since then (building pieces, traps, scrap, monsters, modded content) just before the building is generated from them. |

## Building

```
dotnet build -c Release src/ColliderFix
```

- **Release** is what ships. It has no test code: `Compare.cs` is removed from the compile outside Debug, with the `Runner` class in it, and the test hooks in `Plugin.cs` (making the `Runner` object, the `--collider-test` / `--collider-control` flags) and `Fixer.cs` (the fields only the measuring runs read: `Fixer.Names`, `PathOf`, `LeftForBuildMode`) are behind `#if DEBUG`.
- **Debug** (`dotnet build -c Debug src/ColliderFix`) adds the measuring test mode. `tools/run.sh` builds and uses it.
- The build never copies itself into a profile.
- **Paths:** `ColliderFix.csproj` reads the game's `Managed` folder from the Steam default, BepInEx and Harmony from a Thunderstore Mod Manager profile (`$(Profile)`), and LethalConfig from `$(LethalConfigDll)` (falling back to the copy in the `2026.11.27.01` profile, read only). Set those (as properties or environment variables) for your computer. `Assembly-CSharp` is publicized at build time with `BepInEx.AssemblyPublicizer.MSBuild`. No `.pdb` is made, so no local path ends up in the DLL.

### Packaging
`python -I tools/package_release.py` builds Release and then makes `release/ColliderFix-<version>.zip`. Before it packages anything it checks that:
- the version matches in the `.csproj`, `Plugin.cs` and `release/CHANGELOG.md`, and the fix is on by default;
- **there is no test code in the DLL:** `ilspycmd -l c` must list no class containing `Compare`, `Runner`, `SelfTest` or `TestLog`, and the decompiled code must not contain the `--collider-` flags, the test save name, `[COLLIDERS]`, `LeftForBuildMode`, `Names` or `PathOf`;
- the zip holds exactly `manifest.json`, `icon.png`, `README.md`, `CHANGELOG.md`, `LICENSE` and `BepInEx/plugins/ColliderFix/ColliderFix.dll` (nothing from the game or other mods).

`--check` stops after the build and the test-code check. It never uploads anything.

Other tools: `tools/check_private.py` looks inside files for things that shouldn't be public (names, temporary folders, session IDs); `tools/make_icon.py` draws the icon.

## Testing

**Help test it with two players:** [how to test](https://9-7-8.github.io/LC_ColliderFix/test-logs/HOW-TO-TEST.html) gives the mods to install, who does what, and where to send the logs.

**Test logs:** [automated two-client LAN checks](https://github.com/9-7-8/LC_ColliderFix/tree/main/test-logs) (2026-12-02): two copies of the game on one PC over LAN, driven by a test plugin. One ran Collider Fix 0.1.1 alone (PASS), one ran it with all our mods and forks (the client couldn't join because of the Diversity v81 Patch, not this mod; see its `summary.md`). They catch basic multiplayer errors; they are our own automated checks, not human play.

The measuring runs below are **our own automated checks**, not proof that the mod works in play: a test mode in the mod drives the game by itself. They all ran on Lethal Company **v81**, on one Windows PC, with **one player**. **Nobody has played it by hand with other people yet: multiplayer hasn't been tested.** They used the test build that became 0.1.0 (the same fix). LethalConfig support, the Release build without test code and the landing-only check came later and were not part of these runs. The only other mods installed were **LethalLib and what it needs**, in a test profile called `ColliderFix-Test`, except where the table says otherwise.

### How a measuring run works
1. `sh tools/run.sh control` (fix off) or `sh tools/run.sh fixed` (fix on) builds Debug, copies it into the `ColliderFix-Test` profile and starts the game through Steam. It refuses to start if the game is already open or memory is short, and only uses profiles called `ColliderFix-something`.
2. The test mode (`--collider-test`; `--collider-control` turns the fix off) hosts a LAN game on a throwaway save (deleted afterwards) and lands on each moon in turn with a fixed seed (7245 for the first). It waits until the level is built.
3. Just after landing, it writes down every building piece, every box collider (position, turn, size, Unity's bounds), the triangles where monsters can walk, where each item came to rest, and every BoxCollider warning in the log. Later runs also measured each negative box's real physics shape with 30 rays (five on each side, including near the corners), flipped its sign the way the fix does, and measured again.
4. The game quits by itself. The results and `LogOutput.log` are saved to a folder, with a one-line status (for example `OK: 6 places, 148 fixed`).
5. `python -I tools/compare.py <folder>` compares a run without the fix with a run with it. It first passes its own 12 tests. Exit 0 means nothing it checks changed and there are fewer warnings; 1 means something changed or the fix didn't help; 2 means the comparison doesn't count; 3 means its own tests failed.

### Checks
| Date | Runs | Mods installed | What was checked | Result |
|---|---|---|---|---|
| 2026-11-29 | 1 without, 1 with | LethalLib (and what it needs) | Experimentation, seed 7245: building, boxes (Unity's numbers only), walkable area, warnings | Warnings 194 → 60. Same 79 pieces and 9,024 walkable triangles; 2,502 of 2,547 boxes matched, including all 118 fixed (45 on moving things couldn't be compared). No errors |
| 2026-11-29 | 1 without, 1 with | Same, **plus a private read-only helper in the run with the fix** | Six moons: Experimentation, Rend, March, Offense, Assurance, Vow (all four kinds of building) | Two pieces of scrap on Assurance came to rest 1.2 cm and 2.6 cm higher with the fix. **Still unexplained** (see "One unexplained result") |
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

Every test run, with its date, mods and result, is in [TESTING.md](TESTING.md).

### Not tested
- **The landing-only check has not been run in the game.** It was built and read against the game's and DunGen's decompiled code only. The measuring run to do: `sh tools/run.sh fixed` (a Debug build): after each landing's check it runs the full check too and logs `[COLLIDERS] the landing's check left N for the full check`; N must be 0 at every place, and `tools/compare.py` must pass as before. Then one run of the same places with a modded-interior pack (LethalLevelLoader), reading the same line.
- Other players (multiplayer) by hand.
- Anything that happens after landing: the test only looks just after the level is built.
- Other moons, buildings and seeds, including modded ones, and big modpacks. No test can cover every moon, building and mod.
- A repeat of the run with both the fix and the read-only helper, so the cause of the first difference is still unknown.
- The LethalConfig menu, in a measuring run.
- Other mods that read `BoxCollider.size`.

## Known limits
- Scene objects (ship, moon maps) keep their warnings: about 82 of 633 on the six moons tested.
- Build-mode furniture is skipped on purpose.
- Objects mirrored after they're instantiated can't be fixed from the prefab, and could get a new warning.
- `BoxCollider.size` is negative on fixed boxes, which may surprise other mods that read it without `Mathf.Abs`.
- Modded prefabs loaded after `GenerateNewFloor` starts aren't covered until the next building.
- A prefab loaded after the ship that is neither part of the building nor in the moon's lists (something a mod instantiates by itself) is only reached with `CheckEverythingEachLanding` on, or at the next lobby.
- The unexplained Assurance result (see [One unexplained result](#one-unexplained-result)).

