using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ColliderFixMod
{
    /// <summary>The plugin: binds the setting and turns the fix on (Fixer.cs). Fixes the cause of Unity's "BoxCollider does not support negative scale or size" warning. It never hides the
    /// warning. Unity gives it when a box's size times its object's scale is below 0 in some direction, then uses the
    /// positive size. Where that's so on a prefab, this flips the sign of the box's own size in that direction, so the
    /// result is already positive. No box we've measured with rays changed shape (2026-11-29),
    /// but one early run had two items 1 to 3 cm higher, and we don't know why. See the README. Objects that are part of a
    /// scene aren't changed: they seem to give their warnings before a mod can reach them.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.colliderfix", Name = "Collider Fix", Version = "0.1.3";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> EverythingEachLanding;

        void Awake()
        {
            Log = Logger;
            var enabled = Config.Bind("General", "Enabled", true, "Fix box colliders with negative sizes. One early test result is still unexplained (see the README). If something seems wrong, turn this off. Restart the game after changing it.");
            EverythingEachLanding = Config.Bind("General", "CheckEverythingEachLanding", false,
                "Off: every loaded prefab is checked once, as the ship loads; before each building only the prefabs that landing is made from are checked " +
                "(the building's pieces with their doors and props, the moon's traps, scrap, monsters and outside objects), each one once. " +
                "On: every loaded prefab is checked again before each building, as up to 0.1.2. That also reaches a prefab another mod loads after the ship " +
                "and makes outside those lists, but in a big pack it lists a few hundred thousand colliders (a short pause and several MB of garbage) on every landing. " +
                "Takes effect at the next landing.");
            LethalConfigSupport.TryRegister(Config, "Fixes the cause of the game's BoxCollider warnings.", Logger, "General/CheckEverythingEachLanding");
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
}
