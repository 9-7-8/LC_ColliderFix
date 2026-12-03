using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ColliderFixMod
{
    /// <summary>The fix itself: flips negative box sizes on prefabs, and the two patches that say when.</summary>
    internal static class Fixer
    {
        internal static int Fixed;
#if DEBUG
        // only the measuring runs read these (Debug builds only: release builds have no test code)
        internal static int LeftForBuildMode;
        internal static readonly List<string> Names = new List<string>();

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
            foreach (var box in Resources.FindObjectsOfTypeAll<BoxCollider>())
            {
                if (box == null || box.gameObject.scene.IsValid()) continue; // in a scene, so not a prefab
                var scale = box.transform.lossyScale;
                var size = box.size;
                var real = Vector3.Scale(scale, size);
                if (real.x >= 0f && real.y >= 0f && real.z >= 0f) continue;
                // the ship's build mode reads the sizes of furniture's boxes
                if (box.GetComponentInParent<PlaceableShipObject>(true) != null || box.transform.root.GetComponentInChildren<PlaceableShipObject>(true) != null)
                {
#if DEBUG
                    LeftForBuildMode++;
#endif
                    continue;
                }
                box.size = new Vector3(real.x < 0f ? -size.x : size.x, real.y < 0f ? -size.y : size.y, real.z < 0f ? -size.z : size.z);
                Fixed++;
#if DEBUG
                if (Names.Count < 400) Names.Add(PathOf(box.transform));
#endif
            }
            if (Fixed > before) Plugin.Log.LogInfo($"Fixed {Fixed - before} box colliders on prefabs ({when})");
        }

        [HarmonyPatch]
        internal static class When
        {
            /// <summary>Just before the building is made: its pieces' prefabs are loaded by now.</summary>
            [HarmonyPatch(typeof(RoundManager), "GenerateNewFloor"), HarmonyPrefix]
            static void BeforeBuilding() => Prefabs("before the building");

            /// <summary>Items and furniture, before any are made.</summary>
            [HarmonyPatch(typeof(StartOfRound), "Awake"), HarmonyPrefix]
            static void ShipLoading() => Prefabs("as the ship loads");
        }
    }
}
