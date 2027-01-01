using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace PhysicsFix;

[BepInPlugin(Id, "PhysicsFix", "1.0.0")]
[BepInProcess("Digimon World Next Order.exe")]
[HarmonyPatch(typeof(Rigidbody), "set_isKinematic", new Type[] { typeof(bool) })]
public sealed class Plugin : BasePlugin
{
    const string Id = "SeiyaDev.DWNO.PhysicsFix";
    const string Target = "Bubblesコリジョン";
    static readonly List<Rigidbody> switched = new();
    static ManualLogSource log;
    static bool warned;

    public override void Load()
    {
        log = Log;
        Harmony.CreateAndPatchAll(typeof(Plugin), Id);
        log.LogInfo("Bubbles collision fix ready.");
    }

    // DigimonCollision.OnEnable switches to kinematic before Update releases
    // the projectile. Continuous must be replaced before Unity sees that flag.
    [HarmonyPrefix]
    static void Before(Rigidbody __instance, bool __0)
    {
        if (!__0) return;
        try
        {
            if (!__instance || __instance.name != Target ||
                __instance.collisionDetectionMode != CollisionDetectionMode.Continuous) return;
            var parent = __instance.transform.parent;
            if (!parent || parent.name != "DamageEffects") return;

            switched.RemoveAll(body => !body);
            __instance.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            if (!switched.Contains(__instance)) switched.Add(__instance);
#if DEBUG_LOGS
            log.LogInfo($"Bubbles id={__instance.GetInstanceID()} before kinematic: {__instance.collisionDetectionMode}");
#endif
        }
        catch (Exception ex) { Report(ex); }
    }

    // Restore only bodies changed by this plugin and only once dynamic again.
    [HarmonyPostfix]
    static void After(Rigidbody __instance, bool __0)
    {
        if (switched.Count == 0) return;
        try
        {
            if (!__instance || __instance.isKinematic || !switched.Remove(__instance)) return;
            if (__instance.collisionDetectionMode != CollisionDetectionMode.ContinuousSpeculative) return;
            __instance.collisionDetectionMode = CollisionDetectionMode.Continuous;
#if DEBUG_LOGS
            log.LogInfo($"Bubbles id={__instance.GetInstanceID()} dynamic: {__instance.collisionDetectionMode}");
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
