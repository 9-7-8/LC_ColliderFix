using System;
using System.Collections.Generic;
using DunGen;
using DunGen.Graph;
using HarmonyLib;
using UnityEngine;

namespace ColliderFixMod
{
    /// <summary>The fix itself: flips negative box sizes on prefabs, and the two patches that say when.</summary>
    internal static class Fixer
    {
        internal static int Fixed;
        const string BeforeTheBuilding = "before the building";
#if DEBUG
        // only the measuring runs read these (Debug builds only: release builds have no test code)
        internal static int LeftForBuildMode;
        internal static readonly List<string> Names = new List<string>();
        const int MaxNames = 400;

        internal static string PathOf(Transform t)
        {
            var s = t.name;
            while ((t = t.parent) != null) s = t.name + "/" + s;
            return s;
        }
#endif

        /// <summary>Fixes every prefab that's loaded now. Objects in a scene are never touched.</summary>
        internal static void Prefabs(string when)
        {
            int before = Fixed;
            foreach (var box in Resources.FindObjectsOfTypeAll<BoxCollider>()) Fix(box);
            if (Fixed > before) Plugin.Log.LogInfo($"Fixed {Fixed - before} box colliders on prefabs ({when})");
        }

        /// <summary>One box: if it's on a prefab and negative in some direction, its own size is flipped there.</summary>
        static void Fix(BoxCollider box)
        {
            if (box == null || box.gameObject.scene.IsValid()) return; // in a scene, so not a prefab
            var scale = box.transform.lossyScale;
            var size = box.size;
            var real = Vector3.Scale(scale, size);
            if (real.x >= 0f && real.y >= 0f && real.z >= 0f) return;
            // the ship's build mode reads the sizes of furniture's boxes
            if (box.GetComponentInParent<PlaceableShipObject>(true) != null || box.transform.root.GetComponentInChildren<PlaceableShipObject>(true) != null)
            {
#if DEBUG
                LeftForBuildMode++;
#endif
                return;
            }
            box.size = new Vector3(real.x < 0f ? -size.x : size.x, real.y < 0f ? -size.y : size.y, real.z < 0f ? -size.z : size.z);
            Fixed++;
#if DEBUG
            if (Names.Count < MaxNames) Names.Add(PathOf(box.transform));
#endif
        }

        // prefabs the landing's check has looked at since the ship loaded, by instance id: each is looked at once
        static readonly HashSet<int> looked = new HashSet<int>();

        /// <summary>Fixes the prefabs this landing is made from, for any loaded since the ship was: the pieces of
        /// every building the moon can get (and of the one already chosen), with their doors, blockers, locks, random props
        /// and spawned objects, and the moon's traps, scrap, monsters and outside objects. Listing every box collider
        /// loaded in the game instead costs several MB of garbage on every landing in a big pack and, in every run on
        /// record, found nothing more to fix. A prefab another mod loads after the ship and makes outside these lists isn't
        /// reached: the CheckEverythingEachLanding setting brings the full check back.</summary>
        internal static void Landing(RoundManager round)
        {
            int before = Fixed, seen = looked.Count;
            var level = round.currentLevel;
            if (round.dungeonGenerator != null && round.dungeonGenerator.Generator != null) Flow(round.dungeonGenerator.Generator.DungeonFlow);
            if (level != null)
            {
                if (level.dungeonFlowTypes != null && round.dungeonFlowTypes != null)
                    foreach (var type in level.dungeonFlowTypes)
                        if (type != null && type.id >= 0 && type.id < round.dungeonFlowTypes.Length && round.dungeonFlowTypes[type.id] != null)
                            Flow(round.dungeonFlowTypes[type.id].dungeonFlow);
                if (level.spawnableMapObjects != null)
                    foreach (var o in level.spawnableMapObjects) if (o != null) Prefab(o.prefabToSpawn);
                if (level.indoorMapHazards != null)
                    foreach (var h in level.indoorMapHazards) if (h != null && h.hazardType != null) Prefab(h.hazardType.prefabToSpawn);
                if (level.spawnableOutsideObjects != null)
                    foreach (var o in level.spawnableOutsideObjects) if (o != null && o.spawnableObject != null) Prefab(o.spawnableObject.prefabToSpawn);
                if (level.spawnableScrap != null)
                    foreach (var s in level.spawnableScrap) if (s != null && s.spawnableItem != null) Prefab(s.spawnableItem.spawnPrefab);
                Enemies(level.Enemies);
                Enemies(level.OutsideEnemies);
                Enemies(level.DaytimeEnemies);
            }
            if (Fixed > before) Plugin.Log.LogInfo($"Fixed {Fixed - before} box colliders on prefabs ({BeforeTheBuilding})");
            Plugin.Log.LogDebug($"Before the building: {looked.Count - seen} prefabs looked at for the first time since the ship loaded");
        }

        static void Enemies(List<SpawnableEnemyWithRarity> list)
        {
            if (list == null) return;
            foreach (var e in list) if (e != null && e.enemyType != null) Prefab(e.enemyType.enemyPrefab);
        }

        /// <summary>Every piece a building of this kind can be made of.</summary>
        static void Flow(DungeonFlow flow)
        {
            if (flow == null) return;
            if (flow.Nodes != null)
                foreach (var node in flow.Nodes) if (node != null) Tiles(node.TileSets);
            if (flow.Lines != null)
                foreach (var line in flow.Lines)
                {
                    if (line == null || line.DungeonArchetypes == null) continue;
                    foreach (var a in line.DungeonArchetypes)
                    {
                        if (a == null) continue;
                        Tiles(a.TileSets); Tiles(a.BranchStartTileSets); Tiles(a.BranchCapTileSets);
                    }
                }
            if (flow.TileInjectionRules != null)
                foreach (var rule in flow.TileInjectionRules) if (rule != null) Tiles(rule.TileSet);
        }

        static void Tiles(List<TileSet> sets)
        {
            if (sets == null) return;
            foreach (var set in sets) Tiles(set);
        }

        static void Tiles(TileSet set)
        {
            if (set == null) return;
            Table(set.TileWeights);
            if (set.LockPrefabs != null)
                foreach (var l in set.LockPrefabs) if (l != null) Table(l.LockPrefabs);
        }

        static void Table(GameObjectChanceTable table)
        {
            if (table == null || table.Weights == null) return;
            foreach (var w in table.Weights) if (w != null) Prefab(w.Value);
        }

        /// <summary>A prefab's boxes, then the prefabs it makes itself: its doorways' doors and blockers, its random props
        /// and the objects it spawns for every player.</summary>
        static void Prefab(GameObject prefab)
        {
            if (prefab == null || prefab.scene.IsValid() || !looked.Add(prefab.GetInstanceID())) return;
            foreach (var box in prefab.GetComponentsInChildren<BoxCollider>(true)) Fix(box);
            foreach (var doorway in prefab.GetComponentsInChildren<Doorway>(true))
            {
                if (doorway.ConnectorPrefabWeights != null)
                    foreach (var w in doorway.ConnectorPrefabWeights) if (w != null) Prefab(w.GameObject);
                if (doorway.BlockerPrefabWeights != null)
                    foreach (var w in doorway.BlockerPrefabWeights) if (w != null) Prefab(w.GameObject);
            }
            foreach (var prop in prefab.GetComponentsInChildren<RandomPrefab>(true)) Table(prop.Props);
            foreach (var spawned in prefab.GetComponentsInChildren<SpawnSyncedObject>(true)) Prefab(spawned.spawnPrefab);
        }

        [HarmonyPatch]
        internal static class When
        {
            /// <summary>Just before the building is made: its pieces' prefabs are loaded by now.</summary>
            [HarmonyPatch(typeof(RoundManager), nameof(RoundManager.GenerateNewFloor)), HarmonyPrefix]
            static void BeforeBuilding(RoundManager __instance)
            {
                if (Plugin.EverythingEachLanding.Value) { Prefabs(BeforeTheBuilding); return; }
                try { Landing(__instance); }
                catch (Exception e)
                {
                    // a building described in a way this doesn't expect: the full check needs nothing from it
                    Plugin.Log.LogWarning("Couldn't walk this landing's prefabs, so every loaded prefab is checked instead: " + e.Message);
                    Prefabs(BeforeTheBuilding);
                }
#if DEBUG
                // the measuring runs' proof: anything the full check still finds now, the landing's check didn't reach
                int reached = Fixed;
                Prefabs("before the building: the full check, after the landing's own");
                Plugin.Log.LogInfo($"[COLLIDERS] the landing's check left {Fixed - reached} for the full check (0 = it reached everything)");
#endif
            }

            /// <summary>As the ship loads, before any item or piece of furniture is made from its prefab: the one full check.</summary>
            [HarmonyPatch(typeof(StartOfRound), nameof(StartOfRound.Awake)), HarmonyPrefix]
            static void ShipLoading()
            {
                looked.Clear();
                Prefabs("as the ship loads");
            }
        }
    }
}
