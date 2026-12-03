using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace ColliderFixMod
{
    /// <summary>Only with --collider-test: hosts a LAN game on a throwaway save, lands on several moons with fixed
    /// seeds, covering every kind of building they use. At each one it writes down every box collider, where monsters can
    /// walk, and every warning. Running it with and without --collider-control gives two folders for tools/compare.py.
    /// With --collider-natural, the game (or a mod like LethalLevelLoader) chooses each building as usual. It never hides or changes a warning.</summary>
    internal static class Compare
    {
        const string SaveName = "ColliderFixTest";
        const int FirstSeed = 7245;
        internal static bool Wanted => Environment.GetCommandLineArgs().Contains("--collider-test");
        static bool Natural => Environment.GetCommandLineArgs().Contains("--collider-natural");
        static string top, folder, status = "RUNNING";
        static readonly List<string> warnings = new List<string>();
        static bool done, fix;

        static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        static string F(Vector3 v) => F(v.x) + "," + F(v.y) + "," + F(v.z);

        internal static void Start(MonoBehaviour runner, bool fixing)
        {
            fix = fixing;
            top = Path.Combine(Paths(), fix ? "fixed" : "control");
            if (Directory.Exists(top)) Directory.Delete(top, true); // this test's own results from last time
            Directory.CreateDirectory(top);
            File.WriteAllText(Path.Combine(top, "status.txt"), status);
            // Only counts them: the log still shows every one
            Application.logMessageReceived += (msg, stack, type) => { if (msg.Contains("BoxCollider does not support negative")) warnings.Add(msg); };
            runner.StartCoroutine(Guard(Run()));
            runner.StartCoroutine(Watchdog());
        }

        static string Paths() => Path.Combine(BepInEx.Paths.BepInExRootPath, "ColliderFix-results");

        static IEnumerator Watchdog()
        {
            yield return new WaitForSecondsRealtime(2400f);
            if (!done) Finish("FAILED: it took more than 40 minutes");
        }

        static IEnumerator Guard(IEnumerator first)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(first);
            while (stack.Count > 0 && !done)
            {
                object cur = null; bool more;
                try { more = stack.Peek().MoveNext(); if (more) cur = stack.Peek().Current; }
                catch (Exception e) { Finish("FAILED: " + e.ToString().Replace("\r", "").Replace("\n", " | ")); yield break; }
                if (!more) { stack.Pop(); continue; }
                if (cur is IEnumerator inner) { stack.Push(inner); continue; }
                yield return cur;
            }
            if (!done) Finish("FAILED: it ended early");
        }

        static IEnumerator Until(Func<bool> ok, float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end && !ok();) yield return null;
        }

        static void DeleteTestSave() { var f = Path.Combine(Application.persistentDataPath, SaveName); if (File.Exists(f)) File.Delete(f); }

        static IEnumerator Run()
        {
            PreInitSceneScript pre = null;
            yield return Until(() => (pre = Object.FindObjectOfType<PreInitSceneScript>()) != null, 600f);
            if (pre == null) { Finish("FAILED: no launch screen"); yield break; }
            yield return new WaitForSecondsRealtime(2f);
            pre.ChooseLaunchOption(false); // LAN
            MenuManager menu = null;
            yield return Until(() => (menu = Object.FindObjectOfType<MenuManager>()) != null && !menu.isInitScene && GameNetworkManager.Instance != null, 240f);
            yield return new WaitForSecondsRealtime(3f);
            DeleteTestSave();
            GameNetworkManager.Instance.currentSaveFileName = SaveName;
            GameNetworkManager.Instance.lobbyHostSettings = new HostSettings("Collider test", false);
            GameNetworkManager.Instance.StartHost();
            yield return Until(() => StartOfRound.Instance?.localPlayerController != null && StartOfRound.Instance.inShipPhase && TimeOfDay.Instance != null, 300f);
            var sor = StartOfRound.Instance;
            if (sor?.localPlayerController == null) { Finish("FAILED: never got into the ship"); yield break; }
            yield return new WaitForSecondsRealtime(10f);
            sor.allowLocalPlayerDeath = false;
            // Every kind of building the moons use, each on a moon that has it, then other moons: up to six landings
            var moons = sor.levels.Where(l => l != null && l.spawnEnemiesAndScrap && l.planetHasTime && l.dungeonFlowTypes != null && l.dungeonFlowTypes.Any(d => d.rarity > 0) && Application.CanStreamedLevelBeLoaded(l.sceneName)).ToList();
            var kinds = moons.SelectMany(l => l.dungeonFlowTypes.Where(d => d.rarity > 0).Select(d => d.id)).Distinct().OrderBy(k => k).ToList();
            var plan = new List<(SelectableLevel level, int kind)>();
            foreach (var kind in kinds)
            {
                var level = moons.Where(l => plan.All(p => p.level != l) && l.dungeonFlowTypes.Any(d => d.id == kind && d.rarity > 0))
                    .OrderByDescending(l => l.dungeonFlowTypes.Where(d => d.id == kind).Max(d => d.rarity)).FirstOrDefault();
                if (level != null && plan.Count < 6) plan.Add((level, kind));
            }
            foreach (var l in moons)
                if (plan.Count < 6 && plan.All(p => p.level != l)) plan.Add((l, l.dungeonFlowTypes.OrderByDescending(d => d.rarity).First().id));
            Plugin.Log.LogInfo("[COLLIDERS] kinds of building: " + string.Join(", ", kinds) + " | plan: " + string.Join(", ", plan.Select(p => p.level.sceneName + (Natural ? " (any)" : $" ({p.kind})"))));
            if (plan.Count == 0) { Finish("FAILED: no moons to visit"); yield break; }
            for (int n = 0; n < plan.Count; n++)
            {
                var (level, kind) = plan[n];
                int moon = Array.IndexOf(sor.levels, level), seed = FirstSeed + n * 101;
                // Never close to being fired
                var time = TimeOfDay.Instance;
                time.timeUntilDeadline = time.totalTime * time.quotaVariables.deadlineDaysAmount;
                time.UpdateProfitQuotaCurrentTime();
                if (sor.currentLevelID != moon)
                {
                    sor.ChangeLevelServerRpc(moon, Object.FindObjectOfType<Terminal>().groupCredits);
                    yield return new WaitForSecondsRealtime(12f);
                }
                var usual = level.dungeonFlowTypes;
                if (!Natural) level.dungeonFlowTypes = usual.Where(d => d.id == kind).Take(1).ToArray();
                level.currentWeather = LevelWeatherType.None;
                sor.overrideRandomSeed = true; sor.overrideSeedNumber = seed;
                warnings.Clear();
                sor.StartGameServerRpc();
                // Written down soon after landing, before much has moved
                yield return Until(() => RoundManager.Instance != null && RoundManager.Instance.dungeonCompletedGenerating && sor.shipHasLanded, 300f);
                level.dungeonFlowTypes = usual;
                if (!sor.shipHasLanded) { Finish("FAILED: didn't land on " + level.sceneName); yield break; }
                yield return new WaitForSecondsRealtime(5f);
                folder = Path.Combine(top, $"{n + 1:00}-{level.sceneName}");
                Directory.CreateDirectory(folder);
                Record(seed, sor.randomMapSeed, RoundManager.Instance.currentDungeonType);
                if (n == plan.Count - 1) break;
                sor.EndGameServerRpc((int)sor.localPlayerController.playerClientId);
                yield return Until(() => sor.inShipPhase, 120f);
                if (!sor.inShipPhase) { Finish("FAILED: couldn't leave " + level.sceneName); yield break; }
                yield return new WaitForSecondsRealtime(8f);
            }
            Finish($"OK: {plan.Count} places, {Fixer.Fixed} fixed");
        }

        /// <summary>Where a box's real surface is, using physics: how far rays get towards it, starting half a metre outside its
        /// size. Each side gets five: one in the middle, and one near each corner. All of them give 0.5 if the physics shape
        /// matches its size. The corners matter: a small tilt hardly changes the middle, but does change the corners.
        /// The other numbers come from Unity's own report, which can be different from its physics shape.</summary>
        static string Probe(BoxCollider box)
        {
            var t = box.transform;
            var c = t.TransformPoint(box.center);
            var real = Vector3.Scale(t.lossyScale, box.size);
            var axes = new[] { t.right, t.up, t.forward };
            var half = new[] { Mathf.Abs(real.x) / 2f, Mathf.Abs(real.y) / 2f, Mathf.Abs(real.z) / 2f };
            var s = new List<string>();
            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, d = (a + 2) % 3;
                foreach (var way in new[] { 1f, -1f })
                    foreach (var (u, v) in new[] { (0f, 0f), (0.8f, 0.8f), (0.8f, -0.8f), (-0.8f, 0.8f), (-0.8f, -0.8f) })
                    {
                        var from = c + axes[b] * half[b] * u + axes[d] * half[d] * v + axes[a] * way * (half[a] + 0.5f);
                        s.Add(box.Raycast(new Ray(from, -axes[a] * way), out var hit, half[a] * 2f + 1f) ? F(hit.distance) : "none");
                    }
            }
            return string.Join(",", s);
        }

        /// <summary>For each item: where it is, and the surface the game would find under it (the same ray as
        /// GrabbableObject.GetItemFloorPosition): its path, height, angle and distance from its middle.</summary>
        static List<string> Items()
        {
            var lines = new List<string>();
            foreach (var g in Object.FindObjectsOfType<GrabbableObject>())
            {
                var at = g.transform.position;
                string under = "nothing";
                if (Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var hit, 80f, 268437761, QueryTriggerInteraction.Ignore))
                    under = string.Join("|", Fixer.PathOf(hit.collider.transform), hit.collider.GetType().Name, F(hit.point),
                        hit.normal.x.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture) + "," + hit.normal.y.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture) + "," + hit.normal.z.ToString("0.000000", System.Globalization.CultureInfo.InvariantCulture),
                        F(hit.point - hit.collider.bounds.center));
                // item | where | where it fell from and to (relative to its parent) | surface path | kind | point | angle | point from the middle
                lines.Add(string.Join("|", g.name, F(at), F(g.startFallingPosition), F(g.targetFloorPosition), under));
            }
            lines.Sort(string.CompareOrdinal);
            return lines;
        }

        /// <summary>For each negative box: its actual shape as it is, then with its size's sign flipped. Then it's put back.</summary>
        static List<string> FlipTest()
        {
            var lines = new List<string>();
            foreach (var box in Object.FindObjectsOfType<BoxCollider>())
            {
                if (!box.enabled) continue;
                var size = box.size; var scale = box.transform.lossyScale;
                var real = Vector3.Scale(scale, size);
                if (real.x >= 0f && real.y >= 0f && real.z >= 0f) continue;
                var before = Probe(box);
                box.size = new Vector3(real.x < 0f ? -size.x : size.x, real.y < 0f ? -size.y : size.y, real.z < 0f ? -size.z : size.z);
                Physics.SyncTransforms();
                var after = Probe(box);
                box.size = size;
                Physics.SyncTransforms();
                // path | scale | its own size | real size | as it is | flipped | put back
                lines.Add(string.Join("|", Fixer.PathOf(box.transform), F(scale), F(size), F(real), before, after, Probe(box)));
            }
            lines.Sort(string.CompareOrdinal);
            return lines;
        }

        /// <summary>Writes down everything about this place.</summary>
        static string Record(int seed, int used, int kind)
        {
            Physics.SyncTransforms();
            var lines = new List<string>();
            foreach (var box in Object.FindObjectsOfType<BoxCollider>(true))
            {
                var t = box.transform; var scale = t.lossyScale;
                var real = Vector3.Scale(scale, box.size);
                var abs = new Vector3(Mathf.Abs(real.x), Mathf.Abs(real.y), Mathf.Abs(real.z));
                bool live = box.enabled && box.gameObject.activeInHierarchy;
                // Unity's own bounds only exist for colliders that are switched on
                var b = live ? box.bounds : default;
                bool negative = real.x < 0f || real.y < 0f || real.z < 0f;
                // path | centre | turn | real size | Unity's bounds | trigger, layer, on | moves by itself | flipped here | its actual shape, from rays
                lines.Add(string.Join("|", Fixer.PathOf(t), F(t.TransformPoint(box.center)), F(t.eulerAngles), F(abs),
                    live ? F(b.center) + ";" + F(b.size) : "off", $"{box.isTrigger},{box.gameObject.layer},{live}",
                    (box.GetComponentInParent<Rigidbody>() != null || box.GetComponentInParent<Animator>() != null) ? "moves" : "still", negative ? "negative" : "ok", live ? Probe(box) : "off"));
            }
            lines.Sort(string.CompareOrdinal);
            File.WriteAllLines(Path.Combine(folder, "boxes.txt"), lines);
            File.WriteAllLines(Path.Combine(folder, "items.txt"), Items());
            if (!fix) File.WriteAllLines(Path.Combine(folder, "flip.txt"), FlipTest());

            // Where monsters can walk
            var nav = NavMesh.CalculateTriangulation();
            var tris = new List<string>();
            for (int i = 0; i + 2 < nav.indices.Length; i += 3)
            {
                var c = new[] { nav.vertices[nav.indices[i]], nav.vertices[nav.indices[i + 1]], nav.vertices[nav.indices[i + 2]] }
                    .Select(v => $"{v.x.ToString("0.00", CultureInfo.InvariantCulture)},{v.y.ToString("0.00", CultureInfo.InvariantCulture)},{v.z.ToString("0.00", CultureInfo.InvariantCulture)}").OrderBy(x => x, StringComparer.Ordinal);
                tris.Add($"{nav.areas[i / 3]}|{string.Join(";", c)}");
            }
            tris.Sort(string.CompareOrdinal);
            File.WriteAllLines(Path.Combine(folder, "walkable.txt"), tris);

            // The building's pieces, to check it's the same building
            var gen = GameObject.Find("Systems/LevelGeneration/LevelGenerationRoot");
            var pieces = new List<string>();
            if (gen != null) foreach (Transform t in gen.transform) pieces.Add(t.name + "|" + F(t.position) + "|" + F(t.eulerAngles));
            pieces.Sort(string.CompareOrdinal);
            File.WriteAllLines(Path.Combine(folder, "building.txt"), pieces);
            File.WriteAllLines(Path.Combine(folder, "warnings.txt"), warnings.Select(w => w.Replace("\r", "").Replace("\n", " ")));
            File.WriteAllLines(Path.Combine(folder, "fixed.txt"), new[] { $"{Fixer.Fixed} fixed, {Fixer.LeftForBuildMode} times one was left because of build mode" }.Concat(Fixer.Names));
            var result = $"{(seed == used ? "OK" : "FAILED (wrong seed)")}: seed {seed} (the game used {used}), building type {kind}, {lines.Count} boxes, {tris.Count} walkable triangles, {pieces.Count} building pieces, {warnings.Count} warnings, {Fixer.Fixed} fixed so far";
            File.WriteAllText(Path.Combine(folder, "status.txt"), result);
            Plugin.Log.LogInfo("[COLLIDERS] " + Path.GetFileName(folder) + ": " + result);
            return result;
        }

        static void Finish(string result)
        {
            if (done) return;
            done = true;
            try { DeleteTestSave(); } catch (Exception e) { result += " (couldn't delete the test save: " + e.Message + ")"; }
            File.WriteAllText(Path.Combine(top, "status.txt"), result);
            Plugin.Log.LogInfo("[COLLIDERS] " + result);
            Application.Quit();
        }
    }

    /// <summary>The hidden object the measuring run's coroutines run on.</summary>
    internal class Runner : MonoBehaviour { }
}
