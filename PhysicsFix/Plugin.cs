using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace PhysicsFix;

[BepInPlugin(Id, "PhysicsFix", "1.0.1")]
[BepInProcess("Digimon World Next Order.exe")]
[HarmonyPatch(typeof(Rigidbody), "set_isKinematic", new Type[] { typeof(bool) })]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.PhysicsFix";
    static readonly List<(Rigidbody body, CollisionDetectionMode original)> switched = new();
    static ManualLogSource log;
    static bool warned;

    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        log.LogInfo("Attack collision fix ready.");
    }

    // DigimonCollision.OnEnable switches to kinematic before Update releases
    // the projectile. Continuous must be replaced before Unity sees that flag.
    [HarmonyPrefix]
    static void Before(Rigidbody __instance, bool __0)
    {
        if (!__0) return;
        try
        {
            if (!__instance) return;
            var mode = __instance.collisionDetectionMode;
            if (mode != CollisionDetectionMode.Continuous &&
                mode != CollisionDetectionMode.ContinuousDynamic) return;
            var parent = __instance.transform.parent;
            if (!parent || parent.name != "DamageEffects")
            {
#if DEBUG_LOGS
                log.LogInfo($"Outside DamageEffects: {parent?.name}/{__instance.name} mode={mode}");
#endif
                return;
            }

            switched.RemoveAll(entry => !entry.body || entry.body == __instance);
            __instance.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            switched.Add((__instance, mode));
#if DEBUG_LOGS
            log.LogInfo($"{__instance.name} id={__instance.GetInstanceID()} before kinematic: {mode} -> {__instance.collisionDetectionMode}");
#endif
        }
        catch (Exception ex) { Report(ex); }
    }

    // Restore only bodies changed by this plugin and only once dynamic again.
    [HarmonyPostfix]
    static void After(Rigidbody __instance, bool __0)
    {
        if (__0 || switched.Count == 0) return;
        try
        {
            if (!__instance || __instance.isKinematic) return;
            int index = switched.FindIndex(entry => entry.body == __instance);
            if (index < 0) return;
            var mode = switched[index].original;
            switched.RemoveAt(index);
            if (__instance.collisionDetectionMode != CollisionDetectionMode.ContinuousSpeculative) return;
            __instance.collisionDetectionMode = mode;
#if DEBUG_LOGS
            log.LogInfo($"{__instance.name} id={__instance.GetInstanceID()} dynamic: {__instance.collisionDetectionMode}");
#endif
        }
        catch (Exception ex) { Report(ex); }
    }

    static void Report(Exception ex)
    {
        if (warned) return;
        warned = true;
        log.LogWarning(ex.Message);
    }
}
