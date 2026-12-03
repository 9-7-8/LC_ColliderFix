using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ColliderFixMod
{
    /// <summary>Fixes the cause of Unity's "BoxCollider does not support negative scale or size" warning. It never hides the
    /// warning. Unity gives it when a box's size times its object's scale is below 0 in some direction, then uses the
    /// positive size. Where that's so on a prefab, this flips the sign of the box's own size in that direction, so the
    /// result is already positive. No box we've measured with rays changed shape (2026-11-29),
    /// but one early run had two items 1 to 3 cm higher, and we don't know why. See the README. Objects that are part of a
    /// scene aren't changed: they seem to give their warnings before a mod can reach them.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.colliderfix", Name = "Collider Fix", Version = "0.1.1";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            var enabled = Config.Bind("General", "Enabled", true, "Fix box colliders with negative sizes. One early test result is still unexplained (see the README). If something seems wrong, turn this off. Restart the game after changing it.");
            LethalConfigSupport.TryRegister(Config, "Fixes the cause of the game's BoxCollider warnings.", Logger);
            bool on = enabled.Value;
#if DEBUG
            // the test turns the fix on or off itself (Debug builds only: release builds have no test code)
            if (Compare.Wanted) on = !Environment.GetCommandLineArgs().Contains("--collider-control");
#endif
            if (on) new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
#if DEBUG
            if (Compare.Wanted)
            {
                var runner = new GameObject("ColliderFix.Runner");
                DontDestroyOnLoad(runner);
                runner.hideFlags = HideFlags.HideAndDontSave;
                Compare.Start(runner.AddComponent<Runner>(), on);
            }
#endif
            Log.LogInfo($"{Name} {Version} loaded{(on ? "" : "; the fix is off")}");
        }
    }

#if DEBUG
    internal class Runner : MonoBehaviour { }
#endif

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
